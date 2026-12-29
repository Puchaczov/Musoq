using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class WideRowVisitationTests
{
    [TestMethod]
    [DataRow(15)]
    [DataRow(16)]
    [DataRow(65)]
    public void IndexedReadsAndEqualityRespectDeclaredTypesAndLateDifferences(int width)
    {
        var fields = Enumerable.Range(1, width - 2).Select(i => $"e.Id as K{i}");
        var sql =
            $"select e.MyName() as Label, {string.Join(", ", fields)}, e.NullableValue as Tail from #A.Entities() e";
        var provider = new BasicSchemaProvider<BasicEntity>(
            new Dictionary<string, IEnumerable<BasicEntity>>
            {
                ["#A"] = [new("same") { Id = 2 }, new("same") { Id = 2 }, new("same") { Id = 2, NullableValue = 4 }],
            }
        );
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        var rows = query.Run().Cast<Row>().ToArray();

        Assert.AreNotSame(rows[0], rows[1]);
        Assert.AreEqual(rows[0], rows[1]);
        Assert.AreEqual(rows[0].GetHashCode(), rows[1].GetHashCode());
        Assert.AreNotEqual(rows[0], rows[2]);
        var visitor = new ColumnVisitor();
        for (var index = 0; index < width; index++)
        {
            rows[0].VisitColumn(index, ref visitor);
            Assert.AreEqual(index + 1, visitor.Calls);
            Assert.AreEqual(index, visitor.Index);
            Assert.AreEqual(
                index == 0 ? typeof(string)
                    : index == width - 1 ? typeof(int?)
                    : typeof(int),
                visitor.ColumnType
            );
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => rows[0].VisitColumn(-1, ref visitor));
        Assert.Throws<ArgumentOutOfRangeException>(() => rows[0].VisitColumn(width, ref visitor));
        Assert.AreEqual(width, visitor.Calls);
    }

    private struct ColumnVisitor : IColumnValueVisitor
    {
        public int Calls;
        public int Index;
        public Type? ColumnType;

        public void Visit<T>(int columnIndex, in T value)
        {
            Calls++;
            Index = columnIndex;
            ColumnType = typeof(T);
        }
    }
}
