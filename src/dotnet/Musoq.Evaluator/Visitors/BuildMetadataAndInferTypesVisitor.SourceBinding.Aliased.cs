using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.Resources;
using Musoq.Evaluator.TemporarySchemas;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Runtime.Tables;
using Musoq.Schema.Exceptions;
using Musoq.Schema.Reflection;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;
using AliasedFromNode = Musoq.Parser.Nodes.From.AliasedFromNode;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    public override void Visit(AliasedFromNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ThrowIfCancellationRequested();
        if (IsInterpretFunction(node.Identifier) && node.TypeParameter != null)
        {
            _sourceBinding.QueryAlias = AliasGenerator.CreateAliasIfEmpty(
                node.Alias,
                _resultShape.GeneratedAliases,
                _sourceBinding.SchemaFromKey.ToString(System.Globalization.CultureInfo.InvariantCulture)
            );
            _resultShape.GeneratedAliases.Add(_sourceBinding.QueryAlias);

            LogInterpretFunctionProcessing(_logger, node, _sourceBinding.QueryAlias);

            var args = (ArgsListNode)PopSemanticNode();

            if (args.HasNamedArguments)
                throw new CannotResolveMethodException(
                    "Named arguments are not supported for Interpret or Parse sources.",
                    Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ2034_InvalidNamedSourceArgument,
                    args.Span
                );

            if (node.TypeParameter is not { } schemaName)
                throw new InvalidOperationException(
                    "Interpret function source must provide a type parameter in this branch."
                );

            var schemaSpan = node.TypeParameterSpan ?? node.MethodSpan ?? node.SpanOrEmpty();
            var schemaRegistration =
                SchemaRegistry?.TryGetSchema(schemaName, out var registeredSchema) == true ? registeredSchema : null;
            if (schemaRegistration == null)
                throw new UnknownInterpretationSchemaException(
                    schemaName,
                    $"Interpretation schema '{schemaName}' is not defined.",
                    schemaSpan
                );

            var isTextSchema =
                schemaRegistration.Node is global::Musoq.Parser.Nodes.InterpretationSchema.TextSchemaNode;
            var isParse =
                node.Identifier.Equals("Parse", StringComparison.OrdinalIgnoreCase)
                || node.Identifier.Equals("TryParse", StringComparison.OrdinalIgnoreCase)
                || node.Identifier.Equals("PartialParse", StringComparison.OrdinalIgnoreCase);
            if (isParse != isTextSchema)
            {
                var requiredKind = isParse ? "text" : "binary";
                var actualKind = isTextSchema ? "text" : "binary";
                throw new QuerySyntaxException(
                    $"{node.Identifier} requires a {requiredKind} interpretation schema, but '{schemaName}' is {actualKind}.",
                    schemaSpan,
                    DiagnosticCode.MQ3005_TypeMismatch
                );
            }

            var expectedArgumentCount = node.Identifier.Equals("InterpretAt", StringComparison.OrdinalIgnoreCase)
                ? 2
                : 1;
            if (args.Args.Length != expectedArgumentCount)
                throw new QuerySyntaxException(
                    $"{node.Identifier}<{schemaName}> expects {expectedArgumentCount} argument{(expectedArgumentCount == 1 ? string.Empty : "s")}, but received {args.Args.Length}.",
                    args.Span,
                    DiagnosticCode.MQ3087_InvalidCallableArity
                );

            var dataType = args.Args[0].ReturnType;
            if (expectedArgumentCount == 2)
                InterpretationOffsetBinding.RequireInt(args.Args[1]);
            var requiredType = isTextSchema ? typeof(string) : typeof(byte[]);
            if (dataType != null && dataType != typeof(object) && dataType != requiredType)
            {
                var actualType =
                    dataType is SqlNullType ? "null" : Musoq.Runtime.RuntimeTypeNames.GetCastableType(dataType);
                throw new QuerySyntaxException(
                    $"{node.Identifier}<{schemaName}> requires {Musoq.Runtime.RuntimeTypeNames.GetCastableType(requiredType)} input, but received {actualType}.",
                    args.Args[0].SpanOrEmpty(),
                    DiagnosticCode.MQ3005_TypeMismatch
                );
            }
            _interpretationSchemasByAlias[_sourceBinding.QueryAlias] = schemaName;
            var isPartialInterpret = IsPartialResultInterpretFunction(node.Identifier);
            var interpretTable = isPartialInterpret
                ? CreatePartialInterpretTable(schemaName)
                : CreateInterpretTable(schemaRegistration, schemaSpan);
            var returnType = schemaRegistration.GeneratedType;
            if (returnType != null && isPartialInterpret)
                returnType = typeof(Schema.Interpreters.PartialInterpretResult<>).MakeGenericType(returnType);

            var interpretTableSymbol = new TableSymbol(
                _sourceBinding.QueryAlias,
                new TransitionSchema(_sourceBinding.QueryAlias, interpretTable),
                interpretTable,
                !string.IsNullOrEmpty(node.Alias)
            );

            _sourceBinding.CurrentScope.ScopeSymbolTable.AddSymbol(_sourceBinding.QueryAlias, interpretTableSymbol);
            _sourceBinding
                .CurrentScope.ScopeSymbolTable.AddOrGetSymbol<AliasesSymbol>(MetaAttributes.Aliases)
                .AddAlias(_sourceBinding.QueryAlias);
            _sourceBinding.CurrentScope[node.Id] = _sourceBinding.QueryAlias;
            _sourceBinding.AliasMapToInMemoryTableMap.Add(_sourceBinding.QueryAlias, _sourceBinding.QueryAlias);

            var interpretSchemaFromNode = new Parser.SchemaFromNode(
                schemaName ?? throw new InvalidOperationException("Interpret schema name cannot be null."),
                node.Identifier,
                args,
                _sourceBinding.QueryAlias,
                node.InSourcePosition,
                true
            );

            if (!_sourceBinding.InferredColumns.ContainsKey(interpretSchemaFromNode))
                _sourceBinding.InferredColumns.Add(interpretSchemaFromNode, interpretTable.Columns.ToArray());

            LogInterpretTableRegistration(
                _logger,
                _sourceBinding.QueryAlias,
                interpretTable,
                _sourceBinding.CurrentScope.Name
            );

            var semanticNode = new AliasedFromNode(
                node.Identifier,
                args,
                _sourceBinding.QueryAlias,
                returnType ?? node.ReturnType ?? typeof(object),
                node.InSourcePosition,
                node.TypeParameter
            ).CopySpansFrom(node);
            if (node.MethodSpan is { } methodSpan)
                semanticNode.WithMethodSpan(methodSpan);
            PushSemanticNode(semanticNode);
            return;
        }

        if (IsInterpretFunction(node.Identifier) && node.TypeParameter == null)
            throw MissingInterpretationSchemaParameter(node.Identifier, node.Args, node.MethodSpan);

        // A function-shaped FROM item is not necessarily a datasource.  Reject
        // named arguments before standalone function resolution so an unknown
        // scalar/aggregate call cannot fall through to the coupled-source map
        // and produce a misleading lookup failure.
        if (!_sourceBinding.ExplicitlyCoupledSources.ContainsKey(node.Identifier) && node.Args.HasNamedArguments)
        {
            throw new CannotResolveMethodException(
                "Named arguments are supported only for datasource source calls and explicitly coupled sources.",
                Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ2034_InvalidNamedSourceArgument,
                node.Args.Span
            );
        }

        if (
            !_sourceBinding.ExplicitlyCoupledSources.ContainsKey(node.Identifier)
            && TryResolveAsStandaloneFunction(node)
        )
            return;

        if (!_sourceBinding.ExplicitlyCoupledSources.TryGetValue(node.Identifier, out var definition))
        {
            if (IsInterpretFunction(node.Identifier))
                throw new MethodResolutionException(
                    $"The source-shaped callable '{node.Identifier}' could not be resolved. "
                        + "Declare it with COUPLE or use a supported standalone function."
                );

            throw new TableIsNotDefinedException(node.Identifier, node.SpanOrEmpty());
        }

        var schemaInfo = definition.SchemaMethodNode;
        var sourceSpan = node.Args.SpanOrEmpty().Through(node.SpanOrEmpty());
        var isArgumentInventory = IsDescribingArguments && node.Args.Args.Length == 0;
        var isSettingsInventory =
            IsDescribingSourceRuntimeSettings && node.Args.Args.Length == 0 && node.Args.Span.IsEmpty;
        var table =
            definition.TableName != null
                ? _sourceBinding.ExplicitlyDefinedTables.TryGetValue(definition.TableName, out var definedTable)
                    ? definedTable
                    : throw new TableIsNotDefinedException(definition.TableName, node.SpanOrEmpty())
                : null;
        var hasExternallyProvidedTypes = table != null;
        var schema = SchemaProviderBoundary.Invoke(() => _provider.GetSchema(schemaInfo.Schema));
        ThrowIfCancellationRequested();
        AddAssembly(schema.GetType().Assembly);

        _sourceBinding.QueryAlias = AliasGenerator.CreateAliasIfEmpty(
            node.Alias,
            _resultShape.GeneratedAliases,
            _sourceBinding.SchemaFromKey.ToString(System.Globalization.CultureInfo.InvariantCulture)
        );
        _resultShape.GeneratedAliases.Add(_sourceBinding.QueryAlias);

        var aliasedSchemaFromNode = new Parser.SchemaFromNode(
            schemaInfo.Schema,
            schemaInfo.Method,
            (ArgsListNode)PopSemanticNode(),
            _sourceBinding.QueryAlias,
            node.InSourcePosition,
            hasExternallyProvidedTypes
        );
        if (node.MethodSpan is { } sourceNameSpan)
            aliasedSchemaFromNode.WithMethodSpan(sourceNameSpan);
        if (!sourceSpan.IsEmpty)
            aliasedSchemaFromNode.WithSpan(sourceSpan);
        var queryId = node.InSourcePosition.ToString(System.Globalization.CultureInfo.InvariantCulture);
        SchemaMethodInfo[] sourceMethods;
        try
        {
            ThrowIfCancellationRequested();
            sourceMethods = SchemaProviderBoundary.Invoke(() =>
                schema.GetRawConstructors(
                    schemaInfo.Method,
                    new SourceMetadataContext(
                        queryId,
                        CancellationToken,
                        GetColumnsForAlias(_sourceBinding.QueryAlias, _sourceBinding.SchemaFromKey),
                        new Dictionary<string, string>(),
                        _logger
                    )
                )
            );
            ThrowIfCancellationRequested();
        }
        catch (SchemaProviderFailureException exception) when (exception.InnerException is NotSupportedException)
        {
            if (DiagnosticContext == null)
                throw;

            throw new UnknownSourceException(
                schemaInfo.Schema,
                schemaInfo.Method,
                sourceSpan,
                exception.InnerException
            );
        }

        sourceMethods = TypedSourceBindingMetadata.PreferTypedSource(schema, schemaInfo.Method, sourceMethods);
        BoundSchemaInvocation? boundInvocation = null;
        if (!isArgumentInventory && !isSettingsInventory)
        {
            var bindingResult = SchemaSourceArgumentBinder.Bind(
                aliasedSchemaFromNode.Parameters,
                sourceMethods,
                ResolveStructuralArgumentType,
                ResolveCteRelation
            );
            if (bindingResult.Failure is { } bindingFailure)
                throw new CannotResolveMethodException(
                    bindingFailure.Message,
                    bindingFailure.Code,
                    bindingFailure.Span,
                    bindingFailure.Arguments,
                    bindingFailure.SuggestedFixes
                );

            boundInvocation = bindingResult.Invocation;
            if (boundInvocation != null)
                aliasedSchemaFromNode.SetBoundInvocation(boundInvocation);
        }
        var staticSchemaArguments = SchemaArgumentBinder.BindStaticArguments(
            aliasedSchemaFromNode.Parameters,
            _scriptParameters.DefinitionsByName,
            _scriptVariables.DefinitionsByName,
            boundInvocation,
            _compilationOptions.UseConstantFolding
        );
        var hasUnavailableMetadataArguments =
            staticSchemaArguments.Length
            < (boundInvocation?.Arguments.Length ?? aliasedSchemaFromNode.Parameters.Args.Length);
        if (boundInvocation?.Signature.SourceConstructionType != null)
            staticSchemaArguments = [];
        aliasedSchemaFromNode.SetStaticMetadataArguments(staticSchemaArguments, hasUnavailableMetadataArguments);
        var metadataColumns =
            table?.Columns ?? GetColumnsForAlias(_sourceBinding.QueryAlias, _sourceBinding.SchemaFromKey);
        var sourceRuntimeSettings = isArgumentInventory
            ? new Dictionary<string, string>()
            : ResolveSourceRuntimeSettings(
                schema,
                aliasedSchemaFromNode,
                staticSchemaArguments,
                metadataColumns,
                queryId,
                definition.ProfileName,
                GetSourceRuntimeSettingsResolutionMode()
            );

        if (!isArgumentInventory && !isSettingsInventory)
        {
            table = TableSourceContractBinding.Bind(
                GetSchemaSourceTable(
                    schema,
                    schemaInfo.Schema,
                    schemaInfo.Method,
                    aliasedSchemaFromNode.SpanOrEmpty(),
                    queryId,
                    metadataColumns,
                    sourceRuntimeSettings,
                    staticSchemaArguments,
                    aliasedSchemaFromNode.HasRequiredRuntimeArguments
                )
                    ?? table
                    ?? new DynamicTable([]),
                table
            );
        }
        table ??= new DynamicTable([]);
        var tableSymbol = new TableSymbol(_sourceBinding.QueryAlias, schema, table, !string.IsNullOrEmpty(node.Alias));
        _sourceBinding.CurrentScope.ScopeSymbolTable.AddSymbol(_sourceBinding.QueryAlias, tableSymbol);
        _sourceBinding
            .CurrentScope.ScopeSymbolTable.AddOrGetSymbol<AliasesSymbol>(MetaAttributes.Aliases)
            .AddAlias(_sourceBinding.QueryAlias);
        _sourceBinding.CurrentScope[node.Id] = _sourceBinding.QueryAlias;

        CaptureBoundSourceTable(aliasedSchemaFromNode, table);

        if (
            definition.TableName != null
            && _sourceBinding.ExplicitlyDefinedTableDiagnosticLocations.TryGetValue(
                definition.TableName,
                out var diagnosticLocations
            )
        )
        {
            _sourceBinding.SourceContractDiagnosticLocationsPerSchema[aliasedSchemaFromNode] = diagnosticLocations;
        }

        if (!_sourceBinding.UsedColumns.ContainsKey(aliasedSchemaFromNode))
            _sourceBinding.UsedColumns.Add(aliasedSchemaFromNode, []);

        _sourceBinding.UsedWhereNodes.TryAdd(aliasedSchemaFromNode, AllTrueWhereNode);
        _sourceBinding.UsedSchemasQuantity += 1;
        _sourceBinding.SchemaFromInfo.Add(
            _sourceBinding.QueryAlias,
            (_sourceBinding.SchemaFromKey, aliasedSchemaFromNode.Id)
        );
        _sourceBinding.AliasToSchemaFromNodeMap.Add(_sourceBinding.QueryAlias, aliasedSchemaFromNode);
        _sourceBinding.AllUsedSchemaNames.Add(aliasedSchemaFromNode.Schema);

        PushSemanticNode(aliasedSchemaFromNode);
    }
}
