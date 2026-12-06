using System.Collections.Generic;
using Musoq.Evaluator.Resources;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor
{
    public override void Visit(GroupByNode node)
    {
        VisitChildrenThenNode(node);
    }

    public override void Visit(HavingNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        SetQueryPart(QueryPart.Having);
        node.Expression.Accept(this);
        node.Accept(Visitor);
    }

    public override void Visit(QualifyNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        SetQueryPart(QueryPart.Qualify);
        node.Expression.Accept(this);
        node.Accept(Visitor);
    }

    public override void Visit(JoinSourcesTableFromNode node)
    {
        VisitChildrenThenNode(node);
    }

    public override void Visit(JoinFromNode node)
    {
        var joins = new Stack<JoinFromNode>();

        var join = node;
        while (join != null)
        {
            joins.Push(join);
            join = join.Source as JoinFromNode;
        }

        join = joins.Pop();
        join.Source.Accept(this);
        var sourceIdentifier = ResolveSourceIdentifier(join.Source);
        join.With.Accept(this);

        var firstTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(sourceIdentifier);
        var secondTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(Scope[join.With.Id]);
        secondTableSymbol = ApplyOrdinalityIfNeeded(join, Scope[join.With.Id], secondTableSymbol);

        EnsureSupportedJoinType(join.JoinType);
        if (MakesLeftSideNullable(join.JoinType))
        {
            firstTableSymbol = firstTableSymbol.MakeNullableIfPossible();
            Scope.ScopeSymbolTable.UpdateSymbol(sourceIdentifier, firstTableSymbol);
        }

        if (MakesRightSideNullable(join.JoinType))
        {
            secondTableSymbol = secondTableSymbol.MakeNullableIfPossible();
            Scope.ScopeSymbolTable.UpdateSymbol(Scope[join.With.Id], secondTableSymbol);
        }

        var id = $"{sourceIdentifier}{Scope[join.With.Id]}";

        Scope.ScopeSymbolTable.AddSymbol(id, firstTableSymbol.MergeSymbols(secondTableSymbol, id));
        Scope[MetaAttributes.ProcessedQueryId] = id;

        BindJoinExpressions(join);
        Scope.ScopeSymbolTable.UpdateSymbol(
            id,
            CreateJoinOutputSymbol(join.JoinType, id, firstTableSymbol, secondTableSymbol)
        );
        join.Accept(Visitor);

        while (joins.Count > 0)
        {
            join = joins.Pop();
            join.With.Accept(this);

            var currentTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(Scope[join.With.Id]);
            var previousTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(id);
            currentTableSymbol = ApplyOrdinalityIfNeeded(join, Scope[join.With.Id], currentTableSymbol);

            EnsureSupportedJoinType(join.JoinType);
            if (MakesLeftSideNullable(join.JoinType))
            {
                previousTableSymbol = previousTableSymbol.MakeNullableIfPossible();
                Scope.ScopeSymbolTable.UpdateSymbol(id, previousTableSymbol);
            }

            if (MakesRightSideNullable(join.JoinType))
            {
                currentTableSymbol = currentTableSymbol.MakeNullableIfPossible();
                Scope.ScopeSymbolTable.UpdateSymbol(Scope[join.With.Id], currentTableSymbol);
            }

            id = $"{id}{Scope[join.With.Id]}";

            Scope.ScopeSymbolTable.AddSymbol(id, previousTableSymbol.MergeSymbols(currentTableSymbol, id));
            Scope[MetaAttributes.ProcessedQueryId] = id;

            BindJoinExpressions(join);
            Scope.ScopeSymbolTable.UpdateSymbol(
                id,
                CreateJoinOutputSymbol(join.JoinType, id, previousTableSymbol, currentTableSymbol)
            );
            join.Accept(Visitor);
        }
    }

    private void BindJoinExpressions(JoinFromNode join)
    {
        SetQueryPart(QueryPart.JoinOn);
        try
        {
            join.Expression.Accept(this);
            if (join.TieBreak is { } tieBreak)
            {
                SetQueryPart(QueryPart.AsOfTieBreak);
                tieBreak.Accept(this);
            }
        }
        finally
        {
            SetQueryPart(QueryPart.From);
        }
    }

    public override void Visit(ApplyFromNode node)
    {
        var applies = new Stack<ApplyFromNode>();

        var apply = node;
        while (apply != null)
        {
            applies.Push(apply);
            apply = apply.Source as ApplyFromNode;
        }

        apply = applies.Pop();
        apply.Source.Accept(this);

        var sourceIdentifier = ResolveSourceIdentifier(apply.Source);
        SetApplyInputSource(sourceIdentifier);
        apply.With.Accept(this);

        var firstTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(sourceIdentifier);
        var secondTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(Scope[apply.With.Id]);
        secondTableSymbol = ApplyOrdinalityIfNeeded(apply, Scope[apply.With.Id], secondTableSymbol);

        switch (apply.ApplyType)
        {
            case ApplyType.Cross:
                break;
            case ApplyType.Outer:
                secondTableSymbol = secondTableSymbol.MakeNullableIfPossible();
                Scope.ScopeSymbolTable.UpdateSymbol(Scope[apply.With.Id], secondTableSymbol);
                break;
            default:
                throw new InvalidOperationException($"Unsupported apply type '{apply.ApplyType}'.");
        }

        var id = $"{sourceIdentifier}{Scope[apply.With.Id]}";

        Scope.ScopeSymbolTable.AddSymbol(
            id,
            CreateApplyOutputSymbol(apply.ApplyType, firstTableSymbol, secondTableSymbol)
        );
        Scope[MetaAttributes.ProcessedQueryId] = id;

        apply.Accept(Visitor);

        while (applies.Count > 0)
        {
            apply = applies.Pop();
            SetApplyInputSource(id);
            apply.With.Accept(this);

            var currentTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(Scope[apply.With.Id]);
            var previousTableSymbol = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(id);
            currentTableSymbol = ApplyOrdinalityIfNeeded(apply, Scope[apply.With.Id], currentTableSymbol);

            switch (apply.ApplyType)
            {
                case ApplyType.Cross:
                    break;
                case ApplyType.Outer:
                    currentTableSymbol = currentTableSymbol.MakeNullableIfPossible();
                    Scope.ScopeSymbolTable.UpdateSymbol(Scope[apply.With.Id], currentTableSymbol);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported apply type '{apply.ApplyType}'.");
            }

            id = $"{id}{Scope[apply.With.Id]}";

            Scope.ScopeSymbolTable.AddSymbol(
                id,
                CreateApplyOutputSymbol(apply.ApplyType, previousTableSymbol, currentTableSymbol)
            );
            Scope[MetaAttributes.ProcessedQueryId] = id;

            apply.Accept(Visitor);
        }
    }

    private void SetApplyInputSource(string identifier)
    {
        if (Visitor is BuildMetadataAndInferTypesVisitor metadataVisitor)
            metadataVisitor.SetApplyInputSource(identifier);
    }

    public override void Visit(ValuesFromNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ValuesSourceLiteralValidator.Validate(node);

        VisitChildrenThenNode(node);
    }
}
