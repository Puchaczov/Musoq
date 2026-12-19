using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Musoq.Converter;
using Musoq.Evaluator;

namespace Musoq.Playground;

internal static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "micro")
        {
            Brc.BrcMicro.Run();
            return;
        }

        Brc.BrcExperiment.Run();
    }

    public static void JoinExperiment(string[] args)
    {
        var directScript2 = (
            "\n"
            + "select a.Id, a.Name\n"
            + "from #test.entities() a\n"
            + "inner join #test.entities() b on a.Id = b.Id"
        );

        var directScript4 = (
            "\n"
            + "select a.Id, a.Name\n"
            + "from #test.entities() a\n"
            + "inner join #test.entities() b on a.Id = b.Id\n"
            + "inner join #test.entities() c on a.Id = c.Id\n"
            + "inner join #test.entities() d on a.Id = d.Id"
        );

        var cteScript4 = (
            "\n"
            + "with cte1 as (select Id, Name from #test.entities()),\n"
            + "cte2 as (select Id, Name from #test.entities()),\n"
            + "cte3 as (select Id, Name from #test.entities()),\n"
            + "cte4 as (select Id, Name from #test.entities())\n"
            + "select a.Id, a.Name\n"
            + "from cte1 a\n"
            + "inner join cte2 b on a.Id = b.Id\n"
            + "inner join cte3 c on a.Id = c.Id\n"
            + "inner join cte4 d on a.Id = d.Id"
        );

        var entities = Enumerable
            .Range(0, 100)
            .Select(i => new NonEquiEntity
            {
                Id = i,
                Name = $"Name{i}",
                Population = i,
            })
            .ToList();

        var provider = new NonEquiSchemaProvider(entities);

        Console.WriteLine("=== Testing Join Performance ===");
        Console.WriteLine();

        Console.WriteLine("--- DIRECT JOIN (2 tables, 100 rows each) ---");
        ExpensiveCteCounter.Reset();
        var options = new CompilationOptions(useHashJoin: true, useSortMergeJoin: true);

        using var query2 = InstanceCreator.CompileForExecution(
            directScript2,
            Guid.NewGuid().ToString(),
            provider,
            new MyLoggerResolver(),
            options
        );

        var sw = Stopwatch.StartNew();
        var result2Count = query2.Run().Count();
        sw.Stop();
        Console.WriteLine(
            $"  Time: {sw.ElapsedMilliseconds}ms, Rows: {result2Count}, Enumerations: {ExpensiveCteCounter.GetCount()}"
        );

        Console.WriteLine("--- DIRECT JOIN (4 tables, 100 rows each) ---");
        ExpensiveCteCounter.Reset();

        using var query4 = InstanceCreator.CompileForExecution(
            directScript4,
            Guid.NewGuid().ToString(),
            provider,
            new MyLoggerResolver(),
            options
        );

        sw.Restart();
        var result4Count = query4.Run().Count();
        sw.Stop();
        Console.WriteLine(
            $"  Time: {sw.ElapsedMilliseconds}ms, Rows: {result4Count}, Enumerations: {ExpensiveCteCounter.GetCount()}"
        );

        Console.WriteLine("--- CTE JOIN (4 CTEs, 100 rows each) ---");
        ExpensiveCteCounter.Reset();

        using var queryCte = InstanceCreator.CompileForExecution(
            cteScript4,
            Guid.NewGuid().ToString(),
            provider,
            new MyLoggerResolver(),
            options
        );

        sw.Restart();
        var resultCteCount = queryCte.Run().Count();
        sw.Stop();
        Console.WriteLine(
            $"  Time: {sw.ElapsedMilliseconds}ms, Rows: {resultCteCount}, Enumerations: {ExpensiveCteCounter.GetCount()}"
        );
    }
}

internal sealed class NoOpLogger<T> : NoOpLogger, ILogger<T>;
