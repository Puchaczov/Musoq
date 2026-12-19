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
        plan = StreamResultInfoResolver.BindReturnedRows(plan);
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

        var hasStreamRenderPlan = TryGetStreamRenderPlan(plan, out var precomputedRenderPlan);
        var dynamicDirectSink = hasStreamRenderPlan
            ? precomputedRenderPlan.FinalSinkPlans.DynamicDirectProjection
            : null;
        var omitFinalShapeClass =
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled
            && dynamicDirectSink?.IsAccepted == true
            && _context.ResultMode == QueryResultMode.Rows
            && dynamicDirectSink.ProjectionLoop?.CanUseParallel == false
            && dynamicDirectSink.ProjectionLoop?.OptionalProjectionBody != null;
        AddExecutionClassMembers(
            unprofiledExecutionRenderer,
            plan,
            hasStreamRenderPlan ? precomputedRenderPlan.ResultInfo : null,
            omitFinalShapeClass
        );
        if (_context.InstrumentationMode != QueryInstrumentationMode.Disabled)
        {
            AddExecutionClassMembers(
                executionRenderer,
                plan,
                hasStreamRenderPlan ? precomputedRenderPlan.ResultInfo : null,
                omitFinalShapeClass
            );
        }
        if (
            hasStreamRenderPlan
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
            && hasStreamRenderPlan
            && _context.InstrumentationMode == QueryInstrumentationMode.Disabled
        )
        {
            var sink = precomputedRenderPlan.FinalSinkPlans.DynamicDirectProjection;
            AddAsyncProjection(plan, executionRenderer, queryIdentifier, sink, null);
            if (_context.EmitValueConsumer && sink.CanConsumeValues)
                AddValueProjection(plan, executionRenderer, queryIdentifier, sink);
        }
        if (_context.ResultMode == QueryResultMode.Rows && !_context.IsDescription)
            return RenderStreamExecutionQueryMethod(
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
                    CreateDescriptionMetadata()
                )
            );
        }

        return ExecutionQueryRenderOutcome.Rendered(
            new QueryMethodRenderResult(
                methodName,
                executionRenderer.RenderMethod(plan, methodName, queryIdentifier),
                CreateDescriptionMetadata()
            )
        );
    }

    private ExecutionQueryRenderOutcome RenderStreamExecutionQueryMethod(
        ExecutionPlan plan,
        ExecutionCSharpRenderer executionRenderer,
        ExecutionCSharpRenderer unprofiledExecutionRenderer,
        string queryIdentifier,
        StreamRenderPlan renderPlan
    )
    {
        if (renderPlan == null)
            return ExecutionQueryRenderOutcome.Unsupported(
                "Stream result mode requires final select-shape result metadata."
            );

        var rowsMethodName = QueryMethodNameResolver.ResolveRows(_context, queryIdentifier);
        var shapeRowsMethodName = QueryMethodNameResolver.ResolveShapeRows(_context, queryIdentifier);
        var resultInfo = renderPlan.ResultInfo;
        _context.SetStreamResult(resultInfo);

        if (
            _context.InstrumentationMode == QueryInstrumentationMode.Disabled
            && TryCreateDynamicDirectProjectionMethod(
                plan,
                executionRenderer,
                queryIdentifier,
                rowsMethodName,
                resultInfo,
                renderPlan.FinalSinkPlans.DynamicDirectProjection,
                useQueryRunContext: true,
                out var dynamicDirectRowsMethod,
                out var dynamicDirectRowsMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(rowsMethodName, dynamicDirectRowsMethod, dynamicDirectRowsMetadata)
            );
        }

        if (
            TryCreateShapeStreamingMethods(
                plan,
                executionRenderer,
                unprofiledExecutionRenderer,
                queryIdentifier,
                shapeRowsMethodName,
                rowsMethodName,
                renderPlan.FinalSinkPlans.StreamOutput,
                useQueryRunContext: true,
                out var streamingRowsAdapterMethod,
                out var streamingRowsMetadata
            )
        )
        {
            return ExecutionQueryRenderOutcome.Rendered(
                new QueryMethodRenderResult(rowsMethodName, streamingRowsAdapterMethod, streamingRowsMetadata)
            );
        }

        return ExecutionQueryRenderOutcome.Unsupported(
            "Execution requires a terminal row stream. The plan did not supply a supported output binding."
        );
    }

    private static bool TryGetStreamRenderPlan(ExecutionPlan plan, out StreamRenderPlan renderPlan)
    {
        return StreamResultInfoResolver.TryResolveRenderPlan(plan, out renderPlan);
    }

    private void AddExecutionClassMembers(
        ExecutionCSharpRenderer executionRenderer,
        ExecutionPlan plan,
        StreamResultInfo? finalShapeResultInfo,
        bool omitFinalShapeClass
    )
    {
        var target =
            _context.ResultMode == QueryResultMode.TypedEnumerable
                ? FinalProjectionSinkTarget.TypedRows
                : FinalProjectionSinkTarget.DynamicRows;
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

        if (!TryGetStreamRenderPlan(plan, out var renderPlan))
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
