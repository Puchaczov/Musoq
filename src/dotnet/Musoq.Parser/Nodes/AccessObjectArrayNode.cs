using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Musoq.Parser.Tokens;

namespace Musoq.Parser.Nodes;

public class AccessObjectArrayNode(NumericAccessToken token) : IdentifierNode(token.Name, null, token.Span)
{
    // Only the managed binding constructors install a resolver. Syntax nodes need no indexer metadata.
    private readonly Func<Type, Type?>? _resolveIndexer;

    [RequiresUnreferencedCode(BoundIndexer.Requirement)]
    public AccessObjectArrayNode(NumericAccessToken token, PropertyInfo? propertyInfo)
        : this(token)
    {
        PropertyInfo = propertyInfo;
        _resolveIndexer = BoundIndexer.Numeric;
    }

    /// <summary>
    ///     Constructor for column-based indexed access (e.g., Name[0], f.Name[0])
    /// </summary>
    [RequiresUnreferencedCode(BoundIndexer.Requirement)]
    public AccessObjectArrayNode(
        NumericAccessToken token,
        Type? columnType,
        string? tableAlias = null,
        string? intendedTypeName = null
    )
        : this(token)
    {
        ColumnType = columnType;
        _resolveIndexer = BoundIndexer.Numeric;
        TableAlias = tableAlias;
        IsColumnAccess = true;
        IntendedTypeName = intendedTypeName;
    }

    public NumericAccessToken Token { get; } = token;

    public string ObjectName => Token.Name;

    /// <summary>
    ///     True if this represents column access (Name[0]), false if property access (Self.Array[2])
    /// </summary>
    public bool IsColumnAccess { get; }

    /// <summary>
    ///     Table alias for column access (null for direct access)
    /// </summary>
    public string? TableAlias { get; }

    /// <summary>
    ///     Column type for column access
    /// </summary>
    public Type? ColumnType { get; }

    /// <summary>
    ///     For schema reference arrays, the intended type name of elements (e.g., "Musoq.Generated.Interpreters.Point").
    ///     This is used for code generation to cast array elements to the generated type.
    /// </summary>
    public string? IntendedTypeName { get; }

    public override Type ReturnType
    {
        get
        {
            var owner = ColumnType ?? PropertyInfo?.PropertyType;
            if (owner is null)
                return typeof(object);
            if (owner == typeof(string))
                return typeof(char);
            if (owner.IsArray)
                return owner.GetElementType() ?? typeof(object);
            return _resolveIndexer?.Invoke(owner) ?? typeof(object);
        }
    }

    public override string Id { get; } = $"{nameof(AccessObjectArrayNode)}{token.Value}";
    public PropertyInfo? PropertyInfo { get; }

    public override void Accept(IExpressionVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.Visit(this);
    }

    public override string ToString()
    {
        var prefix = IsColumnAccess && !string.IsNullOrEmpty(TableAlias) ? $"{TableAlias}." : "";
        return $"{prefix}{ObjectName}[{Token.Index}]";
    }
}
