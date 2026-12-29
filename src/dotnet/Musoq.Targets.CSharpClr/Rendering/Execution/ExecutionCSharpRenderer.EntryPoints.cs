using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    public MethodDeclarationSyntax RenderMethod(ExecutionPlan plan, string methodName) =>
        RenderMethod(plan, methodName, methodName);

    public MethodDeclarationSyntax RenderMethod(ExecutionPlan plan, string methodName, string queryIdentifier)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodName);
        ArgumentException.ThrowIfNullOrWhiteSpace(queryIdentifier);
        var context = InitializeRenderContext(plan);
        return RenderMethod(plan, methodName, queryIdentifier, context);
    }

    internal MethodDeclarationSyntax RenderMethod(
        ExecutionPlan plan,
        string methodName,
        string queryIdentifier,
        ExecutionRenderContext context
    )
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodName);
        ArgumentException.ThrowIfNullOrWhiteSpace(queryIdentifier);
        ArgumentNullException.ThrowIfNull(context);
        var session = context.Session;
        session.QueryIdentifier = queryIdentifier;

        session.TypedStoredTableResults = CreateTypedStoredTableResults(plan);
        session.ColumnarStoredTableResultsByTableName = CreateColumnarStoredTableResultsByTableName(
            plan,
            session.TypedStoredTableResults
        );
        session.IncludeCteIndexResults = PlanUsesCteIndexResults(plan);
        session.IncludeCteRowResults = session.TypedStoredTableResults.Count > 0;
        session.IncludeTableResults = PlanUsesTableResults(plan, session.TypedStoredTableResults);
        session.GeneratedRowVariableTypeNamesByName = CollectGeneratedRowVariableTypeNames(
            plan.Body,
            session.TypedStoredTableResults
        );
        session.GeneratedRowConstructorUsagesByType = CollectGeneratedRowConstructorUsages(
            plan.Body,
            session.TypedStoredTableResults
        );
        session.TypedRowBufferVariables = CreateTypedRowBufferVariables(plan);
        session.SingleKeyAggregateUpdateHelpersByBlock = CollectSingleKeyAggregateUpdateHelpersByBlock(plan.Body);
        session.EnumerableTraversalHelpersByBlock = CollectEnumerableTraversalHelpersByBlock(plan.Body, context);

        var method = CreateQueryMethod(methodName, RenderMethodBody(plan, queryIdentifier, context), context);
        if (plan.Body.Nodes.Any(static node => node is ExecutionReturnDesc))
            return method.WithReturnType(
                Microsoft.CodeAnalysis.CSharp.SyntaxFactory.ParseTypeName("IQueryResult<Row>")
            );
        return plan.FinalResult == null ? method : method.WithReturnType(CreateListTypeSyntax("Row"));
    }

    public BlockSyntax RenderBlock(ExecutionBlock block)
    {
        return RenderBlock(block, CreateIsolatedRenderContext());
    }

    private BlockSyntax RenderScopedBlock(ExecutionBlock block, ExecutionRenderContext context) =>
        RenderWithStoredRowsCacheScope(context, () => RenderBlock(block, context));

    private BlockSyntax RenderBlock(ExecutionBlock block, ExecutionRenderContext context)
    {
        ArgumentNullException.ThrowIfNull(block);
        var session = context.Session;
        session.ValueCaptureScope ??= block;
        if (
            !session.SuppressedEnumerableTraversalHelperBlocks.Contains(block)
            && session.EnumerableTraversalHelpersByBlock.TryGetValue(block, out var traversalHelper)
        )
        {
            return StatementEmitter.CreateBlock(CreateEnumerableTraversalInvocation(traversalHelper));
        }
        if (
            !session.SuppressSingleKeyAggregateUpdateHelpers
            && session.SingleKeyAggregateUpdateHelpersByBlock.TryGetValue(block, out var helper)
        )
        {
            return StatementEmitter.CreateBlock(CreateSingleKeyAggregateUpdateInvocation(helper));
        }
        return StatementEmitter.CreateBlock(RenderBlockNodes(block.Nodes, context));
    }

    private BlockSyntax RenderMethodBody(ExecutionPlan plan, string queryIdentifier, ExecutionRenderContext context)
    {
        var session = context.Session;
        var block = plan.Body;
        session.StoredRowsCacheNames = CreateStoredRowsCacheNames(block, session.TypedStoredTableResults);
        session.DeclaredStoredRowsCaches = [];
        session.TableRowShapesByVariableName = CreateTableRowShapeMap(block);
        session.GeneratedRowVariableTypeNamesByName = CollectGeneratedRowVariableTypeNames(
            block,
            session.TypedStoredTableResults
        );
        session.StoredGeneratedRowsLoopNameCounts = [];
        session.TypedRowBufferVariables = CreateTypedRowBufferVariables(plan);
        session.RegexMatchTimeout = plan.RegexMatchTimeout;
        session.OperatorCatalog = ExecutionPlanOperatorCatalog.Create(plan);
        session.ProfileRecorderInScope = IsInstrumentationEnabled;

        var statements = new List<StatementSyntax>();
        if (!session.IsSubqueryHelper)
            statements.AddRange(
                CreateQueryRunContextAliasStatements(
                    session.UseQueryRunContext,
                    queryIdentifier: queryIdentifier,
                    usesTolerantInterpretation: session.UsesTolerantInterpretation
                )
            );

        statements.AddRange(CreateOpeningPhaseStatements(block, queryIdentifier));
        statements.AddRange(CreateExecutionStateDeclarations(plan, context));
        if (!_renderOptions.IsMetadataOnly && !session.IsSubqueryHelper)
        {
            statements.AddRange(CreateScriptParameterBindingStatements(plan, context));
            statements.AddRange(CreateScriptVariableBindingStatements());
        }
        statements.AddRange(CreateLikeMatcherStateDeclarations(plan, context));
        statements.AddRange(
            CollectMethodCallCaches(block).Select(cache => RenderCreateObject(new ExecutionCreateObject(cache)))
        );

        var bodyStatements = RenderMethodStatements(block, context);
        var operatorProfileUsage = CollectOperatorProfileUsage(bodyStatements);
        statements.AddRange(
            CreateOperatorHandleDeclarations(operatorProfileUsage, context)
                .Concat(CreateOperatorCounterDeclarations(operatorProfileUsage, context))
        );

        foreach (var statement in bodyStatements)
        {
            if (statement is ReturnStatementSyntax)
                statements.AddRange(
                    CreateOperatorCounterFlushStatements(operatorProfileUsage, context)
                        .Append(CreateClosingPhaseStatement(queryIdentifier, session))
                );

            statements.Add(statement);
        }

        return CreateProfileExceptionBoundaryBlock(statements, context);
    }
}
