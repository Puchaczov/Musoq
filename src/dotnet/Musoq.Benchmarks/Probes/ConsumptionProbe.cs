using System.Runtime.CompilerServices;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Benchmarks;

internal enum ConsumptionPath
{
    Dynamic,
    Generated,
    Forwarded,
    Allocated,
    Fused,
}

internal abstract class ConsumptionProbe : IDisposable
{
    public const string PopulationSql = ConsumerQueries.Population;

    internal static ConsumptionProbe Create(string id, int size)
    {
        var scenario = ScenarioCatalog.Get(id is "Q01" or "Wide" ? "BQ_Project" : id);
        return id switch
        {
            "BQ_Project" or "BQ_Filter0" or "BQ_Filter1" or "BQ_Filter50" or "BQ_Filter100" => new ConsumptionProbe<
                IdAndName,
                ProjectionOutput
            >(
                scenario,
                scenario.Sql,
                size,
                new IdAndName(
                    id switch
                    {
                        "BQ_Filter0" => 0,
                        "BQ_Filter1" => 1,
                        "BQ_Filter50" => 50,
                        _ => 100,
                    }
                )
            ),
            "Q01" => new ConsumptionProbe<PopulationProjection, PopulationOutput>(
                scenario,
                PopulationSql,
                size,
                default
            ),
            "Wide" => new ConsumptionProbe<WideProjection, WideOutput>(scenario, ConsumerQueries.Wide, size, default),
            _ => throw new ArgumentException($"Unsupported consumer probe {id}."),
        };
    }

    internal abstract void Consume<TConsumer>(ConsumptionPath path, ref TConsumer consumer, CancellationToken token)
        where TConsumer : struct, IQueryValueConsumer;

    internal abstract (int Rows, long Hash) ReadTyped(int limit);

    public abstract void Dispose();
}

internal sealed class ConsumptionProbe<TProjection, TResult> : ConsumptionProbe
    where TProjection : struct, IFixtureProjection<TResult>
    where TResult : struct
{
    private readonly TProjection _projection;
    private readonly FixtureRow[] _input;
    private readonly CompiledQuery _dynamic;
    private readonly CompiledTypedQuery<TResult> _typed;

    internal ConsumptionProbe(Scenario scenario, string sql, int size, TProjection projection)
    {
        _projection = projection;
        _input = FixtureData.Rows(size);
        var provider = FixtureCatalog.Prepare(scenario, size).CreateSchemaProvider();
        var settings = ExecutionSettings.Create(scenario, size);
        var log = BenchmarkLogger.Instance;
        _typed = InstanceCreator.CompileForTypedExecution<TResult>(sql, "typed", provider, log, settings);
        _dynamic = InstanceCreator.CompileForExecution(sql, "dynamic", provider, log, settings.WithDirectConsumption());
    }

    internal override (int Rows, long Hash) ReadTyped(int limit)
    {
        var hash = new ProbeHash();
        var count = 0;
        foreach (var row in _typed.Run())
        {
            _projection.Visit(row, ref hash);
            if (++count == limit)
                break;
        }
        return (count, hash.Value);
    }

    internal override void Consume<TConsumer>(ConsumptionPath path, ref TConsumer consumer, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        switch (path)
        {
            case ConsumptionPath.Generated:
                _dynamic.Consume(ref consumer, token);
                return;
            case ConsumptionPath.Dynamic:
                foreach (var row in _dynamic.Run(token))
                {
                    token.ThrowIfCancellationRequested();
                    row.VisitColumns(ref consumer);
                    if (!consumer.EndRow())
                        break;
                }
                return;
            case ConsumptionPath.Forwarded:
                foreach (var row in _typed.Run(token))
                {
                    token.ThrowIfCancellationRequested();
                    _projection.Visit(row, ref consumer);
                    if (!consumer.EndRow())
                        break;
                }
                return;
            case ConsumptionPath.Allocated:
            case ConsumptionPath.Fused:
                ReadFixture(path, ref consumer, token);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(path));
        }
    }

    // Matched hand-written loops isolate row allocation. They bypass SQL execution.
    private void ReadFixture<TConsumer>(ConsumptionPath path, ref TConsumer consumer, CancellationToken token)
        where TConsumer : struct, IQueryValueConsumer
    {
        foreach (var input in _input)
        {
            token.ThrowIfCancellationRequested();
            if (!_projection.Includes(input))
                continue;
            var value = _projection.Project(input);
            if (path == ConsumptionPath.Allocated)
                _projection.Visit(Allocate(value).Value, ref consumer);
            else
                _projection.Visit(value, ref consumer);
            if (!consumer.EndRow())
                break;
        }
    }

    // Ensure the allocating control still creates a retainable object under escape analysis.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static StoredRow Allocate(TResult value) => new(value);

    private sealed class StoredRow(TResult value)
    {
        public readonly TResult Value = value;
    }

    public override void Dispose() => _dynamic.Dispose();
}
