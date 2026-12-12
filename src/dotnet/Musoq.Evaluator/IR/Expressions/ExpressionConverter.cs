using System.Linq;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.Visitors;
using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Expressions;

public sealed partial class ExpressionConverter
{
    private int _windowIndex;
    private readonly Func<WindowFunctionNode, WindowFunctionRef> _windowFunctionConverter;
    private readonly Func<string, string, ColumnStability> _columnStabilityResolver;
    private readonly Func<string, string, EnumTypeDescriptor?> _columnEnumTypeResolver;
    private readonly Func<Node, LogicalNode>? _subqueryPlanBuilder;
    private readonly Func<string> _subqueryNameGenerator;
    private int _subqueryIndex;
    internal Func<string, string, EnumTypeDescriptor?>? ScalarEnumElementResolver { get; init; }

    public ExpressionConverter(
        Func<WindowFunctionNode, WindowFunctionRef>? windowFunctionConverter = null,
        Func<string, string, ColumnStability>? columnStabilityResolver = null,
        Func<string, string, EnumTypeDescriptor?>? columnEnumTypeResolver = null,
        Func<Node, LogicalNode>? subqueryPlanBuilder = null,
        Func<string>? subqueryNameGenerator = null
    )
    {
        _windowFunctionConverter = windowFunctionConverter ?? ConvertWindowFunctionCore;
        _columnStabilityResolver = columnStabilityResolver ?? ((_, _) => ColumnStability.Stable);
        _columnEnumTypeResolver = columnEnumTypeResolver ?? ((_, _) => null);
        _subqueryPlanBuilder = subqueryPlanBuilder;
        _subqueryNameGenerator = subqueryNameGenerator ?? (() => $"Subquery{_subqueryIndex++}");
    }

    private ColumnStability ResolveColumnStability(string alias, string columnName) =>
        _columnStabilityResolver(alias, columnName);

    private EnumTypeDescriptor? ResolveColumnEnumType(string alias, string columnName) =>
        _columnEnumTypeResolver(alias, columnName);

    public IrExpression Convert(Node node) => Convert(node, null);

    public IrExpression Convert(Node node, Type? expectedType)
    {
        ArgumentNullException.ThrowIfNull(node);
        var expression = node switch
        {
            SubqueryApplyNode subquery => ConvertSubquery(subquery),
            SubqueryParameterNode parameter => new SubqueryParameterRef(parameter.Index, RequireReturnType(parameter))
            {
                EnumType = parameter.EnumType,
            },
            AccessColumnNode col => ConvertColumnAccess(col),
            ParameterReferenceNode parameter => StructuralReferenceExpressionFactory.CreateParameter(
                parameter.Name,
                RequireReturnType(parameter),
                expectedType
            ),
            ScriptVariableReferenceNode variable => StructuralReferenceExpressionFactory.CreateVariable(
                variable.Name,
                RequireReturnType(variable),
                expectedType
            ),
            AggregateIdentifierNode n => new Literal(n.ObjValue, RequireReturnType(n), n.DisplayName),
            ConstantValueNode n => new Literal(n.ObjValue, RequireReturnType(n)),
            NullNode n => new Literal(null, expectedType ?? RequireReturnType(n))
            {
                GeneratedTypeName = n.IntendedTypeName,
            },
            StringConcatenationNode n => ConvertBinaryOp(n, BinaryOpKind.SqlStringConcatenate),
            AddNode n => ConvertBinaryOp(
                n,
                n.ReturnType == typeof(string) ? BinaryOpKind.StringConcatenate : BinaryOpKind.Add
            ),
            HyphenNode n => ConvertBinaryOp(n, BinaryOpKind.Subtract),
            StarNode n => ConvertBinaryOp(n, BinaryOpKind.Multiply),
            FSlashNode n => ConvertBinaryOp(n, BinaryOpKind.Divide),
            ModuloNode n => ConvertBinaryOp(n, BinaryOpKind.Modulo),
            AndNode n => ConvertBinaryOp(n, BinaryOpKind.And),
            OrNode n => ConvertBinaryOp(n, BinaryOpKind.Or),
            EqualityNode n => ConvertBinaryOp(n, BinaryOpKind.Equal),
            DiffNode n => ConvertBinaryOp(n, BinaryOpKind.NotEqual),
            IsDistinctFromNode n => ConvertBinaryOp(
                n,
                n.IsNegated ? BinaryOpKind.IsNotDistinctFrom : BinaryOpKind.IsDistinctFrom
            ),
            GreaterNode n => ConvertBinaryOp(n, BinaryOpKind.GreaterThan),
            LessNode n => ConvertBinaryOp(n, BinaryOpKind.LessThan),
            GreaterOrEqualNode n => ConvertBinaryOp(n, BinaryOpKind.GreaterOrEqual),
            LessOrEqualNode n => ConvertBinaryOp(n, BinaryOpKind.LessOrEqual),

            BitwiseAndNode n => ConvertBinaryOp(n, BinaryOpKind.BitwiseAnd),
            BitwiseOrNode n => ConvertBinaryOp(n, BinaryOpKind.BitwiseOr),
            BitwiseXorNode n => ConvertBinaryOp(n, BinaryOpKind.BitwiseXor),
            LeftShiftNode n => ConvertBinaryOp(n, BinaryOpKind.LeftShift),
            RightShiftNode n => ConvertBinaryOp(n, BinaryOpKind.RightShift),
            CoalesceNode n => ConvertCoalesce(n),
            CastNode n => ConvertCast(n),
            NotNode n => ConvertNot(n),

            AccessMethodNode n => ConvertMethodCall(n),
            DotNode n => ConvertDotAccess(n),
            IsNullNode n => new IsNullCheck(Convert(n.Expression), n.IsNegated, RequireReturnType(n)),
            RowPresenceNode n => ConvertRowPresence(n),
            InNode n => ConvertInNode(n),
            CollectionInNode n => ConvertCollectionInNode(n),
            ContainsNode n => ConvertContainsNode(n),

            LikeNode n => new PatternMatch(Convert(n.Left), Convert(n.Right), PatternKind.Like, RequireReturnType(n)),
            RLikeNode n => new PatternMatch(Convert(n.Left), Convert(n.Right), PatternKind.RLike, RequireReturnType(n)),
            BetweenNode n => ConvertBetween(n),
            CaseNode n => ConvertCaseNode(n),
            WindowFunctionNode n => ConvertWindowFunction(n),
            AllColumnsNode => new WildcardLiteral(typeof(void)),
            FieldNode n => Convert(n.Expression),
            RecordLiteralNode n => ConvertRecordLiteral(n, expectedType),
            ArrayLiteralNode n => ConvertArrayLiteral(n, expectedType),

            ShortCircuitingNodeLeft n => Convert(n.Expression),
            ShortCircuitingNodeRight n => Convert(n.Expression),

            WhenNode n => Convert(n.Expression),
            ThenNode n => Convert(n.Expression, expectedType),
            ElseNode n => Convert(n.Expression, expectedType),

            ArrayIndexNode n => ConvertArrayAccess(n),
            AccessObjectArrayNode n => ConvertAccessObjectArray(n),
            AccessObjectKeyNode n => ConvertAccessObjectKey(n),
            IdentifierNode n => new CteTableRef(n.Name),

            _ => throw new UnsupportedIrShapeException(
                $"Cannot convert AST node of type '{node.GetType().Name}' to IR expression."
            ),
        };

        return WithSourceSpan(expression, node);
    }

    private SubqueryExpression ConvertSubquery(SubqueryApplyNode node)
    {
        var identifier = _subqueryNameGenerator();
        var builder = _subqueryPlanBuilder ?? BuildStandaloneSubquery;
        var query = builder(node.Subquery);
        return new SubqueryExpression(
            identifier,
            (SubqueryResultKind)node.Kind,
            query,
            node.Bindings.Select(binding => Convert(binding)).ToArray(),
            node.Operand is null ? null : Convert(node.Operand),
            node.ReturnType
        )
        {
            BindingKey = node.BindingKey,
            EnumType = node.Kind == SubqueryApplyKind.Scalar ? query.OutputSchema.Columns[0].EnumType : null,
            Comparison = node.Comparison switch
            {
                Musoq.Parser.Tokens.TokenType.Greater => BinaryOpKind.GreaterThan,
                Musoq.Parser.Tokens.TokenType.GreaterEqual => BinaryOpKind.GreaterOrEqual,
                Musoq.Parser.Tokens.TokenType.Less => BinaryOpKind.LessThan,
                Musoq.Parser.Tokens.TokenType.LessEqual => BinaryOpKind.LessOrEqual,
                Musoq.Parser.Tokens.TokenType.Diff => BinaryOpKind.NotEqual,
                _ => BinaryOpKind.Equal,
            },
        };
    }

    private static LogicalNode BuildStandaloneSubquery(Node node)
    {
        var builder = new LogicalPlanBuilder();
        node.Accept(new LogicalPlanBuildTraverseVisitor(builder));
        return builder.Result ?? throw new InvalidOperationException("Subquery did not produce a logical plan.");
    }

    private IrExpression ConvertDotAccess(DotNode node)
    {
        if (HasComputedReceiver(node.Root))
            return ConvertComputedMember(node);

        if (node.Expression is AccessObjectKeyNode keyAccess && keyAccess.PropertyInfo != null)
            return BuildIndexedAccess(
                node,
                keyAccess.PropertyInfo.PropertyType,
                new Literal(keyAccess.Token.Key, typeof(string))
            );

        if (node.Expression is AccessObjectArrayNode arrayAccess && arrayAccess.PropertyInfo != null)
            return BuildIndexedAccess(
                node,
                arrayAccess.PropertyInfo.PropertyType,
                new Literal(arrayAccess.Token.Index, typeof(int))
            );

        // When an indexer appears in the middle of a dot-chain (for example Complex.Array[0].Id), encode
        // the indexer into the path string for concrete member/indexed operation binding.
        if (ContainsIndexerNode(node))
        {
            var (indexerAlias, indexerName) = ExtractPathWithIndexers(node);
            if (string.IsNullOrWhiteSpace(indexerAlias))
                (indexerAlias, indexerName) = SplitLeadingAlias(indexerName, indexerAlias);

            return new ColumnRef(indexerAlias, indexerName, RequireReturnType(node), node.IntendedTypeName)
            {
                IsNullSafePath = node.IsNullSafePath,
                Stability = ResolveColumnStability(indexerAlias, indexerName),
                EnumType = ResolveNativeEnumType(node) ?? ResolveColumnEnumType(indexerAlias, indexerName),
            };
        }

        var (alias, name) = ExtractPath(node);

        if (string.IsNullOrWhiteSpace(alias))
            (alias, name) = SplitLeadingAlias(name, alias);

        return new ColumnRef(alias, name, RequireReturnType(node), node.IntendedTypeName)
        {
            IsNullSafePath = node.IsNullSafePath,
            Stability = ResolveColumnStability(alias, name),
            EnumType = ResolveNativeEnumType(node) ?? ResolveColumnEnumType(alias, name),
        };
    }

    private IrExpression BuildIndexedAccess(DotNode node, Type indexableType, Literal indexExpr)
    {
        var (alias, name) = MergePath(
            ExtractPathWithIndexers(node.Root),
            ComposePathSegment(ExtractPath(node.Expression))
        );
        if (string.IsNullOrWhiteSpace(alias))
            (alias, name) = SplitLeadingAlias(name, alias);

        var arrayExpr = new ColumnRef(
            alias,
            name,
            indexableType,
            ResolveIndexedArrayTypeName(node.IntendedTypeName, indexableType)
        )
        {
            IsNullSafePath = node.IsNullSafePath,
            Stability = ResolveColumnStability(alias, name),
        };
        var returnType = RequireReturnType(node);
        var access = new ArrayAccess(arrayExpr, indexExpr, returnType, returnType);
        if (!node.IsNullSafePath || Nullable.GetUnderlyingType(returnType) is null)
            return access;
        return new CaseWhen(
            [new CaseWhenBranch(new IsNullCheck(arrayExpr, false, typeof(bool)), new Literal(null, returnType))],
            access,
            returnType
        );
    }

    private BinaryOp ConvertBinaryOp(BinaryNode node, BinaryOpKind kind)
    {
        var left = Convert(node.Left);
        var right = Convert(node.Right);
        (left, right) = ComparisonOperandBinding.Normalize(kind, left, right);
        return new(
            kind,
            left,
            right,
            IrExpressionNullSemantics.BinaryResultType(kind, left, right, RequireReturnType(node))
        )
        {
            UsesSqlNullSemantics = IrExpressionNullSemantics.IsSqlComparison(kind),
            IsMaterializedMembershipEquality = node is MaterializedInEqualityNode,
        };
    }

    private IrExpression ConvertNot(NotNode node)
    {
        var operand = Convert(node.Expression);
        if (operand is InCheck inCheck)
            return inCheck with { IsNegated = !inCheck.IsNegated };

        return new UnaryOp(
            UnaryOpKind.Not,
            operand,
            IrExpressionNullSemantics.IsNullableBoolean(operand) ? typeof(bool?) : RequireReturnType(node)
        );
    }

    private Between ConvertBetween(BetweenNode node)
    {
        var expression = Convert(node.Expression);
        var low = Convert(node.Min);
        var high = Convert(node.Max);
        return new(
            expression,
            low,
            high,
            IrExpressionNullSemantics.CanBeNull(expression)
            || IrExpressionNullSemantics.CanBeNull(low)
            || IrExpressionNullSemantics.CanBeNull(high)
                ? typeof(bool?)
                : RequireReturnType(node)
        );
    }

    private IrExpression ConvertMethodCall(AccessMethodNode node)
    {
        var args = node.Arguments.Args.Select(Convert).ToList();
        if (node.Method == null)
            throw new InvalidOperationException($"AccessMethodNode '{node}' is missing Method; cannot lower to IR.");

        if (EnumIntrinsicMethodFacts.TryGetKind(node.Method, out var intrinsic))
            return ConvertEnumIntrinsic(node, args, intrinsic);

        return new MethodCall(node.Method, args, node.Alias, NormalizeNativeEnumReturnType(RequireReturnType(node)))
        {
            IntervalLocation =
                node.Method.DeclaringType == typeof(Musoq.Evaluator.Helpers.IntervalOperations) && node.HasSpan
                    ? ((long)node.Span.Start << 32) | (uint)node.Span.Length
                    : 0,
            BufferSemantics = ByteBufferMethodBinding.Describe(node.Method),
            EnumType = ResolveMethodEnumType(node, args),
        };
    }

    private InCheck ConvertInNode(InNode node) =>
        new InCheck(Convert(node.Left), ((ArgsListNode)node.Right).Args.Select(Convert).ToList(), typeof(bool?))
        {
            SqlSemantics = true,
        };

    private InCheck ConvertContainsNode(ContainsNode node) =>
        new InCheck(Convert(node.Left), node.ToCompareExpression.Args.Select(Convert).ToList(), RequireReturnType(node))
        {
            SqlSemantics = false,
        };

    private CaseWhen ConvertCaseNode(CaseNode node)
    {
        var returnType = RequireReturnType(node);
        var arrayResultType = returnType.IsArray ? returnType : null;
        var branches = node
            .WhenThenPairs.Select(pair => new CaseWhenBranch(Convert(pair.When), Convert(pair.Then, arrayResultType)))
            .ToArray();

        var elseExpr = node.Else is not NullNode ? Convert(node.Else, arrayResultType) : null;

        return new CaseWhen(
            branches,
            elseExpr,
            IrExpressionNullSemantics.CaseResultType(returnType, branches, elseExpr)
        )
        {
            InterpretationTypeName = InterpretationPropertyBinding.GetIntendedTypeName(node),
            EnumType = ResolveCommonEnumType(
                branches.Select(static branch => (IrExpression?)branch.Result).Append(elseExpr)
            ),
        };
    }

    private WindowFunctionRef ConvertWindowFunction(WindowFunctionNode node) => _windowFunctionConverter(node);

    private WindowFunctionRef ConvertWindowFunctionCore(WindowFunctionNode node) =>
        new(_windowIndex++, RequireReturnType(node));
}
