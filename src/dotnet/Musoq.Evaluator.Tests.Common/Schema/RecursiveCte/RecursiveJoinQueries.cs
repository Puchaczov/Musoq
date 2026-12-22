namespace Musoq.Evaluator.Tests.Schema.RecursiveCte;

internal static class RecursiveJoinQueries
{
    public const string ParameterizedBudget = """
        param(budget: int = 3)
        with recursive machine as (
            select 0 as Tick from values { (Seed: 0) } a
            union all
            select m.Tick + 1 as Tick
            from machine m inner join values { (Pc: 0) } i on m.Tick >= i.Pc
            where m.Tick < $budget
        )
        select m.Tick from machine m
        """;

    private const string Machine = """
        with recursive code as (
            select f.Pc from values { (Pc: 0) } f
        ), machine as (
            select 0 as Tick from values { (Seed: 0) } a
            union all
            select m.Tick + 1 as Tick
            from machine m inner join code i on m.Tick = i.Pc
        )
        """;

    public const string OuterJoin =
        Machine + " select m.Tick, y.Pc from machine m left outer join code y on m.Tick = y.Pc";
    public const string InlineOuterJoin =
        Machine + " select m.Tick, y.Pc from machine m left outer join values { (Pc: 0) } y on m.Tick = y.Pc";
    public const string InnerJoin = Machine + " select m.Tick, y.Pc from machine m inner join code y on m.Tick = y.Pc";

    public const string OuterJoinBeforeRecursion = """
        with recursive code as (
            select f.Pc from values { (Pc: 0) } f
        ), seeds as (
            select s.Seed as Seed, b.Pc as Pc
            from values { (Seed: 0) } s left outer join code b on s.Seed = b.Pc
        ), machine as (
            select a.Seed as Tick from seeds a
            union all
            select m.Tick + 1 as Tick
            from machine m inner join code i on m.Tick = i.Pc
        )
        select m.Tick from machine m
        """;
}
