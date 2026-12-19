using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Parser.Nodes.Structure;

internal readonly partial struct NodeStructure<TSink>
{
    private void VisitSchema(Node node)
    {
        switch (node)
        {
            case ArrayTypeNode item:
                sink.Add(item.ElementType, nameof(item.ElementType));
                sink.Add(item.SizeExpression, nameof(item.SizeExpression));
                return;
            case BinarySchemaNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case BinarySwitchTypeNode item:
                sink.Add(item.SelectorExpression, nameof(item.SelectorExpression));
                for (var i = 0; i < item.Cases.Length; i++)
                {
                    var branch = sink.At(nameof(item.Cases), i);
                    branch.Add(item.Cases[i].CaseValue, nameof(BinarySwitchCaseNode.CaseValue));
                    branch.Add(item.Cases[i].BranchType, nameof(BinarySwitchCaseNode.BranchType));
                }
                return;
            case ByteArrayTypeNode item:
                sink.Add(item.SizeExpression, nameof(item.SizeExpression));
                return;
            case ComputedFieldNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case FieldConstraintNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case FieldDefinitionNode item:
                sink.Add(item.TypeAnnotation, nameof(item.TypeAnnotation));
                sink.Add(item.Constraint, nameof(item.Constraint));
                sink.Add(item.AtOffset, nameof(item.AtOffset));
                sink.Add(item.WhenCondition, nameof(item.WhenCondition));
                sink.Add(item.ValueValidation, nameof(item.ValueValidation));
                return;
            case FieldValueValidationNode item:
                sink.AddRange(item.Values, nameof(item.Values));
                return;
            case InlineSchemaTypeNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case RepeatUntilTypeNode item:
                sink.Add(item.ElementType, nameof(item.ElementType));
                sink.Add(item.Condition, nameof(item.Condition));
                return;
            case StringTypeNode item:
                sink.Add(item.SizeExpression, nameof(item.SizeExpression));
                return;
            case SubstreamTypeNode item:
                sink.Add(item.SizeExpression, nameof(item.SizeExpression));
                sink.Add(item.Target, nameof(item.Target));
                return;
            case TextFieldDefinitionNode item:
                for (var i = 0; i < item.SwitchCases.Length; i++)
                    sink.At(nameof(item.SwitchCases), i).Add(item.SwitchCases[i].Body, nameof(TextSwitchCaseNode.Body));
                sink.Add(item.RepeatElement, nameof(item.RepeatElement));
                return;
            case TextSchemaNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case InterpretAtCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                sink.Add(item.Offset, nameof(item.Offset));
                return;
            case InterpretCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
            case ParseCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
            case PartialInterpretCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
            case PartialParseCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
            case TryInterpretCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
            case TryParseCallNode item:
                sink.Add(item.DataSource, nameof(item.DataSource));
                return;
        }
    }
}
