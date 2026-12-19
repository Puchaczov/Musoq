namespace Musoq.Parser.Nodes;

public class NullNode : Node
{
    public NullNode()
        : this(default(TextSpan)) { }

    public NullNode(TextSpan span)
    {
        Id = nameof(NullNode);
        ReturnType = SqlNullType.Instance;
        Span = span;
        FullSpan = span;
    }

    public NullNode(Type ofType)
        : this(ofType, default) { }

    public NullNode(Type ofType, TextSpan span)
    {
        Id = nameof(NullNode);
        ReturnType = ofType;
        Span = span;
        FullSpan = span;
    }

    public override Type ReturnType { get; }

    public string? IntendedTypeName { get; init; }

    public override string Id { get; }

    public override void Accept(IExpressionVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.Visit(this);
    }

    public override string ToString()
    {
        return "null";
    }
}
