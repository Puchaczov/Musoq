namespace Musoq.Parser.Tokens;

public sealed class IntervalPairToken(TextSpan span) : FunctionToken("Interval", span);
