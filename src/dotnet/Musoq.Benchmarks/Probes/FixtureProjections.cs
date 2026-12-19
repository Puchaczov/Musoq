using Musoq.Benchmarks.Scenarios;
using Musoq.Schema;

namespace Musoq.Benchmarks;

// CLR result types must be visible to the generated benchmark queries.
public readonly record struct PopulationOutput(string Name, decimal Population);

public readonly record struct WideOutput(int Id, string Name, int? Optional, decimal Amount, int Key, string Text);

internal interface IFixtureProjection<TResult>
    where TResult : struct
{
    bool Includes(FixtureRow row);
    TResult Project(FixtureRow row);
    void Visit<TVisitor>(in TResult row, ref TVisitor visitor)
        where TVisitor : IColumnValueVisitor;
}

internal readonly struct IdAndName(int selectivity) : IFixtureProjection<ProjectionOutput>
{
    public bool Includes(FixtureRow row) => selectivity == 100 || row.Id % 100 < selectivity;

    public ProjectionOutput Project(FixtureRow row) => new(row.Id, row.Name);

    public void Visit<TVisitor>(in ProjectionOutput row, ref TVisitor visitor)
        where TVisitor : IColumnValueVisitor
    {
        visitor.Visit(0, row.Id);
        visitor.Visit(1, row.Name);
    }
}

internal readonly struct PopulationProjection : IFixtureProjection<PopulationOutput>
{
    public bool Includes(FixtureRow row) => row.Amount > 0;

    public PopulationOutput Project(FixtureRow row) => new(row.Name, row.Amount);

    public void Visit<TVisitor>(in PopulationOutput row, ref TVisitor visitor)
        where TVisitor : IColumnValueVisitor
    {
        visitor.Visit(0, row.Name);
        visitor.Visit(1, row.Population);
    }
}

internal readonly struct WideProjection : IFixtureProjection<WideOutput>
{
    public bool Includes(FixtureRow row) => true;

    public WideOutput Project(FixtureRow row) => new(row.Id, row.Name, row.Optional, row.Amount, row.Key, row.Text);

    public void Visit<TVisitor>(in WideOutput row, ref TVisitor visitor)
        where TVisitor : IColumnValueVisitor
    {
        visitor.Visit(0, row.Id);
        visitor.Visit(1, row.Name);
        visitor.Visit(2, row.Optional);
        visitor.Visit(3, row.Amount);
        visitor.Visit(4, row.Key);
        visitor.Visit(5, row.Text);
    }
}
