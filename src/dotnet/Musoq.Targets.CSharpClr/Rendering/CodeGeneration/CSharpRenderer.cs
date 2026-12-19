using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private readonly RenderContext _context;
    private readonly CSharpClrExecutionBindingContext _executionBindings;

    public CSharpRenderer(RenderContext context)
        : this(context, new CSharpClrExecutionBindingContext()) { }

    internal CSharpRenderer(RenderContext context, CSharpClrExecutionBindingContext executionBindings)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _executionBindings = executionBindings ?? new CSharpClrExecutionBindingContext();
    }

    public CompilationUnitSyntax RenderCompilationUnit(
        string queryIdentifier,
        int inMemoryTableCount = 0,
        int cteIndexResultCount = 0,
        string? runMethodNameOverride = null
    )
    {
        var classRenderer = new CompiledQueryClassRenderer(_context);
        return classRenderer.Render(queryIdentifier, inMemoryTableCount, cteIndexResultCount, runMethodNameOverride);
    }

    public ExecutionQueryRenderOutcome TryRenderExecutionQueryMethod(ExecutionPlan plan, string queryIdentifier)
    {
        plan = TableViaRowsResultInfoResolver.BindReturnedRows(plan);
        var executionRenderer = new ExecutionCSharpRenderer(
            _context.ScriptParameterDefinitions,
            _context.ScriptVariableDefinitions,
            _context.InstrumentationMode,
            _executionBindings,
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled ? "" : "_Profiled",
            _context.IsMetadataOnly
        );
        var unprofiledExecutionRenderer =
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled
                ? executionRenderer
                : new ExecutionCSharpRenderer(
                    _context.ScriptParameterDefinitions,
                    _context.ScriptVariableDefinitions,
                    QueryInstrumentationMode.Disabled,
                    _executionBindings,
                    metadataOnly: _context.IsMetadataOnly
                );
        var unsupportedReason = executionRenderer.GetUnsupportedReason(plan);
        if (unsupportedReason != null)
            return ExecutionQueryRenderOutcome.Unsupported(unsupportedReason);

        foreach (var member in unprofiledExecutionRenderer.RenderSubqueryMembers(plan))
            _context.AddClassMember(member);
        if (!ReferenceEquals(executionRenderer, unprofiledExecutionRenderer))
            foreach (var member in executionRenderer.RenderSubqueryMembers(plan))
                AddCompatibleExecutionMember(member);

        var hasTableViaRowsRenderPlan = TryGetTableViaRowsRenderPlan(plan, out var precomputedRenderPlan);
        var tableDirectSink = hasTableViaRowsRenderPlan
            ? precomputedRenderPlan.FinalSinkPlans.TableDirectProjection
            : null;
        var omitFinalShapeClass =
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled
            && tableDirectSink?.IsAccepted == true
            && _context.ResultMode == QueryResultMode.Rows
            && tableDirectSink.ProjectionLoop?.CanUseParallel == false
            && tableDirectSink.ProjectionLoop?.OptionalProjectionBody != null;
        AddExecutionClassMembers(
            unprofiledExecutionRenderer,
            plan,
            hasTableViaRowsRenderPlan ? precomputedRenderPlan.ResultInfo : null,
            omitFinalShapeClass
        );
        if (_context.InstrumentationMode != QueryInstrumentationMode.Disabled)
        {
            AddExecutionClassMembers(
                executionRenderer,
                plan,
                hasTableViaRowsRenderPlan ? precomputedRenderPlan.ResultInfo : null,
                omitFinalShapeClass
            );
        }
        if (
            hasTableViaRowsRenderPlan
            && executionRenderer.TryGetTableColumnMetadataFieldName(
                plan,
                precomputedRenderPlan.ResultInfo.TableName,
                precomputedRenderPlan.ResultInfo.Columns,
                out var columnsFieldName
            )
        )
        {
            precomputedRenderPlan = precomputedRenderPlan with
            {
                ResultInfo = precomputedRenderPlan.ResultInfo with { ColumnsFieldName = columnsFieldName },
            };
        }

        _context.IsDescription = plan.Body.Nodes.Any(static node => node is ExecutionReturnDesc);
        if (
            _context.ResultMode == QueryResultMode.Rows
            && hasTableViaRowsRenderPlan
            && _context.InstrumentationMode == QueryInstrumentationMode.Disabled
        )
            AddAsyncProjection(
                plan,
                executionRenderer,
                queryIdentifier,
                precomputedRenderPlan.FinalSinkPlans.TableDirectProjection,
                null
            );
        if (_context.ResultMode == QueryResultMode.Rows && !_context.IsDescription)
            return RenderTableViaRowsExecutionQueryMethod(
                plan,
                executionRenderer,
                unprofiledExecutionRenderer,
                queryIdentifier,
                precomputedRenderPlan
            );

        if (_context.ResultMode == QueryResultMode.TypedEnumerable)
            return RenderTypedEnumerableExecutionQueryMethod(plan, executionRenderer, queryIdentifier);

        var methodName = QueryMethodNameResolver.Resolve(_context, queryIdentifier);
        if (_context.InstrumentationMode != QueryInstrumentationMode.Disabled)
        {
            _context.AddClassMember(
                executionRenderer.RenderMethod(
                    plan,
                    QueryMethodNameResolver.ResolveProfiled(methodName),
                    queryIdentifier
                )
            );
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(
                    methodName,
                    unprofiledExecutionRenderer.RenderMethod(plan, methodName, queryIdentifier),
                    CreateTableDirectMetadata()
                )
            );
        }

        return ExecutionQueryRenderOutcome.Rendered(
            new QueryMethodRenderResult(
                methodName,
                executionRenderer.RenderMethod(plan, methodName, queryIdentifier),
                CreateTableDirectMetadata()
            )
        );
    }

    private ExecutionQueryRenderOutcome RenderTableViaRowsExecutionQueryMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        ExecutionCSharpRenderer unprofiledExecutionRenderer,
        string queryIdentifier,
        TableViaRowsRenderPlan renderPlan
    )
    {
        if (renderPlan == null)
            return ExecutionQueryRenderOutcome.Unsupported(
                "TableViaRows result mode requires final select-shape result metadata."
            );

        var tableMethodName = QueryMethodNameResolver.ResolveTable(_context, queryIdentifier);
        var rowsMethodName = QueryMethodNameResolver.ResolveRows(_context, queryIdentifier);
        var shapeRowsMethodName = QueryMethodNameResolver.ResolveShapeRows(_context, queryIdentifier);
        var resultInfo = renderPlan.ResultInfo;
        var tableDirectRowsMetadata = CreateTableDirectMetadata();
        _context.SetTableViaRowsResult(resultInfo);

        if (
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled
            && TryCreateTableDirectProjectionMethod(
                plan,
                executionRenderer,
                queryIdentifier,
                rowsMethodName,
                resultInfo,
                renderPlan.FinalSinkPlans.TableDirectProjection,
                useQueryRunContext: true,
                out var tableDirectRowsMethod,
                out tableDirectRowsMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(rowsMethodName, tableDirectRowsMethod, tableDirectRowsMetadata)
            );
        }

        if (
            TryCreateTableShapeStreamingMethods(
                plan,
                executionRenderer,
                unprofiledExecutionRenderer,
                queryIdentifier,
                shapeRowsMethodName,
                rowsMethodName,
                renderPlan.FinalSinkPlans.StreamOutput,
                useQueryRunContext: true,
                out var tableShapeStreamingRowsAdapterMethod,
                out var tableShapeStreamingRowsMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(
                    rowsMethodName,
                    tableShapeStreamingRowsAdapterMethod,
                    tableShapeStreamingRowsMetadata
                )
            );
        }

        if (_context.InstrumentationMode != QueryInstrumentationMode.Disabled)
            return ExecutionQueryRenderOutcome.Unsupported(
                "Profiled TableViaRows output requires final shape-row streaming."
            );

        _context.AddClassMember(executionRenderer.RenderMethod(plan, tableMethodName, queryIdentifier));
        return ExecutionQueryRenderOutcome.Rendered(
            new QueryMethodRenderResult(
                rowsMethodName,
                CreateRowsFromTableMethod(rowsMethodName, tableMethodName, resultInfo.RowTypeName, true),
                tableDirectRowsMetadata
            )
        );
    }

    private static bool TryGetTableViaRowsRenderPlan(ExecutionPlan plan, out TableViaRowsRenderPlan renderPlan)
    {
        return TableViaRowsResultInfoResolver.TryResolveRenderPlan(plan, out renderPlan);
    }

    private void AddExecutionClassMembers(
        ExecutionCSharpRenderer executionRenderer,
        ExecutionPlan plan,
        TableViaRowsResultInfo? finalShapeResultInfo,
        bool omitFinalShapeClass
    )
    {
        var target =
            _context.ResultMode == QueryResultMode.TypedEnumerable
                ? FinalProjectionSinkTarget.TypedRows
                : FinalProjectionSinkTarget.TableRows;
        if (_context.InstrumentationMode == QueryInstrumentationMode.Disabled)
        {
            foreach (
                var classMember in executionRenderer.RenderFinalOutputClassMembers(
                    plan,
                    finalShapeResultInfo?.TableName,
                    finalShapeResultInfo?.ShapeTypeName,
                    finalShapeResultInfo?.ShapeFields,
                    omitFinalShapeClass,
                    target
                )
            )
            {
                if (
                    classMember is ClassDeclarationSyntax classDeclaration
                    && ContainsClassMember(classDeclaration.Identifier.ValueText)
                )
                {
                    continue;
                }

                _context.AddClassMember(classMember);
            }

            return;
        }

        foreach (
            var classMember in executionRenderer.RenderFinalOutputClassMembers(
                plan,
                finalShapeResultInfo?.TableName,
                finalShapeResultInfo?.ShapeTypeName,
                finalShapeResultInfo?.ShapeFields,
                omitFinalShapeClass,
                target
            )
        )
        {
            AddCompatibleExecutionMember(classMember);
        }
    }

    private bool ContainsClassMember(string className)
    {
        return _context
            .ClassMembers.OfType<ClassDeclarationSyntax>()
            .Any(member => member.Identifier.ValueText == className);
    }

    private static string CreateClassMemberIdentity(MemberDeclarationSyntax member)
    {
        return member switch
        {
            BaseTypeDeclarationSyntax typeDeclaration =>
                $"{member.RawKind}:type:{typeDeclaration.Identifier.ValueText}",
            DelegateDeclarationSyntax delegateDeclaration =>
                $"{member.RawKind}:delegate:{delegateDeclaration.Identifier.ValueText}",
            FieldDeclarationSyntax fieldDeclaration =>
                $"{member.RawKind}:field:{string.Join(",", fieldDeclaration.Declaration.Variables.Select(variable => variable.Identifier.ValueText))}",
            EventFieldDeclarationSyntax eventFieldDeclaration =>
                $"{member.RawKind}:event-field:{string.Join(",", eventFieldDeclaration.Declaration.Variables.Select(variable => variable.Identifier.ValueText))}",
            MethodDeclarationSyntax methodDeclaration =>
                $"{member.RawKind}:method:{methodDeclaration.Identifier.ValueText}:{methodDeclaration.TypeParameterList?.Parameters.Count ?? 0}:{CreateParameterIdentity(methodDeclaration.ParameterList)}",
            ConstructorDeclarationSyntax constructorDeclaration =>
                $"{member.RawKind}:constructor:{constructorDeclaration.Identifier.ValueText}:{CreateParameterIdentity(constructorDeclaration.ParameterList)}",
            PropertyDeclarationSyntax propertyDeclaration =>
                $"{member.RawKind}:property:{propertyDeclaration.Identifier.ValueText}",
            EventDeclarationSyntax eventDeclaration =>
                $"{member.RawKind}:event:{eventDeclaration.Identifier.ValueText}",
            IndexerDeclarationSyntax indexerDeclaration =>
                $"{member.RawKind}:indexer:{CreateParameterIdentity(indexerDeclaration.ParameterList)}",
            OperatorDeclarationSyntax operatorDeclaration =>
                $"{member.RawKind}:operator:{operatorDeclaration.OperatorToken.ValueText}:{CreateParameterIdentity(operatorDeclaration.ParameterList)}",
            ConversionOperatorDeclarationSyntax conversionDeclaration =>
                $"{member.RawKind}:conversion:{conversionDeclaration.ImplicitOrExplicitKeyword.ValueText}:{CreateParameterIdentity(conversionDeclaration.ParameterList)}",
            _ => $"{member.RawKind}:syntax:{member.WithoutTrivia()}",
        };
    }

    private static string CreateParameterIdentity(BaseParameterListSyntax parameterList)
    {
        return string.Join(
            ",",
            parameterList.Parameters.Select(parameter => $"{parameter.Modifiers}:{parameter.Type?.WithoutTrivia()}")
        );
    }

    private static MethodDeclarationSyntax CreateRowsFromTableMethod(
        string rowsMethodName,
        string tableMethodName,
        string rowTypeName,
        bool useQueryRunContext
    )
    {
        var tableCall = useQueryRunContext
            ? $"{tableMethodName}(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext.CancellationToken)"
            : $"{tableMethodName}(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token)";
        var body = SyntaxFactory.Block(
            SyntaxFactory.ReturnStatement(SyntaxFactory.ParseExpression($"{tableCall}.Cast<{rowTypeName}>()"))
        );

        return SyntaxFactory
            .MethodDeclaration(
                SyntaxFactory.ParseTypeName($"IEnumerable<{rowTypeName}>"),
                SyntaxFactory.Identifier(rowsMethodName)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)))
            .WithParameterList(
                useQueryRunContext
                    ? MethodDeclarationHelper.CreateTypedRunContextParameterList()
                    : MethodDeclarationHelper.CreateStandardParameterList()
            )
            .WithBody(body);
    }

    private ExecutionQueryRenderOutcome RenderTypedEnumerableExecutionQueryMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        string queryIdentifier
    )
    {
        if (_context.InstrumentationMode != QueryInstrumentationMode.Disabled)
            return ExecutionQueryRenderOutcome.Unsupported(
                "Typed enumerable result mode does not support profiling instrumentation yet."
            );

        var outputType = _context.OutputType;
        if (outputType == null)
            return ExecutionQueryRenderOutcome.Unsupported("Typed enumerable result mode requires an output type.");

        if (!TryGetTableViaRowsRenderPlan(plan, out var renderPlan))
            return ExecutionQueryRenderOutcome.Unsupported(
                "Typed enumerable result mode requires final select-shape result metadata."
            );

        var resultInfo = renderPlan.ResultInfo;
        TypedOutputBinding.ValidateGeneratedResultType(outputType);
        var binding = TypedOutputBinding.Create(outputType, resultInfo.Columns);
        AddTypedColumns(resultInfo);
        AddAsyncProjection(
            plan,
            executionRenderer,
            queryIdentifier,
            renderPlan.FinalSinkPlans.TypedDirectProjection,
            binding
        );
        var rowsMethodName = QueryMethodNameResolver.ResolveRows(_context, queryIdentifier);
        var shapeRowsMethodName = QueryMethodNameResolver.ResolveShapeRows(_context, queryIdentifier);

        if (
            TryCreateTypedDirectProjectionMethod(
                plan,
                executionRenderer,
                rowsMethodName,
                binding,
                renderPlan.FinalSinkPlans.TypedDirectProjection,
                useQueryRunContext: true,
                out var typedDirectMethod,
                out var typedDirectMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(rowsMethodName, typedDirectMethod, typedDirectMetadata)
            );
        }

        if (
            TryCreateTypedPostOperationRowsMethod(
                plan,
                executionRenderer,
                rowsMethodName,
                binding,
                resultInfo,
                renderPlan.FinalSinkPlans.TypedPostOperations,
                useQueryRunContext: true,
                out var typedPostOperationMethod,
                out var typedPostOperationMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(rowsMethodName, typedPostOperationMethod, typedPostOperationMetadata)
            );
        }

        if (
            TryCreateTypedShapeStreamingMethod(
                plan,
                executionRenderer,
                queryIdentifier,
                shapeRowsMethodName,
                rowsMethodName,
                binding,
                resultInfo,
                out var typedShapeStreamingRowsMethod,
                out var typedShapeStreamingAdapterMethod,
                out var typedShapeStreamingMetadata
            )
        )
        {
            _context.AddClassMember(typedShapeStreamingRowsMethod);
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(
                    rowsMethodName,
                    typedShapeStreamingAdapterMethod,
                    typedShapeStreamingMetadata
                )
            );
        }

        var rejectionReason =
            typedPostOperationMetadata.FinalSinkRejectionReason
            ?? typedDirectMetadata.FinalSinkRejectionReason
            ?? "the final query shape is not supported by the direct typed output renderer.";
        return ExecutionQueryRenderOutcome.Unsupported(
            $"Typed enumerable result mode requires direct typed output: {rejectionReason}"
        );
    }
}
