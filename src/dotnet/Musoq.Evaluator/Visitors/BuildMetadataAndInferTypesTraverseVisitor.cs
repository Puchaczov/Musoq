using System.Collections.Generic;
using Musoq.Evaluator.Utils;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor(IAwareExpressionVisitor visitor)
    : InterpretationSchemaDefinitionSkippingTraverseVisitor<IAwareExpressionVisitor>(visitor),
        IQueryPartAwareExpressionVisitor
{
    private readonly Stack<Scope> _scopes = new();

    private IdentifierNode? _theMostInnerIdentifier;

    public Scope Scope { get; private set; } = new(null, -1, "Root");

    public override void Visit(DotNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var self = node;
        var theMostOuter = self;
        while (self is not null)
        {
            theMostOuter = self;
            self = self.Root as DotNode;
        }

        var ident = theMostOuter.Root as IdentifierNode;

        if (ident != null && node == theMostOuter && Scope.ScopeSymbolTable.SymbolIsOfType<TableSymbol>(ident.Name))
        {
            if (TryVisitNamedObjectKey(theMostOuter, ident) || TryVisitQualifiedArray(theMostOuter, ident))
                return;

            IdentifierNode? column;
            if (theMostOuter.Expression is DotNode dotNode)
                column = dotNode.Root as IdentifierNode;
            else
                column = theMostOuter.Expression as IdentifierNode;

            if (column != null)
            {
                var access = new AccessColumnNode(column.Name, ident.Name, node.Span);
                access.WithFullSpan(ident.Span.Through(column.Span));
                Visit(access);
                return;
            }
        }

        if (
            ident != null
            && node == theMostOuter
            && !Scope.ScopeSymbolTable.SymbolIsOfType<TableSymbol>(ident.Name)
            && theMostOuter.Expression is IdentifierNode qualifiedColumn
            && (
                !Visitor.IsCurrentContextColumn(ident.Name)
                || Visitor is BuildMetadataAndInferTypesVisitor binder
                    && binder.IsSubqueryOuterColumn(ident.Name, qualifiedColumn.Name)
            )
        )
        {
            if (
                Visitor is BuildMetadataAndInferTypesVisitor metadata
                && metadata.TryBindOuterLiteralIndex(qualifiedColumn, ident.Name)
            )
                return;
            var access = new AccessColumnNode(qualifiedColumn.Name, ident.Name, ident.SpanOrEmpty());
            access.WithFullSpan(ident.Span.Through(qualifiedColumn.Span));
            Visit(access);
            return;
        }

        var setTheMostInnerIdentifier = false;
        if (_theMostInnerIdentifier is null)
        {
            _theMostInnerIdentifier = node.Expression as IdentifierNode;
            if (_theMostInnerIdentifier != null)
                setTheMostInnerIdentifier = true;
        }

        if (_theMostInnerIdentifier is not null && setTheMostInnerIdentifier)
            Visitor.SetTheMostInnerIdentifierOfDotNode(_theMostInnerIdentifier);

        self = node;

        while (self is not null)
        {
            self.Root.Accept(this);
            self.Expression.Accept(this);
            self.Accept(Visitor);

            self = self.Expression as DotNode;
        }

        if (_theMostInnerIdentifier is not null && setTheMostInnerIdentifier)
        {
            Visitor.SetTheMostInnerIdentifierOfDotNode(null);
            _theMostInnerIdentifier = null;
        }
    }
}
