namespace Musoq.Parser.Tokens;

public sealed class IntervalPredicateToken(TextSpan span) : FunctionToken("OVERLAPS", span);
