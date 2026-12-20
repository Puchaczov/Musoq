namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private ExecutionSourceLoop CreateHashBuildLoop(ref HashJoinBuildContext context, ExecutionBlock matchedBody)
    {
        var hashAdd = new ExecutionHashAdd(
            context.Hash,
            CreateHashJoinKeyExpression(context.Join.BuildKeys, context.ConversionLookup, context.KeyType),
            context.Sides.Build.Variable,
            context.KeyType,
            context.Sides.Build.Variable.Type.ResolveClrType(),
            context.Sides.Build.Variable.GeneratedRowTypeName
        );
        var build = context.Sides.Build;
        var loop = CreateHashBuildLoop(ref build, hashAdd, matchedBody);
        if (!ReferenceEquals(build, context.Sides.Build))
            context = context with
            {
                Sources = ReplaceBuildSource(context.Sources, context.Sides.Build, build),
                Sides = context.Sides with { Build = build },
            };
        return loop;
    }

    private ExecutionSourceLoop CreateHashBuildLoop(
        ref JoinSource build,
        ExecutionHashAdd hashAdd,
        ExecutionBlock? matchedBody
    )
    {
        if (build.FusedHashBuild is not { } fused)
        {
            var loop = CreateSourceLoop(build.Shape, build.Rows, build.Variable, new ExecutionBlock([hashAdd]));
            var sizing = ExecutionStrategies.SelectStreamedHashSizing(build.Node);
            return ExecutionHashReservation.Bind(loop, hashAdd.Hash, sizing);
        }

        var buildNodes = CreateFusedHashBuildNodes(ref build, fused, hashAdd, matchedBody);
        return CreateSourceLoop(
            fused.ProducerShape,
            build.Rows,
            fused.ProducerVariable,
            new ExecutionBlock(buildNodes)
        );
    }
}
