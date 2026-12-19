using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using Musoq.Evaluator.Diagnostics;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private IReadOnlyList<ExpressionSyntax> CreateParallelRunnerConstructorArguments(
        IReadOnlyList<CapturedLocal> captures,
        ExecutionRenderContext context
    )
    {
        var arguments = new List<ExpressionSyntax>
        {
            SyntaxFactory.IdentifierName("provider"),
            SyntaxFactory.IdentifierName("sourceRuntimeSettingsBySourceContextId"),
            SyntaxFactory.IdentifierName("sourceExecutionPlans"),
            SyntaxFactory.IdentifierName("logger"),
            SyntaxFactory.IdentifierName("token"),
            SyntaxFactory.IdentifierName("__musoqProgressContext"),
            SyntaxFactory.IdentifierName("OnDataSourceProgress"),
            SyntaxFactory.IdentifierName("OnQueryProgress"),
        };

        arguments.Add(SyntaxFactory.IdentifierName("OnPhaseChanged"));

        if (IsInstrumentationEnabled)
            arguments.Add(SyntaxFactory.IdentifierName(ProfileRecorderVariableName));

        if (context.Session.IncludeTableResults)
            arguments.Add(SyntaxFactory.IdentifierName("_tableResults"));

        if (context.Session.IncludeCteRowResults)
            arguments.Add(SyntaxFactory.IdentifierName("_cteRowResults"));

        if (context.Session.IncludeCteIndexResults)
            arguments.Add(SyntaxFactory.IdentifierName("_cteIndexResults"));

        arguments.AddRange(captures.Select(CreateCapturedLocalArgument));
        return arguments;
    }

    private IReadOnlyList<ParameterSyntax> CreateParallelRunnerConstructorParameters(
        IReadOnlyList<CapturedLocal> captures,
        ExecutionRenderContext context
    )
    {
        return
        [
            .. CreateParallelRunnerRuntimeMembers(context)
                .Select(static member => CreateParameter(member.ParameterName, member.Type)),
            .. captures.Select(CreateCapturedLocalParameter),
        ];
    }

    private ParameterListSyntax CreateParallelTaskParameterList(
        IReadOnlyList<CapturedLocal> captures,
        ExecutionRenderContext context
    )
    {
        return SyntaxFactory.ParameterList(
            SyntaxFactory.SeparatedList([
                .. CreateParallelRunnerRuntimeMembers(context)
                    .Select(static member => CreateParameter(member.ParameterName, member.Type)),
                .. captures.Select(CreateCapturedLocalParameter),
            ])
        );
    }

    private IReadOnlyList<ExpressionSyntax> CreateParallelRunnerStaticTaskArguments(
        IReadOnlyList<CapturedLocal> captures,
        ExecutionRenderContext context
    )
    {
        return
        [
            .. CreateParallelRunnerRuntimeMembers(context)
                .Select(static member => (ExpressionSyntax)SyntaxFactory.IdentifierName(member.FieldName)),
            .. captures.Select(capture =>
                (ExpressionSyntax)SyntaxFactory.IdentifierName(CreateParallelRunnerCapturedFieldName(capture))
            ),
        ];
    }

    private static string CreateParallelRunnerCapturedFieldName(CapturedLocal capture)
    {
        return $"_{capture.Name}";
    }

    private IReadOnlyList<ParallelRunnerRuntimeMember> CreateParallelRunnerRuntimeMembers(
        ExecutionRenderContext context
    )
    {
        var members = new List<ParallelRunnerRuntimeMember>
        {
            new("provider", "_provider", CreateTypeSyntax(typeof(ISchemaProvider))),
            new(
                "sourceRuntimeSettingsBySourceContextId",
                "_sourceRuntimeSettingsBySourceContextId",
                SyntaxFactory.ParseTypeName("IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>")
            ),
            new(
                "sourceExecutionPlans",
                "_sourceExecutionPlans",
                SyntaxFactory.ParseTypeName("IReadOnlyDictionary<string, SourceExecutionPlan>")
            ),
            new("logger", "_logger", CreateTypeSyntax(typeof(ILogger))),
            new("token", "_token", CreateTypeSyntax(typeof(CancellationToken))),
            new("__musoqProgressContext", "_musoqProgressContext", SyntaxFactory.ParseTypeName("QueryRunContext?")),
            new("OnDataSourceProgress", "_onDataSourceProgress", CreateTypeSyntax(typeof(DataSourceEventHandler))),
            new("OnQueryProgress", "_onQueryProgress", CreateTypeSyntax(typeof(QueryProgressEventHandler))),
            new("OnPhaseChanged", "_onPhaseChanged", SyntaxFactory.ParseTypeName("Action<string, QueryPhase>")),
        };

        if (IsInstrumentationEnabled)
        {
            members.Add(
                new ParallelRunnerRuntimeMember(
                    ProfileRecorderVariableName,
                    $"_{ProfileRecorderVariableName}",
                    CreateTypeSyntax(typeof(QueryProfileRecorder))
                )
            );
        }

        if (context.Session.IncludeTableResults)
        {
            members.Add(
                new ParallelRunnerRuntimeMember(
                    "_tableResults",
                    "_tableResults",
                    SyntaxFactory
                        .ArrayType(CreateTypeSyntax(typeof(List<Row>)))
                        .WithRankSpecifiers(
                            SyntaxFactory.SingletonList(
                                SyntaxFactory.ArrayRankSpecifier(
                                    SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                                        SyntaxFactory.OmittedArraySizeExpression()
                                    )
                                )
                            )
                        )
                )
            );
        }

        if (context.Session.IncludeCteRowResults)
            members.Add(
                new ParallelRunnerRuntimeMember("_cteRowResults", "_cteRowResults", CreateCteRowResultsTypeSyntax())
            );

        if (context.Session.IncludeCteIndexResults)
            members.Add(
                new ParallelRunnerRuntimeMember(
                    "_cteIndexResults",
                    "_cteIndexResults",
                    CreateCteIndexResultsTypeSyntax()
                )
            );

        return members;
    }
}
