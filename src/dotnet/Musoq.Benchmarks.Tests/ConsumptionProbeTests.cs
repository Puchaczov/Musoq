using System.Buffers;
using System.Text;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class ConsumptionProbeTests
{
    private static readonly ConsumptionPath[] Paths =
    [
        ConsumptionPath.Dynamic,
        ConsumptionPath.Generated,
        ConsumptionPath.Forwarded,
        ConsumptionPath.Allocated,
        ConsumptionPath.Fused,
    ];

    [TestMethod]
    [DataRow("BQ_Project", 4, """[[0,"item-0"],[1,"item-1"],[2,"item-2"],[3,"item-3"]]""")]
    [DataRow("BQ_Filter0", 10, "[]")]
    [DataRow("BQ_Filter50", 2, """[[0,"item-0"],[1,"item-1"]]""")]
    [DataRow("BQ_Filter100", 2, """[[0,"item-0"],[1,"item-1"]]""")]
    [DataRow("BQ_Filter1", 101, """[[0,"item-0"],[100,"item-0"]]""")]
    [DataRow("Q01", 4, """[["item-0",1],["item-1",2],["item-2",3],["item-3",4]]""")]
    [DataRow(
        "Wide",
        4,
        """[[0,"item-0",null,1,0,"INFO|0|item-0"],[1,"item-1",1,2,1,"INFO|1|item-1"],[2,"item-2",2,3,2,"INFO|2|item-2"],[3,"item-3",null,4,3,"INFO|3|item-3"]]"""
    )]
    public void ConsumersPreserveRowBoundariesValuesAndOrder(string id, int size, string json)
    {
        using var probe = ConsumptionProbe.Create(id, size);
        var full = probe.ReadTyped(int.MaxValue);
        var first = probe.ReadTyped(1);
        Assert.AreEqual(Math.Min(1, full.Rows), first.Rows);
        foreach (var path in Paths)
        {
            var partial = new HashConsumer(1);
            probe.Consume(path, ref partial, CancellationToken.None);
            Assert.AreEqual(first, (partial.Count, partial.Value));
            var hash = new HashConsumer(int.MaxValue);
            probe.Consume(path, ref hash, CancellationToken.None);
            Assert.AreEqual(full, (hash.Count, hash.Value));

            var buffer = new ArrayBufferWriter<byte>();
            using var writer = new Utf8JsonWriter(buffer);
            writer.WriteStartArray();
            var sink = new JsonConsumer(writer, int.MaxValue);
            probe.Consume(path, ref sink, CancellationToken.None);
            writer.WriteEndArray();
            writer.Flush();
            Assert.AreEqual(full.Rows, sink.Count);
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(json), buffer.WrittenSpan.ToArray());
        }
    }

    [TestMethod]
    public void CancellationAndVisitorFailureDoNotPoisonTheNextRead()
    {
        using var probe = ConsumptionProbe.Create("BQ_Project", 4);
        foreach (var path in Paths)
        {
            var hash = new HashConsumer(int.MaxValue);
            Assert.Throws<OperationCanceledException>(() => probe.Consume(path, ref hash, new CancellationToken(true)));
            Assert.AreEqual(0, hash.Count);
            using var source = new CancellationTokenSource();
            var cancel = new InterruptingConsumer(source);
            Assert.Throws<OperationCanceledException>(() => probe.Consume(path, ref cancel, source.Token));
            Assert.AreEqual(1, cancel.Count);
            var fail = new InterruptingConsumer(null);
            Assert.Throws<InvalidOperationException>(() => probe.Consume(path, ref fail, CancellationToken.None));
            Assert.AreEqual(1, fail.Count);
            probe.Consume(path, ref hash, CancellationToken.None);
            Assert.AreEqual(4, hash.Count);
        }
    }

    private struct InterruptingConsumer(CancellationTokenSource? source) : IQueryValueConsumer
    {
        internal int Count { get; private set; }

        public void Visit<T>(int columnIndex, in T value) { }

        public bool EndRow()
        {
            Count++;
            if (source is null)
                throw new InvalidOperationException("Consumer failed.");
            source.Cancel();
            return true;
        }
    }
}
