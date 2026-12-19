using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Diagnostics;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private static bool TryCreateDynamicDirectProjectionMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        string queryIdentifier,
        string rowsMethodName,
        StreamResultInfo resultInfo,
        FinalProjectionSinkPlan sinkPlan,
        bool useQueryRunContext,
        out MethodDeclarationSyntax rowsMethod,
        out QueryMethodRenderMetadata metadata
    )
    {
        if (
            !TryCreateFinalSinkMethod(
                plan,
                executionRenderer,
                sinkPlan,
                ExecutionCSharpRenderer.CreateOpeningPhaseStatements(plan.Body, queryIdentifier),
                setup =>
                    CreateDynamicDirectProjectionMethod(
                        rowsMethodName,
                        resultInfo,
                        executionRenderer,
                        setup.ProjectionLoop,
                        setup.SourceSetupStatements,
                        plan.Body,
                        queryIdentifier,
                        setup.RenderContext,
                        setup.EntryStatementCount,
                        useQueryRunContext
                    ),
                useQueryRunContext,
                out rowsMethod,
                out metadata
            )
        )
        {
            return false;
        }

        return true;
    }

    private static MethodDeclarationSyntax CreateDynamicDirectProjectionMethod(
        string rowsMethodName,
        StreamResultInfo resultInfo,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        IReadOnlyList<StatementSyntax> sourceSetupStatements,
        ExecutionBlock planBody,
        string queryIdentifier,
        ExecutionRenderContext renderContext,
        int entryStatementCount,
        bool useQueryRunContext
    )
    {
        const string sourceRowsName = "__musoqTableSourceRows";
        var statements = new List<StatementSyntax>(sourceSetupStatements.Take(entryStatementCount));
        IEnumerable<StatementSyntax> setup = sourceSetupStatements.Skip(entryStatementCount);
        StatementSyntax projection;
        if (projectionLoop.CanUseParallel)
        {
            setup = setup.Append(
                CreateSourceRowsLocalDeclaration(executionRenderer, projectionLoop, sourceRowsName, renderContext)
            );
            projection = SyntaxFactory.ForEachStatement(
                SyntaxFactory.IdentifierName("var"),
                SyntaxFactory.Identifier("__musoqProjectedRow"),
                CreateTableRowsChunkedParallelExpression(
                    resultInfo,
                    executionRenderer,
                    projectionLoop,
                    sourceRowsName,
                    renderContext
                ),
                SyntaxFactory.Block(
                    SyntaxFactory.YieldStatement(
                        SyntaxKind.YieldReturnStatement,
                        SyntaxFactory.IdentifierName("__musoqProjectedRow")
                    )
                )
            );
        }
        else
        {
            projection = executionRenderer.RenderSerialProjectionLoop(
                projectionLoop,
                executionRenderer.RenderFinalSinkExpression(projectionLoop.SourceRows, renderContext),
                row => executionRenderer.RenderFinalSinkGeneratedRowCreation(row, renderContext),
                renderContext
            );
        }
        statements.Add(CreateProjectionExecution(planBody, queryIdentifier, setup, projection));

        return SyntaxFactory
            .MethodDeclaration(
                SyntaxFactory.ParseTypeName($"IEnumerable<{resultInfo.RowTypeName}>"),
                SyntaxFactory.Identifier(rowsMethodName)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)))
            .WithParameterList(
                useQueryRunContext
                    ? MethodDeclarationHelper.CreateTypedRunContextParameterList()
                    : MethodDeclarationHelper.CreateStandardParameterList()
            )
            .WithBody(SyntaxFactory.Block(statements));
    }

    private static IEnumerable<StatementSyntax> CreateDirectProjectionPhaseStatements(
        ExecutionBlock block,
        string queryIdentifier,
        QueryPhase firstPhase,
        QueryPhase? secondPhase = null,
        QueryPhase? thirdPhase = null,
        bool useInstanceHandler = true
    )
    {
        foreach (var boundary in block.Nodes.OfType<ExecutionPhaseBoundary>())
        {
            if (boundary.Phase != firstPhase && boundary.Phase != secondPhase && boundary.Phase != thirdPhase)
                continue;

            yield return QueryEmitter.GeneratePhaseChangeStatement(
                queryIdentifier + boundary.QueryIdSuffix,
                boundary.Phase,
                useInstanceHandler
            );
        }
    }

    private static bool TryCreateTableShapeStreamingMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        string queryIdentifier,
        string shapeRowsMethodName,
        string rowsMethodName,
        FinalOutputPlan output,
        bool useQueryRunContext,
        bool includeProfileRecorderParameter,
        out MethodDeclarationSyntax shapeRowsMethod,
        out MethodDeclarationSyntax rowsAdapterMethod,
        out QueryMethodRenderMetadata metadata
    )
    {
        var resultInfo = output.Result;
        metadata = new QueryMethodRenderMetadata(
            FinalResultSinkKind.RowEnumerable,
            output.UsesResultBuffer ? QueryResultRowPathKind.BufferedRows : QueryResultRowPathKind.DirectRows,
            output.UsesResultBuffer
        );
        if (!output.IsSupported)
        {
            shapeRowsMethod = null!;
            rowsAdapterMethod = null!;
            return false;
        }

        var bufferFinalShapes = output.BufferFinalRows;
        shapeRowsMethod = executionRenderer.RenderFinalShapeRowsMethod(
            plan,
            shapeRowsMethodName,
            queryIdentifier,
            resultInfo.TableName,
            resultInfo.ShapeTypeName,
            resultInfo.ShapeFields,
            useQueryRunContext: useQueryRunContext,
            includeProfileRecorderParameter: includeProfileRecorderParameter,
            outputPlan: output
        );
        rowsAdapterMethod = CreateTableRowsAdapterMethod(
            rowsMethodName,
            shapeRowsMethodName,
            output,
            useQueryRunContext,
            includeProfileRecorderParameter,
            wrapProfiledShapeRows: includeProfileRecorderParameter
                && !bufferFinalShapes
                && executionRenderer.IsFullProfilingEnabledForGeneratedCode
        );
        return true;
    }

    private static bool TryCreateTypedShapeStreamingMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        string queryIdentifier,
        string shapeRowsMethodName,
        string rowsMethodName,
        TypedOutputBinding binding,
        StreamResultInfo resultInfo,
        out MethodDeclarationSyntax shapeRowsMethod,
        out MethodDeclarationSyntax typedRowsMethod,
        out QueryMethodRenderMetadata metadata
    )
    {
        StreamResultInfoResolver.TryResolveRenderPlan(plan, out var renderPlan);
        var output = renderPlan.FinalSinkPlans.TypedOutput;
        metadata = new QueryMethodRenderMetadata(
            FinalResultSinkKind.RowEnumerable,
            output.UsesResultBuffer ? QueryResultRowPathKind.BufferedRows : QueryResultRowPathKind.DirectRows,
            output.UsesResultBuffer
        );
        if (!output.IsSupported)
        {
            shapeRowsMethod = null!;
            typedRowsMethod = null!;
            return false;
        }

        shapeRowsMethod = executionRenderer.RenderFinalShapeRowsMethod(
            plan,
            shapeRowsMethodName,
            queryIdentifier,
            resultInfo.TableName,
            resultInfo.ShapeTypeName,
            resultInfo.ShapeFields,
            useQueryRunContext: true,
            outputPlan: output
        );
        typedRowsMethod = CreateTypedRowsAdapterMethod(rowsMethodName, shapeRowsMethodName, binding, resultInfo);
        metadata = new QueryMethodRenderMetadata(
            FinalResultSinkKind.TypedSerialEnumerable,
            output.UsesResultBuffer ? QueryResultRowPathKind.BufferedRows : QueryResultRowPathKind.DirectRows,
            output.UsesResultBuffer
        );
        return true;
    }

    private static ExpressionSyntax CreateTableRowsChunkedParallelExpression(
        StreamResultInfo resultInfo,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        string sourceRowsName,
        ExecutionRenderContext renderContext
    )
    {
        return projectionLoop.OptionalProjectionBody == null
            ? CreateProjectRowsChunkedParallelInvocation(
                resultInfo,
                executionRenderer,
                projectionLoop,
                sourceRowsName,
                renderContext
            )
            : CreateProjectOptionalRowsChunkedParallelInvocation(
                resultInfo,
                executionRenderer,
                projectionLoop,
                sourceRowsName,
                renderContext
            );
    }

    private static InvocationExpressionSyntax CreateProjectRowsChunkedParallelInvocation(
        StreamResultInfo resultInfo,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        string sourceRowsName,
        ExecutionRenderContext? renderContext = null
    )
    {
        return CreateFinalProjectionInvocation(
            new FinalProjectionInvocationSpec(
                FinalProjectionInvocationKind.TableChunkedRowsParallel,
                CreateSourceTypeSyntax(projectionLoop.Source),
                SyntaxFactory.ParseTypeName(resultInfo.RowTypeName),
                sourceRowsName,
                CreatePredicateLambda(executionRenderer, projectionLoop, renderContext),
                CreateTableProjectionLambda(executionRenderer, projectionLoop, renderContext),
                projectionLoop.MaxDegreeOfParallelism
            )
        );
    }

    private static InvocationExpressionSyntax CreateProjectOptionalRowsChunkedParallelInvocation(
        StreamResultInfo resultInfo,
        ExecutionCSharpRenderer executionRenderer,
        TypedProjectionLoop projectionLoop,
        string sourceRowsName,
        ExecutionRenderContext renderContext
    )
    {
        var optionalProjectionBody =
            projectionLoop.OptionalProjectionBody
            ?? throw new InvalidOperationException("Optional row projection requires an optional projection body.");

        return SyntaxFactory
            .InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName(nameof(EvaluationHelper)),
                    SyntaxFactory
                        .GenericName(nameof(EvaluationHelper.ProjectChunkedRowsParallel))
                        .WithTypeArgumentList(
                            SyntaxFactory.TypeArgumentList(
                                SyntaxFactory.SeparatedList([
                                    CreateSourceTypeSyntax(projectionLoop.Source),
                                    SyntaxFactory.ParseTypeName(resultInfo.RowTypeName),
                                ])
                            )
                        )
                )
            )
            .WithArgumentList(
                CreateArgumentList(
                    SyntaxFactory.IdentifierName(sourceRowsName),
                    SyntaxFactory.LiteralExpression(
                        SyntaxKind.NumericLiteralExpression,
                        SyntaxFactory.Literal(projectionLoop.MaxDegreeOfParallelism)
                    ),
                    RenderFinalSinkOptionalGeneratedRowProjection(
                        executionRenderer,
                        optionalProjectionBody,
                        projectionLoop.Source,
                        renderContext
                    ),
                    SyntaxFactory.IdentifierName("token")
                )
            );
    }

    private static MethodDeclarationSyntax CreateTableRowsAdapterMethod(
        string rowsMethodName,
        string shapeRowsMethodName,
        FinalOutputPlan output,
        bool useQueryRunContext,
        bool includeProfileRecorderParameter = false,
        bool wrapProfiledShapeRows = false
    )
    {
        const string shapeRowName = "__musoqShapeRow";
        var arguments = useQueryRunContext
            ? "queryContext"
            : "provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token";
        if (includeProfileRecorderParameter)
            arguments += ", profileRecorder";
        var shapeRowsCall = $"{shapeRowsMethodName}({arguments})";
        ExpressionSyntax shapeRowsExpression = SyntaxFactory.ParseExpression(shapeRowsCall);
        if (wrapProfiledShapeRows)
        {
            shapeRowsExpression = SyntaxFactory
                .InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory
                            .GenericName(nameof(ProfiledOperatorEnumerable<object>))
                            .WithTypeArgumentList(
                                SyntaxFactory.TypeArgumentList(
                                    SyntaxFactory.SingletonSeparatedList<TypeSyntax>(
                                        SyntaxFactory.ParseTypeName(output.RowTypeName)
                                    )
                                )
                            ),
                        SyntaxFactory.IdentifierName(nameof(ProfiledOperatorEnumerable<object>.Create))
                    )
                )
                .WithArgumentList(
                    CreateArgumentList(
                        shapeRowsExpression,
                        SyntaxFactory.IdentifierName("profileRecorder"),
                        SyntaxFactory.BinaryExpression(
                            SyntaxKind.CoalesceExpression,
                            SyntaxFactory.ConditionalAccessExpression(
                                SyntaxFactory.IdentifierName("profileRecorder"),
                                SyntaxFactory.InvocationExpression(
                                    SyntaxFactory.MemberBindingExpression(
                                        SyntaxFactory.IdentifierName(
                                            nameof(QueryProfileRecorder.GetCurrentOperatorScopeDepth)
                                        )
                                    )
                                )
                            ),
                            SyntaxFactory.LiteralExpression(
                                SyntaxKind.NumericLiteralExpression,
                                SyntaxFactory.Literal(0)
                            )
                        )
                    )
                );
        }

        // Public readers call this method only after the first MoveNext. A sort can return
        // its owned storage directly, and a yielding source already has its own iterator.
        var body = output.RequiresRowConversion
            ? SyntaxFactory.Block(
                SyntaxFactory.ForEachStatement(
                    SyntaxFactory.IdentifierName("var"),
                    SyntaxFactory.Identifier(shapeRowName),
                    shapeRowsExpression,
                    SyntaxFactory.Block(
                        SyntaxFactory.YieldStatement(
                            SyntaxKind.YieldReturnStatement,
                            CreateFinalTableRowExpression(output, shapeRowName)
                        )
                    )
                )
            )
            : SyntaxFactory.Block(SyntaxFactory.ReturnStatement(shapeRowsExpression));

        return SyntaxFactory
            .MethodDeclaration(
                SyntaxFactory.ParseTypeName($"IEnumerable<{output.ResultRowTypeName}>"),
                SyntaxFactory.Identifier(rowsMethodName)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)))
            .WithParameterList(CreateTableRowsAdapterParameterList(useQueryRunContext, includeProfileRecorderParameter))
            .WithBody(body);
    }

    internal static ExpressionSyntax CreateFinalTableRowExpression(FinalOutputPlan output, string shapeRowName)
    {
        if (output.UsesGeneratedRow || output.ReturnsOwnedRows)
            return SyntaxFactory.IdentifierName(shapeRowName);

        var rowArguments = output
            .Result.ShapeFields.Select(field =>
                SyntaxFactory.Argument(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(shapeRowName),
                        SyntaxFactory.IdentifierName(
                            EscapeIdentifier(GeneratedRowNamingPolicy.GetGeneratedFieldName(field))
                        )
                    )
                )
            )
            .ToArray();
        return SyntaxFactory
            .ObjectCreationExpression(SyntaxFactory.ParseTypeName(output.Result.RowTypeName))
            .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(rowArguments)));
    }

    private static ParameterListSyntax CreateTableRowsAdapterParameterList(
        bool useQueryRunContext,
        bool includeProfileRecorderParameter
    )
    {
        var parameterList = useQueryRunContext
            ? MethodDeclarationHelper.CreateTypedRunContextParameterList()
            : MethodDeclarationHelper.CreateStandardParameterList();
        return includeProfileRecorderParameter
            ? parameterList.AddParameters(
                SyntaxFactory
                    .Parameter(SyntaxFactory.Identifier("profileRecorder"))
                    .WithType(SyntaxFactory.IdentifierName("QueryProfileRecorder"))
            )
            : parameterList;
    }

    private static MethodDeclarationSyntax CreateTypedRowsAdapterMethod(
        string rowsMethodName,
        string shapeRowsMethodName,
        TypedOutputBinding binding,
        StreamResultInfo resultInfo
    )
    {
        const string shapeRowName = "__musoqShapeRow";
        var shapeRowsCall = $"{shapeRowsMethodName}(queryContext)";
        var values = resultInfo
            .ShapeFields.Select(field =>
                (ExpressionSyntax)
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(shapeRowName),
                        SyntaxFactory.IdentifierName(
                            EscapeIdentifier(GeneratedRowNamingPolicy.GetGeneratedFieldName(field))
                        )
                    )
            )
            .ToArray();
        var yieldRow = SyntaxFactory.YieldStatement(
            SyntaxKind.YieldReturnStatement,
            binding.CreateOutputExpression(values)
        );
        var body = SyntaxFactory.Block(
            SyntaxFactory.ForEachStatement(
                SyntaxFactory.IdentifierName("var"),
                SyntaxFactory.Identifier(shapeRowName),
                SyntaxFactory.ParseExpression(shapeRowsCall),
                SyntaxFactory.Block(yieldRow)
            )
        );

        return SyntaxFactory
            .MethodDeclaration(
                SyntaxFactory
                    .GenericName(nameof(IEnumerable<object>))
                    .WithTypeArgumentList(
                        SyntaxFactory.TypeArgumentList(
                            SyntaxFactory.SingletonSeparatedList<TypeSyntax>(CreateTypeSyntax(binding.OutputType))
                        )
                    ),
                SyntaxFactory.Identifier(rowsMethodName)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)))
            .WithParameterList(MethodDeclarationHelper.CreateTypedRunContextParameterList())
            .WithBody(body);
    }
}
