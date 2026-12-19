using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Execution.Facts;
using Musoq.Evaluator.IR.Logical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal static class ExecutionTypedRowBufferResolver
{
    public static IReadOnlyDictionary<string, GeneratedRowShape> Resolve(
        ExecutionPlan plan,
        string? finalShapeTableName = null
    )
    {
        var block = plan.Body;
        var result = new Dictionary<string, GeneratedRowShape>(
            ResolveSetOperationTypedRowBuffers(block, finalShapeTableName),
            StringComparer.Ordinal
        );

        foreach (var (name, rowShape) in ResolveMaterializedGeneratedRowTypedBuffers(block))
            result.TryAdd(name, rowShape);

        foreach (var representation in plan.StoredTableRepresentations)
        {
            if (representation.OrderedRows is not { } ordered)
                continue;
            result.Add(ordered.Source, representation.RowShape);
            result.Add(ordered.Target, representation.RowShape);
        }

        return result;
    }

    private static IReadOnlyDictionary<string, GeneratedRowShape> ResolveSetOperationTypedRowBuffers(
        ExecutionBlock block,
        string? finalShapeTableName
    )
    {
        var rowShapesByTableName = CreateTableRowShapeMap(block);
        var candidates = new HashSet<string>(StringComparer.Ordinal);
        var nodes = ExecutionIrAnalysis.FlattenNodes(block).ToArray();
        var tableStoredNames = nodes
            .OfType<ExecutionStoreTable>()
            .Select(static store => store.Table.Name)
            .ToHashSet(StringComparer.Ordinal);
        var typedStores = CollectTypedSetStores(nodes, rowShapesByTableName);
        var blocked = CreateBlockedSetOperationTypedRowBuffers(nodes, tableStoredNames, typedStores);

        foreach (
            var setOperation in nodes
                .OfType<ExecutionSetOperation>()
                .Where(setOperation =>
                    CanUseTypedSetOperationBuffers(setOperation, tableStoredNames, typedStores, blocked)
                )
        )
        {
            candidates.Add(setOperation.Left.Name);
            candidates.Add(setOperation.Right.Name);

            if (
                finalShapeTableName == null
                || !string.Equals(setOperation.Target.Name, finalShapeTableName, StringComparison.Ordinal)
            )
            {
                candidates.Add(setOperation.Target.Name);
            }
        }

        var changed = true;
        while (changed)
        {
            changed = false;

            foreach (var node in nodes)
            {
                if (
                    ExecutionNodeFacts.TryGetTablePostOperation(node, out var postOperation)
                    && candidates.Contains(postOperation.Target.Name)
                    && candidates.Add(postOperation.Source.Name)
                )
                {
                    changed = true;
                    continue;
                }

                if (
                    node is ExecutionSetOperation setOperation
                    && CanUseTypedSetOperationBuffers(setOperation, tableStoredNames, typedStores, blocked)
                    && candidates.Contains(setOperation.Target.Name)
                )
                {
                    changed |= candidates.Add(setOperation.Left.Name);
                    changed |= candidates.Add(setOperation.Right.Name);
                }
            }
        }

        return candidates
            .Except(blocked, StringComparer.Ordinal)
            .Where(rowShapesByTableName.ContainsKey)
            .ToDictionary(static name => name, name => rowShapesByTableName[name], StringComparer.Ordinal);
    }

    private static IReadOnlyDictionary<string, GeneratedRowShape> ResolveMaterializedGeneratedRowTypedBuffers(
        ExecutionBlock block
    )
    {
        var rowShapesByTableName = CreateTableRowShapeMap(block);
        var nodes = ExecutionIrAnalysis.FlattenNodes(block).ToArray();
        var tableStoredNames = nodes
            .OfType<ExecutionStoreTable>()
            .Select(static store => store.Table.Name)
            .ToHashSet(StringComparer.Ordinal);
        var candidates = new Dictionary<string, GeneratedRowShape>(StringComparer.Ordinal);

        foreach (var materialize in nodes.OfType<ExecutionMaterializeList>())
        {
            if (
                materialize.GeneratedRowShape == null
                || !TryGetMaterializedGeneratedRowTableSource(materialize.Source, out var sourceName)
                || tableStoredNames.Contains(sourceName)
                || !rowShapesByTableName.TryGetValue(sourceName, out var rowShape)
                || !string.Equals(rowShape.TypeName, materialize.GeneratedRowShape.TypeName, StringComparison.Ordinal)
                || !CanUseMaterializedGeneratedRowTypedBuffer(nodes, sourceName)
            )
            {
                continue;
            }

            candidates.TryAdd(sourceName, rowShape);
        }

        foreach (var materialize in nodes.OfType<ExecutionMaterializeFilteredList>())
        {
            if (
                materialize.GeneratedRowShape == null
                || !TryGetMaterializedGeneratedRowTableSource(materialize.Source, out var sourceName)
                || tableStoredNames.Contains(sourceName)
                || !rowShapesByTableName.TryGetValue(sourceName, out var rowShape)
                || !string.Equals(rowShape.TypeName, materialize.GeneratedRowShape.TypeName, StringComparison.Ordinal)
                || !CanUseMaterializedGeneratedRowTypedBuffer(nodes, sourceName)
            )
            {
                continue;
            }

            candidates.TryAdd(sourceName, rowShape);
        }

        return candidates;
    }

    internal static Dictionary<string, GeneratedRowShape> CreateTableRowShapeMap(ExecutionBlock block)
    {
        var result = new Dictionary<string, GeneratedRowShape>(StringComparer.Ordinal);

        foreach (var node in ExecutionIrAnalysis.FlattenNodes(block))
        {
            switch (node)
            {
                case ExecutionCreateTable createTable:
                    result[createTable.Table.Name] = createTable.RowShape;
                    break;
                case ExecutionProjectTable projectTable:
                    result[projectTable.Target.Name] = projectTable.RowShape;
                    break;
                case ExecutionMaterializeRecordListToTable materialize:
                    result[materialize.Target.Name] = materialize.RowShape;
                    break;
                case ExecutionDistinctTable distinct
                    when result.TryGetValue(distinct.Source.Name, out var distinctShape):
                    result[distinct.Target.Name] = distinctShape;
                    break;
                case ExecutionSortTable sort when result.TryGetValue(sort.Source.Name, out var sortShape):
                    result[sort.Target.Name] = sortShape;
                    break;
                case ExecutionTopNTable topN when result.TryGetValue(topN.Source.Name, out var topNShape):
                    result[topN.Target.Name] = topNShape;
                    break;
                case ExecutionTopOffsetTable topOffset
                    when result.TryGetValue(topOffset.Source.Name, out var topOffsetShape):
                    result[topOffset.Target.Name] = topOffsetShape;
                    break;
                case ExecutionSkipTable skip when result.TryGetValue(skip.Source.Name, out var skipShape):
                    result[skip.Target.Name] = skipShape;
                    break;
                case ExecutionTakeTable take when result.TryGetValue(take.Source.Name, out var takeShape):
                    result[take.Target.Name] = takeShape;
                    break;
                case ExecutionSliceTable slice when result.TryGetValue(slice.Source.Name, out var sliceShape):
                    result[slice.Target.Name] = sliceShape;
                    break;
                case ExecutionSetOperation setOperation
                    when result.TryGetValue(setOperation.Left.Name, out var setOperationShape):
                    result[setOperation.Target.Name] = setOperationShape;
                    break;
            }
        }

        return result;
    }

    private static bool TryGetMaterializedGeneratedRowTableSource(ExecutionExpression source, out string tableName)
    {
        if (
            source is ExecutionRowStream
            {
                Kind: ExecutionRowStreamKind.Rows,
                RowsAccess: ExecutionRowStreamRowsAccess.TableRows
            } rows
        )
        {
            tableName = rows.Variable.Name;
            return true;
        }

        tableName = string.Empty;
        return false;
    }

    private static bool CanUseMaterializedGeneratedRowTypedBuffer(IReadOnlyList<ExecutionNode> nodes, string tableName)
    {
        foreach (var node in nodes)
        {
            if (IsAllowedMaterializedGeneratedRowBufferNode(node, tableName))
                continue;

            if (NodeReferencesVariableWithoutChildBlocks(node, tableName))
                return false;
        }

        return true;
    }

    private static bool IsAllowedMaterializedGeneratedRowBufferNode(ExecutionNode node, string tableName)
    {
        return node switch
        {
            ExecutionCreateTable createTable => HasName(createTable.Table, tableName),
            ExecutionEnsureTableCapacity ensureCapacity => HasName(ensureCapacity.Table, tableName),
            ExecutionAppendRow appendRow => HasName(appendRow.Table, tableName),
            ExecutionAppendExistingRow appendRow => HasName(appendRow.Table, tableName),
            ExecutionMaterializeList materialize => TryGetMaterializedGeneratedRowTableSource(
                materialize.Source,
                out var sourceName
            ) && string.Equals(sourceName, tableName, StringComparison.Ordinal),
            ExecutionMaterializeFilteredList materialize => TryGetMaterializedGeneratedRowTableSource(
                materialize.Source,
                out var sourceName
            ) && string.Equals(sourceName, tableName, StringComparison.Ordinal),
            _ => false,
        };
    }

    private static bool NodeReferencesVariableWithoutChildBlocks(ExecutionNode node, string variableName)
    {
        return ExecutionNodeFacts.GetDirectVariableReferences(node).Any(variable => HasName(variable, variableName))
            || ExecutionIrAnalysis.ContainsVariableUse(ExecutionIrAnalysis.GetNodeExpressions(node), variableName);
    }

    private static bool CanUseTypedSetOperationBuffers(
        ExecutionSetOperation setOperation,
        IReadOnlySet<string> tableStoredNames,
        IReadOnlySet<string> typedStores,
        IReadOnlySet<string> blocked
    )
    {
        return (!tableStoredNames.Contains(setOperation.Target.Name) || typedStores.Contains(setOperation.Target.Name))
            && !blocked.Contains(setOperation.Target.Name)
            && !blocked.Contains(setOperation.Left.Name)
            && !blocked.Contains(setOperation.Right.Name)
            && (
                setOperation.Kind == SetOpKind.UnionAll
                || setOperation.Strategy == ExecutionSetOperationStrategy.HashSet
                || setOperation.Strategy == ExecutionSetOperationStrategy.GeneratedEqualityLoop
            );
    }

    private static HashSet<string> CreateBlockedSetOperationTypedRowBuffers(
        IReadOnlyList<ExecutionNode> nodes,
        IReadOnlySet<string> tableStoredNames,
        IReadOnlySet<string> typedStores
    )
    {
        var blocked = new HashSet<string>(StringComparer.Ordinal);

        foreach (var setOperation in nodes.OfType<ExecutionSetOperation>())
        {
            if (
                (!tableStoredNames.Contains(setOperation.Target.Name) || typedStores.Contains(setOperation.Target.Name))
                && (
                    setOperation.Kind == SetOpKind.UnionAll
                    || setOperation.Strategy == ExecutionSetOperationStrategy.HashSet
                    || setOperation.Strategy == ExecutionSetOperationStrategy.GeneratedEqualityLoop
                )
            )
            {
                continue;
            }

            blocked.Add(setOperation.Target.Name);
            blocked.Add(setOperation.Left.Name);
            blocked.Add(setOperation.Right.Name);
        }

        var changed = true;
        while (changed)
        {
            changed = false;

            foreach (var node in nodes)
            {
                if (
                    ExecutionNodeFacts.TryGetTablePostOperation(node, out var postOperation)
                    && blocked.Contains(postOperation.Target.Name)
                    && blocked.Add(postOperation.Source.Name)
                )
                {
                    changed = true;
                    continue;
                }

                if (node is ExecutionSetOperation setOperation && blocked.Contains(setOperation.Target.Name))
                {
                    changed |= blocked.Add(setOperation.Left.Name);
                    changed |= blocked.Add(setOperation.Right.Name);
                }
            }
        }

        return blocked;
    }

    private static bool AreSetArmShapesCompatible(GeneratedRowShape left, GeneratedRowShape right)
    {
        if (left.Fields.Count != right.Fields.Count)
            return false;

        for (var index = 0; index < left.Fields.Count; index++)
        {
            var leftField = left.Fields[index];
            var rightField = right.Fields[index];
            if (!string.Equals(leftField.Type.StableId, rightField.Type.StableId, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    internal static HashSet<string> CollectTypedSetStores(
        IReadOnlyList<ExecutionNode> nodes,
        IReadOnlyDictionary<string, GeneratedRowShape> shapes
    )
    {
        if (!nodes.OfType<ExecutionSetOperation>().Any())
            return [];
        var block = new ExecutionBlock(nodes);
        var stores = nodes.OfType<ExecutionStoreTable>().ToLookup(store => store.TableIndex);
        // Row-wise consumers accept the generated rows. Keep legacy collection
        // inputs and whole-relation consumers on their original representation.
        var excluded = ExecutionIrAnalysis
            .CollectExpressions<ExecutionStoredTable>(block)
            .Select(table => table.TableIndex)
            .ToHashSet();
        foreach (var input in ExecutionIrAnalysis.CollectExpressions<ExecutionCteCollectionInput>(block))
        {
            if (input.Rows is ExecutionStoredTableRows rows && !IsStructuralCteConsumer(input))
                excluded.Add(rows.TableIndex);
        }

        var compatible = nodes
            .OfType<ExecutionSetOperation>()
            .Where(operation =>
                shapes.TryGetValue(operation.Left.Name, out var left)
                && shapes.TryGetValue(operation.Right.Name, out var right)
                && AreSetArmShapesCompatible(left, right)
            )
            .Select(operation => operation.Target.Name)
            .ToHashSet(StringComparer.Ordinal);
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rows in ExecutionIrAnalysis.CollectExpressions<ExecutionStoredTableRows>(block))
        {
            if (!excluded.Contains(rows.TableIndex) && stores[rows.TableIndex].Count() == 1)
                result.Add(stores[rows.TableIndex].Single().Table.Name);
        }
        result.IntersectWith(compatible);
        return result;
    }

    /// <summary>
    /// Identifies the CTE relation inputs that are part of the structural
    /// datasource contract.  Ordinary relational subquery consumers also use
    /// <see cref="ExecutionCteCollectionInput"/>, but they must retain the
    /// legacy <c>Row</c> representation and cannot opt a set operation into
    /// generated-row storage.  Structural lowering attaches either a
    /// construction plan (record receiver) or a demand limit binding (all
    /// structural roots), which gives the planner an explicit marker without
    /// inspecting CLR types or guessing from field count.
    internal static bool IsStructuralCteConsumer(ExecutionCteCollectionInput input) =>
        input.ConstructionPlan != null || input.LimitBinding != null;

    private static bool HasName(ExecutionVariable variable, string variableName)
    {
        return string.Equals(variable.Name, variableName, StringComparison.Ordinal);
    }
}
