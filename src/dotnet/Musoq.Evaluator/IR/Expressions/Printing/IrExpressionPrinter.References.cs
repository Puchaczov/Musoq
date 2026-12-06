namespace Musoq.Evaluator.IR.Expressions;

public sealed partial class IrExpressionPrinter
{
    private bool DelimitIdentifiers { get; init; }

    internal static string PrintBindingLabel(IrExpression expression) =>
        new IrExpressionPrinter { ForBinding = true }.Visit(expression);

    protected override string VisitColumnRef(ColumnRef node)
    {
        if (DelimitIdentifiers)
        {
            var name = node.ColumnName.Replace("]", "]]", StringComparison.Ordinal);
            return string.IsNullOrEmpty(node.Alias)
                ? $"[{name}]"
                : $"[{node.Alias.Replace("]", "]]", StringComparison.Ordinal)}].[{name}]";
        }

        return string.IsNullOrEmpty(node.Alias) ? node.ColumnName : $"{node.Alias}.{node.ColumnName}";
    }

    protected override string VisitScriptParameterRef(ScriptParameterRef node)
    {
        return $"${node.Name}";
    }

    protected override string VisitScriptVariableRef(ScriptVariableRef node)
    {
        return $"${node.Name}";
    }
}
