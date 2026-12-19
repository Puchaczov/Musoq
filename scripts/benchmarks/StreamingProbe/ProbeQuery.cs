using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;

internal static class ProbeQuery
{
    internal static string Sql(string id, Scenario scenario) =>
        id switch
        {
            "Q01" => ConsumptionProbe.PopulationSql,
            "Parallel" => "select r.Id as Id, ToUpper(r.Name) as Name from bench.rows() r",
            "OrderedCte" =>
                "with sorted as (select r.Id as Id from bench.rows() r order by r.Id desc) select sorted.Id from sorted",
            "PagedCte" =>
                "with page as (select r.Id as Id from bench.rows() r order by r.Id desc take 10) select page.Id from page",
            _ => scenario.Sql,
        };
}
