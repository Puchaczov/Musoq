using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Planning.OptimizationDiagnostics;
using Musoq.Evaluator.IR.SourcePlanning;
using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes.From;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Diagnostics;
using Musoq.Schema.Exceptions;

namespace Musoq.Evaluator.IR.Planning.SourcePlanning;

internal static partial class SourcePlanningPlanner
{
    private static (
        SourcePlanResult Result,
        SourceDescriptor Descriptor,
        SourcePlanRequest Request,
        SourceComputedProjectionAnalysis Computed
    ) PlanSource(
        PlanningContext context,
        SchemaScanNode scan,
        SchemaFromNode? sourceNode,
        SourcePlanRequest request,
        IReadOnlyList<RequiredColumnUsage> usages
    )
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        request = request with { CancellationToken = context.CancellationToken };
        ISchema schema;
        try
        {
            schema = SchemaProviderBoundary.Invoke(() => context.SchemaProvider.GetSchema(scan.SchemaName));
        }
        catch (SchemaProviderFailureException exception)
        {
            throw DataSourceLifecycleException.ForProviderOperation(
                scan.SchemaName,
                scan.MethodName,
                scan.Alias,
                request.Identity.SourceContextId,
                "construct",
                exception.InnerException ?? exception
            );
        }
        context.CancellationToken.ThrowIfCancellationRequested();
        var semanticSource = sourceNode as Musoq.Evaluator.Parser.SchemaFromNode;
        var parameters =
            semanticSource?.BoundInvocation?.Signature.SourceConstructionType != null ? []
            : semanticSource is { StaticMetadataArguments.Length: > 0 } or { HasRequiredRuntimeArguments: true }
                ? semanticSource.StaticMetadataArguments
            : semanticSource != null
                ? SchemaArgumentBinder.BindStaticArguments(
                    semanticSource.Parameters,
                    invocation: semanticSource.BoundInvocation
                )
            : sourceNode != null ? SchemaArgumentBinder.BindStaticArguments(sourceNode.Parameters)
            : [];
        var metadataContext = new SourceMetadataContext(
            request.Identity.SourceContextId,
            context.CancellationToken,
            SourceScanMetadata.ResolveColumns(context, scan),
            request.SourceRuntimeSettings,
            NullLogger.Instance
        );

        SourceDescriptor descriptor;
        try
        {
            descriptor = SchemaProviderBoundary.Invoke(() =>
                schema.DescribeSource(
                    scan.MethodName,
                    new SourceDescribeContext(request.Identity, metadataContext),
                    parameters
                )
            );
            context.CancellationToken.ThrowIfCancellationRequested();
            var reportedError = descriptor.ReportedDiagnostics.FirstOrDefault(report =>
                report.Severity == DataSourceDiagnosticSeverity.Error
            );
            if (reportedError is not null)
                throw DataSourceLifecycleException.ForProviderOperation(
                    scan.SchemaName,
                    scan.MethodName,
                    request.Identity.Alias,
                    request.Identity.SourceContextId,
                    "describe",
                    new DataSourceException(reportedError)
                );
            EnumSourceDescriptorContractValidator.Validate(
                metadataContext.AllColumns,
                descriptor,
                columnName => ResolveColumnSpan(context, sourceNode, columnName)
            );
            descriptor = ValidateQueryScopedRowsCapability(schema, descriptor);
        }
        catch (SchemaProviderFailureException exception) when (semanticSource?.HasRequiredRuntimeArguments == true)
        {
            throw CreateMetadataDefaultException(scan, semanticSource, exception);
        }
        catch (SchemaProviderFailureException exception)
        {
            throw DataSourceLifecycleException.ForProviderOperation(
                scan.SchemaName,
                scan.MethodName,
                request.Identity.Alias,
                request.Identity.SourceContextId,
                "describe",
                exception.InnerException ?? exception
            );
        }
        catch (SchemaArgumentException exception)
            when (semanticSource?.HasRequiredRuntimeArguments == true
                && !string.Equals(exception.ParamName, "methodName", StringComparison.Ordinal)
            )
        {
            throw CreateMetadataDefaultException(scan, semanticSource, exception);
        }

        var computed = SourceComputedProjectionPlanner.Analyze(
            context,
            request.Identity.SourceContextId,
            descriptor,
            usages
        );
        if (computed.Offers.Count > 0)
        {
            request = request with
            {
                RequestedComputedProjections = computed.Offers.Select(static item => item.Projection).ToArray(),
            };
        }
        var sourceSpan = ResolveSourceSpan(sourceNode);
        SourcePredicatePlanContractValidator.ValidateCapabilities(descriptor.PredicateCapabilities, sourceSpan);
        var predicateNegotiation = SourcePredicateCapabilityNegotiator.Negotiate(
            request,
            descriptor.PredicateCapabilities
        );

        SourcePlanResult result;
        try
        {
            result =
                SchemaProviderBoundary.Invoke(() =>
                    schema.TryPlanSource(scan.MethodName, predicateNegotiation.ProviderRequest, parameters)
                ) ?? SourcePlanResult.RejectAll(predicateNegotiation.ProviderRequest);
            context.CancellationToken.ThrowIfCancellationRequested();
            SourcePredicatePlanContractValidator.Validate(
                predicateNegotiation.ProviderRequest,
                result,
                descriptor.PredicateCapabilities,
                sourceSpan
            );
            result = SourcePredicateCapabilityNegotiator.RestoreDeferredPredicates(result, predicateNegotiation);
            if (predicateNegotiation.HasUnknownContractVersion)
            {
                result = result with
                {
                    Diagnostics =
                    [
                        .. result.Diagnostics,
                        OptimizationDiagnostic.Warning(
                            $"Source predicate capability contract version {descriptor.PredicateCapabilities.ContractVersion} is not understood; typed pattern predicates remain residual."
                        ) with
                        {
                            Origin = "SourcePredicateCapabilityNegotiation",
                        },
                    ],
                };
            }

            SourcePredicatePlanContractValidator.Validate(
                request,
                result,
                descriptor.PredicateCapabilities,
                sourceSpan
            );
        }
        catch (SchemaProviderFailureException exception) when (semanticSource?.HasRequiredRuntimeArguments == true)
        {
            throw CreateMetadataDefaultException(scan, semanticSource, exception);
        }
        catch (SchemaProviderFailureException exception)
        {
            throw DataSourceLifecycleException.ForProviderOperation(
                scan.SchemaName,
                scan.MethodName,
                request.Identity.Alias,
                request.Identity.SourceContextId,
                "plan",
                exception.InnerException ?? exception
            );
        }
        catch (SchemaArgumentException exception)
            when (semanticSource?.HasRequiredRuntimeArguments == true
                && !string.Equals(exception.ParamName, "methodName", StringComparison.Ordinal)
            )
        {
            throw CreateMetadataDefaultException(scan, semanticSource, exception);
        }

        SourceComputedProjectionPlanValidator.Validate(request, result, descriptor);
        result = OptimizationDiagnosticOriginMarker.Mark(result, "TryPlanSource");
        result = SourceContractDiagnosticOriginMarker.Mark(result, "TryPlanSource");
        result = OptimizationDiagnosticOriginMarker.Prepend(result, descriptor.Diagnostics, "DescribeSource");
        result = SourceContractDiagnosticOriginMarker.Prepend(result, descriptor.ContractDiagnostics, "DescribeSource");
        return (result, descriptor, request, computed);
    }

    private static SourceDescriptor ValidateQueryScopedRowsCapability(ISchema schema, SourceDescriptor descriptor)
    {
        if (
            !descriptor.TransferCapabilities.HasFlag(SourceTransferCapabilities.QueryScopedRows)
            && descriptor.RowType is not null
            && DynamicEntityBoundary.IsNameIndexedSource(descriptor.RowType)
        )
            return descriptor with
            {
                ContractDiagnostics =
                [
                    .. descriptor.ContractDiagnostics,
                    SourceContractDiagnostic.Error(
                        "Erased dynamic rows require native QueryScopedRows transfer with authoritative concrete columns.",
                        "ErasedDynamicTransferRemoved"
                    ),
                ],
            };

        if (
            descriptor.RowType == typeof(QueryScopedRowContract)
            && !descriptor.TransferCapabilities.HasFlag(SourceTransferCapabilities.QueryScopedRows)
        )
            return descriptor with
            {
                ContractDiagnostics =
                [
                    .. descriptor.ContractDiagnostics,
                    SourceContractDiagnostic.Error(
                        "Authoritative query-scoped columns require native QueryScopedRows transfer.",
                        "QueryScopedContractMissingTransfer"
                    ),
                ],
            };

        if (
            !descriptor.TransferCapabilities.HasFlag(SourceTransferCapabilities.QueryScopedRows)
            || schema is IQueryScopedRowSourceSchema
        )
        {
            return descriptor;
        }

        var runtimeSchemaTypeName = schema.GetType().FullName ?? schema.GetType().Name;
        var diagnostic = SourceContractDiagnostic.Error(
            $"Schema '{schema.Name}' advertises '{nameof(SourceTransferCapabilities.QueryScopedRows)}', "
                + $"but runtime schema type '{runtimeSchemaTypeName}' does not implement "
                + $"'{nameof(IQueryScopedRowSourceSchema)}'.",
            "QueryScopedRowsMissingRuntimeImplementation"
        );

        return descriptor with
        {
            ContractDiagnostics = [.. descriptor.ContractDiagnostics, diagnostic],
        };
    }
}
