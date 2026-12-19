using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.Extensions.Logging;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Targets.CSharpClr.Rendering.CodeGeneration;

/// <summary>
///     Emitter for generating the final C# class that implements IRowRunnable.
/// </summary>
public static class ClassEmitter
{
    /// <summary>
    ///     Creates the CTE sidecar index results field declaration.
    /// </summary>
    public static FieldDeclarationSyntax CreateCteIndexResultsField(int indexCount)
    {
        ExpressionSyntax initializer;

        if (indexCount == 0)
        {
            initializer = SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.IdentifierName("Array"),
                    SyntaxFactory
                        .GenericName(SyntaxFactory.Identifier("Empty"))
                        .WithTypeArgumentList(
                            SyntaxFactory.TypeArgumentList(
                                SyntaxFactory.SingletonSeparatedList<TypeSyntax>(
                                    SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword))
                                )
                            )
                        )
                )
            );
        }
        else
        {
            initializer = SyntaxFactory.ArrayCreationExpression(
                SyntaxFactory
                    .ArrayType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword)))
                    .WithRankSpecifiers(
                        SyntaxFactory.SingletonList(
                            SyntaxFactory.ArrayRankSpecifier(
                                SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                                    SyntaxFactory.LiteralExpression(
                                        SyntaxKind.NumericLiteralExpression,
                                        SyntaxFactory.Literal(indexCount)
                                    )
                                )
                            )
                        )
                    )
            );
        }

        return SyntaxFactory
            .FieldDeclaration(
                SyntaxFactory
                    .VariableDeclaration(
                        SyntaxFactory
                            .ArrayType(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword)))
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
                    .WithVariables(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory
                                .VariableDeclarator(SyntaxFactory.Identifier("_cteIndexResults"))
                                .WithInitializer(SyntaxFactory.EqualsValueClause(initializer))
                        )
                    )
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword)));
    }

    /// <summary>
    ///     Creates the class declaration with all members and base types.
    ///     Members are reordered by generated-code readability groups.
    /// </summary>
    public static SyntaxNode CreateClassDeclaration(
        SyntaxGenerator generator,
        string className,
        IList<SyntaxNode> members,
        bool implementsProfiledRunnable = false,
        bool isMetadataOnly = false
    )
    {
        ArgumentNullException.ThrowIfNull(generator);
        var orderedMembers = ReorderMembers(members);
        var baseTypes = new List<SyntaxNode>
        {
            SyntaxFactory.IdentifierName(nameof(BaseOperations)),
            SyntaxFactory.IdentifierName(nameof(IRowRunnable)),
            SyntaxFactory.IdentifierName(nameof(IQueryProgressSource)),
            SyntaxFactory.IdentifierName(nameof(IParameterizedRunnable)),
            SyntaxFactory.IdentifierName(nameof(ITypedParameterizedRunnable)),
        };

        if (implementsProfiledRunnable)
            baseTypes.Add(SyntaxFactory.IdentifierName(nameof(IProfiledRunnable)));

        if (isMetadataOnly)
            baseTypes.Add(SyntaxFactory.IdentifierName(nameof(IMetadataOnlyRunnable)));

        return generator.ClassDeclaration(
            className,
            [],
            Accessibility.Public,
            DeclarationModifiers.Sealed,
            null,
            baseTypes,
            orderedMembers
        );
    }

    public static SyntaxNode CreateTypedClassDeclaration(
        SyntaxGenerator generator,
        string className,
        Type outputType,
        IList<SyntaxNode> members,
        bool isMetadataOnly = false
    )
    {
        ArgumentNullException.ThrowIfNull(generator);
        ArgumentNullException.ThrowIfNull(outputType);
        var orderedMembers = ReorderMembers(members);
        var baseTypes = new List<SyntaxNode>
        {
            SyntaxFactory.IdentifierName(nameof(BaseOperations)),
            SyntaxFactory
                .GenericName(nameof(ITypedRunnable<object>))
                .WithTypeArgumentList(
                    SyntaxFactory.TypeArgumentList(
                        SyntaxFactory.SingletonSeparatedList<TypeSyntax>(
                            LegacyCodeGenerationSyntaxFactory.CreateTypeSyntax(outputType)
                        )
                    )
                ),
            SyntaxFactory.IdentifierName(nameof(IQueryProgressSource)),
            SyntaxFactory.IdentifierName(nameof(IParameterizedRunnable)),
            SyntaxFactory.IdentifierName(nameof(ITypedParameterizedRunnable)),
        };

        if (isMetadataOnly)
            baseTypes.Add(SyntaxFactory.IdentifierName(nameof(IMetadataOnlyRunnable)));

        return generator.ClassDeclaration(
            className,
            [],
            Accessibility.Public,
            DeclarationModifiers.Sealed,
            null,
            baseTypes,
            orderedMembers
        );
    }

    private static List<SyntaxNode> ReorderMembers(IList<SyntaxNode> members)
    {
        return members.OrderBy(GetMemberSortOrder).ToList();
    }

    private static int GetMemberSortOrder(SyntaxNode member)
    {
        return member switch
        {
            FieldDeclarationSyntax => 0,
            ConstructorDeclarationSyntax => 1,
            PropertyDeclarationSyntax property when HasModifier(property.Modifiers, SyntaxKind.PublicKeyword) => 2,
            EventFieldDeclarationSyntax eventField when HasModifier(eventField.Modifiers, SyntaxKind.PublicKeyword) =>
                3,
            EventDeclarationSyntax eventDeclaration
                when HasModifier(eventDeclaration.Modifiers, SyntaxKind.PublicKeyword) => 3,
            MethodDeclarationSyntax method => GetMethodSortOrder(method.Modifiers),
            PropertyDeclarationSyntax property => GetNonPublicMemberSortOrder(property.Modifiers),
            EventFieldDeclarationSyntax eventField => GetNonPublicMemberSortOrder(eventField.Modifiers),
            EventDeclarationSyntax eventDeclaration => GetNonPublicMemberSortOrder(eventDeclaration.Modifiers),
            ClassDeclarationSyntax => 8,
            StructDeclarationSyntax => 8,
            RecordDeclarationSyntax => 8,
            _ => 9,
        };
    }

    private static int GetMethodSortOrder(SyntaxTokenList modifiers)
    {
        if (HasModifier(modifiers, SyntaxKind.PublicKeyword))
            return 4;

        if (HasModifier(modifiers, SyntaxKind.ProtectedKeyword))
            return 5;

        if (HasModifier(modifiers, SyntaxKind.StaticKeyword))
            return 7;

        return 6;
    }

    private static int GetNonPublicMemberSortOrder(SyntaxTokenList modifiers)
    {
        if (HasModifier(modifiers, SyntaxKind.ProtectedKeyword))
            return 5;

        if (HasModifier(modifiers, SyntaxKind.StaticKeyword))
            return 7;

        return 6;
    }

    private static bool HasModifier(SyntaxTokenList modifiers, SyntaxKind kind)
    {
        return modifiers.Any(kind);
    }

    /// <summary>
    ///     Creates the namespace declaration containing the class.
    /// </summary>
    public static NamespaceDeclarationSyntax CreateNamespaceDeclaration(
        string namespaceName,
        IEnumerable<string> namespaces,
        ClassDeclarationSyntax classDeclaration
    )
    {
        return SyntaxFactory.NamespaceDeclaration(
            SyntaxFactory.ParseName(namespaceName),
            SyntaxFactory.List<ExternAliasDirectiveSyntax>(),
            SyntaxFactory.List(namespaces.Select(n => SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(n)))),
            SyntaxFactory.List<MemberDeclarationSyntax>([classDeclaration])
        );
    }

    /// <summary>
    ///     Creates the compilation unit containing the namespace.
    /// </summary>
    public static CompilationUnitSyntax CreateCompilationUnit(NamespaceDeclarationSyntax ns)
    {
        return SyntaxFactory.CompilationUnit(
            SyntaxFactory.List<ExternAliasDirectiveSyntax>(),
            SyntaxFactory.List<UsingDirectiveSyntax>(),
            SyntaxFactory.List<AttributeListSyntax>(),
            SyntaxFactory.List<MemberDeclarationSyntax>([ns])
        );
    }

    /// <summary>
    ///     Creates a syntax tree directly from the compilation unit without the expensive Formatter.Format() step.
    ///     Uses NormalizeWhitespace() instead, which is an O(n) pass that adds standard whitespace trivia Ă˘â‚¬â€ť
    ///     much faster than the full Roslyn Formatter which requires a Workspace and formatting options.
    ///     The tree is then re-parsed to ensure proper structure for Roslyn compilation.
    /// </summary>
    public static SyntaxTree CreateSyntaxTreeDirect(CompilationUnitSyntax compilationUnit)
    {
        return CreateSyntaxTreeDirect(compilationUnit, TargetRenderProfile.StableArtifact);
    }

    internal static SyntaxTree CreateSyntaxTreeDirect(
        CompilationUnitSyntax compilationUnit,
        TargetRenderProfile profile,
        string? path = null
    )
    {
        ArgumentNullException.ThrowIfNull(compilationUnit);
        if (profile == TargetRenderProfile.ExecutionFast)
        {
            using (TargetRenderTelemetry.BeginPhase("render.syntax-tree-direct"))
            {
                // The generated tree contains a few contextual syntax nodes
                // (for example `var` and `ref var`) created by SyntaxFactory.
                // Re-parsing normalized text restores the parser's
                // contextual-keyword classification. We deliberately omit
                // the workspace formatter and redundant-parenthesis pass.
                return CSharpSyntaxTree.ParseText(
                    UnreferencedRowDeclarationCleanup
                        .Apply(compilationUnit)
                        .NormalizeWhitespace(indentation: string.Empty, eol: "\n")
                        .ToFullString(),
                    new CSharpParseOptions(LanguageVersion.CSharp13),
                    path ?? string.Empty,
                    Encoding.UTF8
                );
            }
        }

        CompilationUnitSyntax cleaned;
        using (TargetRenderTelemetry.BeginPhase("render.syntax-cleanup"))
            cleaned = (CompilationUnitSyntax)new RedundantParenthesisRewriter().Visit(compilationUnit)!;

        string source;
        using (TargetRenderTelemetry.BeginPhase("render.formatting"))
            source = GeneratedCSharpCodeFormatter.Normalize(cleaned.NormalizeWhitespace().ToFullString());

        using (TargetRenderTelemetry.BeginPhase("render.reparse"))
            return SyntaxFactory.ParseSyntaxTree(
                source,
                new CSharpParseOptions(LanguageVersion.CSharp13),
                path ?? string.Empty,
                Encoding.UTF8
            );
    }

    internal static void AddRowRunnableMembers(
        IList<SyntaxNode> members,
        IReadOnlyList<ScriptParameterDefinition> parameterDefinitions,
        string computeMethodName,
        TableViaRowsResultInfo? result,
        string? profileMethod
    )
    {
        AddRunnableMembersCore(members, [], parameterDefinitions);
        if (result != null)
        {
            AddStreamMembers(members, computeMethodName, result);
            if (profileMethod == null)
                return;
            members.Add(SyntaxFactory.ParseMemberDeclaration("public ResultColumns ProfileColumns => ResultColumns;")!);
            members.Add(
                MethodDeclarationHelper.CreateContextProfiledRunMethodWithBody(
                    SyntaxFactory.Block(
                        SyntaxFactory.ParseStatement("ArgumentNullException.ThrowIfNull(profileRecorder);"),
                        SyntaxFactory.ReturnStatement(
                            CreateRowsCall(profileMethod, SyntaxFactory.IdentifierName("profileRecorder"))
                        )
                    )
                )
            );
            return;
        }
        members.Add(
            SyntaxFactory.ParseMemberDeclaration("public ResultColumns ResultColumns { get; } = new ResultColumns();")!
        );
        members.Add(
            SyntaxFactory.ParseMemberDeclaration(
                $"public IQueryResult<Row> Describe(QueryRunContext queryContext) => {computeMethodName}(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext.CancellationToken);"
            )!
        );
        members.Add(
            SyntaxFactory.ParseMemberDeclaration(
                "public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext) => Describe(queryContext);"
            )!
        );
        if (profileMethod == null)
            return;
        members.Add(SyntaxFactory.ParseMemberDeclaration("public ResultColumns ProfileColumns => ResultColumns;")!);
        members.Add(
            MethodDeclarationHelper.CreateProfiledRunMethod(
                $"{profileMethod}(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext.CancellationToken, profileRecorder)"
            )
        );
    }

    internal static void AddStreamMembers(
        IList<SyntaxNode> members,
        string rowsMethodName,
        TableViaRowsResultInfo result
    )
    {
        var columns = CreateResultColumns(result);
        members.Add(
            SyntaxFactory.ParseMemberDeclaration(
                $"public ResultColumns ResultColumns {{ get; }} = new ResultColumns({columns.NormalizeWhitespace()});"
            )!
        );
        var call = CreateRowsCall(rowsMethodName, null);
        members.Add(
            SyntaxFactory
                .MethodDeclaration(SyntaxFactory.ParseTypeName("IEnumerable<IReadOnlyRow>"), "Stream")
                .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword))
                .AddParameterListParameters(
                    SyntaxFactory
                        .Parameter(SyntaxFactory.Identifier("queryContext"))
                        .WithType(SyntaxFactory.IdentifierName(nameof(QueryRunContext)))
                )
                .WithBody(SyntaxFactory.Block(SyntaxFactory.ReturnStatement(call)))
        );
    }

    internal static ExpressionSyntax CreateResultColumns(TableViaRowsResultInfo resultInfo) =>
        resultInfo.ColumnsFieldName != null
            ? SyntaxFactory.IdentifierName(resultInfo.ColumnsFieldName)
            : LegacyCodeGenerationSyntaxFactory.CreateArrayCreation(
                nameof(Column),
                resultInfo.Columns.Select(LegacyCodeGenerationSyntaxFactory.CreateColumnCreation)
            );

    private static InvocationExpressionSyntax CreateRowsCall(
        string rowsMethodName,
        ExpressionSyntax? profileRecorderArgument
    )
    {
        var rowsArguments = new List<ArgumentSyntax>
        {
            SyntaxFactory.Argument(SyntaxFactory.ParseExpression("queryContext.Provider!")),
            SyntaxFactory.Argument(
                SyntaxFactory.ParseExpression("queryContext.SourceRuntimeSettingsBySourceContextId")
            ),
            SyntaxFactory.Argument(SyntaxFactory.ParseExpression("queryContext.SourceExecutionPlans")),
            SyntaxFactory.Argument(SyntaxFactory.ParseExpression("queryContext.Logger!")),
            SyntaxFactory.Argument(SyntaxFactory.IdentifierName("queryContext")),
        };
        if (profileRecorderArgument != null)
            rowsArguments.Add(SyntaxFactory.Argument(profileRecorderArgument));

        return SyntaxFactory
            .InvocationExpression(SyntaxFactory.IdentifierName(rowsMethodName))
            .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(rowsArguments)));
    }

    public static void AddTypedRunnableMembers(
        IList<SyntaxNode> members,
        string rowsMethodName,
        Type outputType,
        IReadOnlyList<ScriptParameterDefinition>? parameterDefinitions = null
    )
    {
        ArgumentNullException.ThrowIfNull(members);
        ArgumentException.ThrowIfNullOrWhiteSpace(rowsMethodName);
        ArgumentNullException.ThrowIfNull(outputType);

        const string initialContextName = "__musoqInitialRunContext";
        const string enumerationContextName = "__musoqEnumerationRunContext";
        const string localContextName = "queryContext";
        var rowsFactoryBody = SyntaxFactory.Block(
            CreateLocalDeclaration(
                SyntaxFactory.IdentifierName("var"),
                localContextName,
                CreatePerEnumerationRunContext(initialContextName)
            ),
            SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    SyntaxFactory.IdentifierName(enumerationContextName),
                    SyntaxFactory.IdentifierName(localContextName)
                )
            ),
            SyntaxFactory.ReturnStatement(
                SyntaxFactory
                    .InvocationExpression(SyntaxFactory.IdentifierName(rowsMethodName))
                    .WithArgumentList(
                        SyntaxFactory.ArgumentList(
                            SyntaxFactory.SeparatedList([
                                SyntaxFactory.Argument(
                                    SyntaxFactory.MemberAccessExpression(
                                        SyntaxKind.SimpleMemberAccessExpression,
                                        SyntaxFactory.IdentifierName(initialContextName),
                                        SyntaxFactory.IdentifierName(nameof(QueryRunContext.Provider))
                                    )
                                ),
                                SyntaxFactory.Argument(
                                    SyntaxFactory.MemberAccessExpression(
                                        SyntaxKind.SimpleMemberAccessExpression,
                                        SyntaxFactory.IdentifierName(initialContextName),
                                        SyntaxFactory.IdentifierName(
                                            nameof(QueryRunContext.SourceRuntimeSettingsBySourceContextId)
                                        )
                                    )
                                ),
                                SyntaxFactory.Argument(
                                    SyntaxFactory.MemberAccessExpression(
                                        SyntaxKind.SimpleMemberAccessExpression,
                                        SyntaxFactory.IdentifierName(initialContextName),
                                        SyntaxFactory.IdentifierName(nameof(QueryRunContext.SourceExecutionPlans))
                                    )
                                ),
                                SyntaxFactory.Argument(
                                    SyntaxFactory.MemberAccessExpression(
                                        SyntaxKind.SimpleMemberAccessExpression,
                                        SyntaxFactory.IdentifierName(initialContextName),
                                        SyntaxFactory.IdentifierName(nameof(QueryRunContext.Logger))
                                    )
                                ),
                                SyntaxFactory.Argument(SyntaxFactory.IdentifierName(localContextName)),
                            ])
                        )
                    )
            )
        );
        var rowsFactory = SyntaxFactory
            .ParenthesizedLambdaExpression()
            .WithParameterList(
                SyntaxFactory.ParameterList(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Parameter(SyntaxFactory.Identifier("queryToken"))
                    )
                )
            )
            .WithBody(rowsFactoryBody);
        var rowEnumerable = SyntaxFactory
            .ObjectCreationExpression(
                SyntaxFactory
                    .GenericName(nameof(QueryEnumerable<object>))
                    .WithTypeArgumentList(
                        SyntaxFactory.TypeArgumentList(
                            SyntaxFactory.SingletonSeparatedList<TypeSyntax>(
                                LegacyCodeGenerationSyntaxFactory.CreateTypeSyntax(outputType)
                            )
                        )
                    )
            )
            .WithArgumentList(
                SyntaxFactory.ArgumentList(
                    SyntaxFactory.SeparatedList([
                        SyntaxFactory.Argument(rowsFactory),
                        SyntaxFactory.Argument(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName("options"),
                                SyntaxFactory.IdentifierName(nameof(TypedQueryRunOptions.CancellationToken))
                            )
                        ),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.ParseExpression(
                                    $"{initialContextName}.{nameof(QueryRunContext.QueryProgress)} == null ? null : "
                                        + $"(Action)(() => {enumerationContextName}?.{nameof(QueryRunContext.CompleteQueryProgress)}())"
                                )
                            )
                            .WithNameColon(SyntaxFactory.NameColon("onCompleted")),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.ParseExpression(
                                    $"{initialContextName}.{nameof(QueryRunContext.QueryProgress)} == null ? null : "
                                        + $"(Action<Exception>)(_ => {enumerationContextName}?.{nameof(QueryRunContext.CompleteQueryProgress)}())"
                                )
                            )
                            .WithNameColon(SyntaxFactory.NameColon("onException")),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.ParseExpression(
                                    $"{initialContextName}.{nameof(QueryRunContext.QueryProgress)} == null ? null : "
                                        + $"(Action)(() => {enumerationContextName}?.{nameof(QueryRunContext.CompleteQueryProgress)}())"
                                )
                            )
                            .WithNameColon(SyntaxFactory.NameColon("onDisposed")),
                    ])
                )
            );
        var body = SyntaxFactory.Block(
            SyntaxFactory.ParseStatement("ArgumentNullException.ThrowIfNull(options);"),
            CreateLocalDeclaration(
                SyntaxFactory.ParseTypeName("QueryRunContext?"),
                enumerationContextName,
                SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression)
            ),
            CreateLocalDeclaration(
                SyntaxFactory.IdentifierName("var"),
                initialContextName,
                SyntaxFactory
                    .InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(nameof(QueryRunContext)),
                            SyntaxFactory.IdentifierName(nameof(QueryRunContext.Capture))
                        )
                    )
                    .WithArgumentList(
                        SyntaxFactory.ArgumentList(
                            SyntaxFactory.SeparatedList([
                                SyntaxFactory.Argument(SyntaxFactory.IdentifierName("options")),
                                SyntaxFactory.Argument(SyntaxFactory.ThisExpression()),
                            ])
                        )
                    )
            ),
            SyntaxFactory.ReturnStatement(rowEnumerable)
        );
        var runOptionsMethod = MethodDeclarationHelper.CreateTypedRunOptionsMethodWithBody(outputType, body);
        var runTokenMethod = MethodDeclarationHelper.CreateTypedRunTokenShim(outputType);

        AddRunnableMembersCore(members, [runOptionsMethod, runTokenMethod], parameterDefinitions);
    }

    private static void AddRunnableMembersCore(
        IList<SyntaxNode> members,
        IReadOnlyList<MethodDeclarationSyntax> runMethods,
        IReadOnlyList<ScriptParameterDefinition>? parameterDefinitions
    )
    {
        var providerParam = MethodDeclarationHelper.CreatePublicProperty(
            nameof(ISchemaProvider),
            nameof(IQueryRunnable.Provider)
        );
        var sourceRuntimeSettingsParam = MethodDeclarationHelper.CreateSourceRuntimeSettingsBySourceContextIdProperty();
        var sourceRuntimeSettingDescriptionsParam =
            MethodDeclarationHelper.CreateSourceRuntimeSettingDescriptionsBySourceContextIdProperty();
        var sourceExecutionPlansParam = MethodDeclarationHelper.CreateSourceExecutionPlansProperty();
        var loggerParam = MethodDeclarationHelper.CreatePublicProperty(nameof(ILogger), nameof(IQueryRunnable.Logger));
        var parameterDefinitionsParam = CreateParameterDefinitionsProperty(parameterDefinitions);
        var parameterContractsParam = CreateParameterContractsProperty(parameterDefinitions);
        var phaseChangedEvent = MethodDeclarationHelper.CreatePhaseChangedEvent();
        var onPhaseChangedMethod = MethodDeclarationHelper.CreateOnPhaseChangedMethod();
        var dataSourceProgressEvent = MethodDeclarationHelper.CreateDataSourceProgressEvent();
        var onDataSourceProgressMethod = MethodDeclarationHelper.CreateOnDataSourceProgressMethod();
        var queryProgressEvent = MethodDeclarationHelper.CreateQueryProgressEvent();

        foreach (var runMethod in runMethods)
            members.Add(runMethod);
        members.Add(providerParam);
        members.Add(sourceRuntimeSettingsParam);
        members.Add(sourceRuntimeSettingDescriptionsParam);
        members.Add(sourceExecutionPlansParam);
        members.Add(loggerParam);
        members.Add(
            SyntaxFactory.ParseMemberDeclaration(
                "public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;"
            )!
        );
        members.Add(parameterDefinitionsParam);
        members.Add(parameterContractsParam);
        members.Add(phaseChangedEvent);
        members.Add(onPhaseChangedMethod);
        members.Add(dataSourceProgressEvent);
        members.Add(onDataSourceProgressMethod);
        members.Add(queryProgressEvent);
    }

    private static ObjectCreationExpressionSyntax CreatePerEnumerationRunContext(string initialContextName)
    {
        return SyntaxFactory
            .ObjectCreationExpression(SyntaxFactory.IdentifierName(nameof(QueryRunContext)))
            .WithArgumentList(
                SyntaxFactory.ArgumentList(
                    SyntaxFactory.SeparatedList([
                        SyntaxFactory.Argument(SyntaxFactory.IdentifierName("queryToken")),
                        SyntaxFactory.Argument(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName(initialContextName),
                                SyntaxFactory.IdentifierName(nameof(QueryRunContext.TypedParameters))
                            )
                        ),
                        SyntaxFactory.Argument(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName(initialContextName),
                                SyntaxFactory.IdentifierName(nameof(QueryRunContext.PhaseChanged))
                            )
                        ),
                        SyntaxFactory.Argument(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName(initialContextName),
                                SyntaxFactory.IdentifierName(nameof(QueryRunContext.DataSourceProgress))
                            )
                        ),
                        SyntaxFactory.Argument(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName(initialContextName),
                                SyntaxFactory.IdentifierName(nameof(QueryRunContext.Sender))
                            )
                        ),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.MemberAccessExpression(
                                    SyntaxKind.SimpleMemberAccessExpression,
                                    SyntaxFactory.IdentifierName(initialContextName),
                                    SyntaxFactory.IdentifierName(nameof(QueryRunContext.QueryId))
                                )
                            )
                            .WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("queryId"))),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.MemberAccessExpression(
                                    SyntaxKind.SimpleMemberAccessExpression,
                                    SyntaxFactory.IdentifierName(initialContextName),
                                    SyntaxFactory.IdentifierName(nameof(QueryRunContext.QueryProgress))
                                )
                            )
                            .WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("queryProgress"))),
                        SyntaxFactory
                            .Argument(
                                SyntaxFactory.ParseExpression(
                                    $"{initialContextName}.{nameof(QueryRunContext.QueryProgress)} == null ? null : "
                                        + $"{initialContextName}.{nameof(QueryRunContext.QueryProgressOptions)}"
                                )
                            )
                            .WithNameColon(
                                SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("queryProgressOptions"))
                            ),
                    ])
                )
            )
            .WithInitializer(
                SyntaxFactory.InitializerExpression(
                    SyntaxKind.ObjectInitializerExpression,
                    SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                        SyntaxFactory.AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            SyntaxFactory.IdentifierName(nameof(QueryRunContext.TypedParameters)),
                            SyntaxFactory.ParseExpression($"{initialContextName}.TypedParameters")
                        )
                    )
                )
            );
    }

    private static LocalDeclarationStatementSyntax CreateLocalDeclaration(
        TypeSyntax type,
        string name,
        ExpressionSyntax initializer
    )
    {
        return SyntaxFactory.LocalDeclarationStatement(
            SyntaxFactory
                .VariableDeclaration(type)
                .WithVariables(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory
                            .VariableDeclarator(SyntaxFactory.Identifier(name))
                            .WithInitializer(SyntaxFactory.EqualsValueClause(initializer))
                    )
                )
        );
    }

    private static PropertyDeclarationSyntax CreateParameterDefinitionsProperty(
        IReadOnlyList<ScriptParameterDefinition>? parameterDefinitions
    )
    {
        return SyntaxFactory
            .PropertyDeclaration(
                SyntaxFactory.ParseTypeName("IReadOnlyList<ScriptParameterDefinition>"),
                nameof(IParameterizedRunnable.ParameterDefinitions)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
            .WithAccessorList(
                SyntaxFactory.AccessorList(
                    SyntaxFactory.SingletonList(
                        SyntaxFactory
                            .AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
                    )
                )
            )
            .WithInitializer(
                SyntaxFactory.EqualsValueClause(
                    ScriptParameterSyntaxFactory.CreateDefinitionsInitializer(parameterDefinitions)
                )
            )
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
    }

    private static PropertyDeclarationSyntax CreateParameterContractsProperty(
        IReadOnlyList<ScriptParameterDefinition>? parameterDefinitions
    )
    {
        return SyntaxFactory
            .PropertyDeclaration(
                SyntaxFactory.ParseTypeName("IReadOnlyList<ScriptParameterContract>"),
                nameof(IParameterizedRunnable.ParameterContracts)
            )
            .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
            .WithAccessorList(
                SyntaxFactory.AccessorList(
                    SyntaxFactory.SingletonList(
                        SyntaxFactory
                            .AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken))
                    )
                )
            )
            .WithInitializer(
                SyntaxFactory.EqualsValueClause(
                    ScriptParameterSyntaxFactory.CreateContractsInitializer(parameterDefinitions)
                )
            )
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
    }
}
