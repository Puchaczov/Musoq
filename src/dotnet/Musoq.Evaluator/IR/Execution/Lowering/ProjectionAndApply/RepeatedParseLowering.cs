using System.Collections.Generic;
using Musoq.Evaluator.IR.Execution.Lowering.Ctes;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution.Lowering.ProjectionAndApply;

internal static class RepeatedParseLowering
{
    internal static void Apply(List<JoinSource> sources)
    {
        if (
            sources
            is [
                var scan,
                {
                    Node: PhysicalInterpretSourceNode { ReuseScalarReader: true } parser,
                    Setup: [ExecutionInterpretSource scalar]
                } source,
            ]
        )
        {
            var buffer = new ExecutionVariable(
                scalar.Rows.Name + "ReaderBuffer",
                typeof(object),
                scalar.InterpreterTypeName
            );
            var initialize = new ExecutionLet(buffer, new ExecutionLiteral(null, typeof(object)));
            sources[0] = scan with { Setup = [.. scan.Setup, initialize] };
            var read = scalar with
            {
                Receiver = new ExecutionVariableRead(buffer),
                RetainReaderOnFailure = parser.FieldReader?.Batch?.RetainReaderOnFailure == true,
            };
            // Ordinary readers can contain partial state on failure. Assigning
            // the nullable result clears their buffer when a read fails.
            sources[1] = source with
            {
                Setup = read.RetainReaderOnFailure
                    ? [read]
                    : [read, new ExecutionAssign(buffer, new ExecutionVariableRead(scalar.Rows))],
            };
            return;
        }
        if (
            sources
            is [
                var rows,
                ..,
                {
                    Node: PhysicalInterpretSourceNode { ReuseRepeatedText: true },
                    Setup: [ExecutionInterpretSource parse]
                } reader,
            ]
        )
        {
            var (state, setup) = CreateRepeatedParse(parse);
            sources[0] = rows with { Setup = [.. rows.Setup, .. state] };
            // Only a stored count and a stored text column can be read before the
            // repeat loop. Empty expansions must never parse even malformed text.
            if (
                sources
                    is [
                        { Node: PhysicalCteRefNode },
                        {
                            Node: PhysicalPropertySourceNode { UsesCardinality: true },
                            Rows: ExecutionFieldRead count,
                            Setup.Count: 0,
                            ApplyGuardNodes.Count: 0,
                            CanReuseSetupAcrossApplyRows: false
                        } expansion,
                        {
                            ApplyGuardNodes.Count: 0,
                            Rows: ExecutionScalarRowStream,
                            CanReuseSetupAcrossApplyRows: false
                        },
                    ]
                && parse.Arguments is [ExecutionFieldRead text]
                && text.Alias == count.Alias
            )
            {
                var nonempty = new ExecutionBinary(
                    BinaryOpKind.GreaterThan,
                    count,
                    new ExecutionLiteral(0, typeof(int)),
                    typeof(bool)
                );
                sources[1] = reader with
                {
                    Setup = [new ExecutionIf(nonempty, new ExecutionBlock(setup)) { CheckCancellation = true }],
                };
                sources[^1] = expansion;
            }
            else
                sources[^1] = reader with { Setup = setup };
        }
    }

    private static (IReadOnlyList<ExecutionNode> State, List<ExecutionNode> Setup) CreateRepeatedParse(
        ExecutionInterpretSource parse
    )
    {
        // Object-typed operands compare by identity. Repeated rows forward the same immutable
        // instance. Distinct strings must never require a scan of their shared prefix.
        var previous = new ExecutionVariable(parse.Rows.Name + "PreviousText", typeof(object));
        var key = new ExecutionVariable(parse.Rows.Name + "TextKey", typeof(object));
        var result = parse.Rows with { GeneratedRowTypeName = parse.InterpreterTypeName };
        var current = parse.Rows with { Name = parse.Rows.Name + "Current" };
        var input = parse.Arguments[0];
        var miss = new ExecutionBinary(
            BinaryOpKind.Or,
            new ExecutionIsNullCheck(new ExecutionVariableRead(result), false, typeof(bool)),
            new ExecutionBinary(
                BinaryOpKind.NotEqual,
                new ExecutionVariableRead(previous),
                new ExecutionVariableRead(key),
                typeof(bool)
            ),
            typeof(bool)
        );
        return (
            [
                new ExecutionLet(key, new ExecutionLiteral(null, typeof(object))),
                new ExecutionLet(previous, new ExecutionLiteral(null, typeof(object))),
                new ExecutionLet(result, new ExecutionLiteral(null, typeof(object))),
            ],
            [
                new ExecutionAssign(key, input),
                new ExecutionIf(
                    miss,
                    new ExecutionBlock([
                        parse with
                        {
                            Rows = current,
                        },
                        new ExecutionAssign(result, new ExecutionVariableRead(current)),
                        new ExecutionAssign(previous, new ExecutionVariableRead(key)),
                    ])
                ),
            ]
        );
    }
}
