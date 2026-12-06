using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class StoredRowsScopeTests
{
    [TestMethod]
    [DataRow(2, QueryInstrumentationMode.Disabled)]
    [DataRow(2, QueryInstrumentationMode.SourceBoundaries)]
    [DataRow(4, QueryInstrumentationMode.SourceBoundaries)]
    public void RecursiveWalksCanShareStoredInputsAcrossScopedPipelines(
        int root,
        QueryInstrumentationMode instrumentation
    )
    {
        var sql = $$"""
            with recursive pages as (select v.PageNumber from values { (PageNumber: 2), (PageNumber: 3) } v),
            edges as (
                select 1 as Parent, 2 as Child from system.dual() union all select 2 as Parent, 3 as Child from system.dual()
            ),
            catalog_tree as (
                select 1 as PageNumber from system.dual()
                union all
                select e.Child as PageNumber from catalog_tree t inner join edges e on t.PageNumber = e.Parent
            ),
            requested_table as (select t.PageNumber as RootPage, 'x y' as Ddl from catalog_tree t where t.PageNumber = {{root}}),
            definitions as (select d.RootPage, part.Value as Clause
                from requested_table d cross apply d.Split(d.Ddl, ' ') part),
            primary_key_names as (select d.Clause as Name, Count(*) over () as KeyCount from definitions d),
            column_properties as (select c.Clause, c.RootPage, k.KeyCount
                from definitions c left join primary_key_names k on c.Clause = k.Name),
            table_tree as (
                select t.RootPage as PageNumber from requested_table t
                union all
                select e.Child as PageNumber from table_tree t inner join edges e on t.PageNumber = e.Parent
            )
            select p.PageNumber from table_tree t inner join pages p on t.PageNumber = p.PageNumber
            """;
        using var query = InstanceCreator.CompileForExecution(
            sql,
            nameof(RecursiveWalksCanShareStoredInputsAcrossScopedPipelines),
            new SystemSchemaProvider(),
            new TestsLoggerResolver(),
            new CompilationOptions(instrumentationMode: instrumentation, forceTableResultMaterialization: true)
        );
        using var rows = query.Run();

        CollectionAssert.AreEquivalent(
            root == 2 ? new[] { 2, 3 } : [],
            rows.Select(row => row.GetValue<int>(0)).ToArray()
        );
    }
}
