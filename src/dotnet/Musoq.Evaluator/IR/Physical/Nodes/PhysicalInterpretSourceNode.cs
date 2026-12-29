using System.Collections.Generic;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.IR.Physical.Nodes;

public sealed record PhysicalInterpretSourceNode(
    string SchemaName,
    InterpretSourceKind Kind,
    IrExpression[] Arguments,
    string Alias,
    Type ResultType,
    ApplyKind ApplyKind,
    OutputSchema OutputSchema
) : PhysicalNode(OutputSchema)
{
    internal bool UsesFreshTextResult { get; init; }

    internal bool ReuseScalarReader { get; init; }

    internal bool UsesFreshBinaryResult { get; init; }

    internal InterpretationFieldReaderPlan? FieldReader { get; init; }

    internal bool ReuseRepeatedText { get; init; }

    internal string? DescribeReader() =>
        ReuseRepeatedText ? " [reuse repeated text]" + FieldReader?.Describe()
        : ReuseScalarReader && UsesFreshBinaryResult
            ? " [fresh binary result] [reusable scalar reader]" + FieldReader?.Describe()
        : ReuseScalarReader ? " [reusable scalar reader]" + FieldReader?.Describe()
        : UsesFreshTextResult ? " [fresh text result]" + FieldReader?.Describe()
        : UsesFreshBinaryResult ? " [fresh binary result]" + FieldReader?.Describe()
        : FieldReader?.Describe();

    public override IReadOnlyList<PhysicalNode> Children { get; } = Array.Empty<PhysicalNode>();
}
