using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests.Architecture;

/// <summary>Independently inventory syntax declarations so trimming cannot hide missing traversal cases.</summary>
[TestClass]
public sealed class ParserStructuralTraversalTests
{
    private static readonly HashSet<string> Leaves =
    [
        "AccessColumnNode",
        "AccessObjectArrayNode",
        "AccessObjectKeyNode",
        "AccessRawIdentifierNode",
        "BinaryIntegerNode",
        "BooleanNode",
        "CreateTableNode",
        "DecimalNode",
        "DiagnosticCommandNode",
        "EnumMemberNode",
        "HexIntegerNode",
        "IdentifierNode",
        "IntegerNode",
        "IntoNode",
        "NullNode",
        "OctalIntegerNode",
        "ParameterReferenceNode",
        "PropertyValueNode",
        "PutTrueNode",
        "RenameTableNode",
        "ScriptVariableReferenceNode",
        "ShouldBePresentInTheTable",
        "StringNode",
        "WindowFrameBoundNode",
        "WordNode",
        "InMemoryGroupedFromNode",
        "InMemoryTableFromNode",
        "PropertyFromNode",
        "ReferentialFromNode",
        "SchemaMethodFromNode",
        "AlignmentNode",
        "BitsTypeNode",
        "PrimitiveTypeNode",
        "SchemaReferenceTypeNode",
    ];

    // These concrete nodes deliberately share their base traversal. Any new child still requires a rule.
    private static readonly HashSet<string> Inherited =
    [
        "AccessRefreshAggregationScoreNode",
        "AddNode",
        "AndNode",
        "BitwiseAndNode",
        "BitwiseOrNode",
        "BitwiseXorNode",
        "CoalesceNode",
        "CollectionInNode",
        "ContainsNode",
        "DetailedQueryNode",
        "DiffNode",
        "ElseNode",
        "EqualityNode",
        "ExceptNode",
        "FieldOrderedNode",
        "FSlashNode",
        "GreaterNode",
        "GreaterOrEqualNode",
        "GroupSelectNode",
        "HyphenNode",
        "InNode",
        "InternalQueryNode",
        "IntersectNode",
        "IsDistinctFromNode",
        "LeftShiftNode",
        "LessNode",
        "LessOrEqualNode",
        "LikeNode",
        "ModuloNode",
        "NotNode",
        "OrNode",
        "RightShiftNode",
        "RLikeNode",
        "RootNode",
        "SkipNode",
        "StarNode",
        "StringConcatenationNode",
        "TakeNode",
        "ThenNode",
        "UnionAllNode",
        "UnionNode",
        "WhenNode",
        "ApplyFromNode",
        "JoinFromNode",
    ];

    private static readonly HashSet<string> Aliases =
    [
        "CollectionInNode.Collection",
        "ContainsNode.ToCompareExpression",
        "BinarySwitchTypeNode.DefaultCase",
    ];

    [TestMethod]
    public void ParserOwnedNodes_ShouldHaveExplicitStructuralCoverage()
    {
        var files = RepositorySourceScan.ProductionSourceFiles(RepositorySourceScan.RepositoryRoot(), "Musoq.Parser");
        var declarations = files.SelectMany(Declarations).ToArray();
        var structuralFiles = files
            .Where(file =>
                Path.GetFileName(file).StartsWith("NodeStructure", StringComparison.Ordinal)
                || Path.GetFileName(file) is "AstChildren.cs" or "AstWalker.cs"
            )
            .ToArray();
        foreach (var file in structuralFiles)
        {
            var discovery = Declarations(file)
                .SelectMany(type => type.DescendantNodes().OfType<InvocationExpressionSyntax>())
                .Where(call =>
                    call.Expression is MemberAccessExpressionSyntax access
                    && access.Name.Identifier.ValueText is "GetProperties" or "GetFields" or "GetValue" or "Invoke"
                )
                .ToArray();
            Assert.IsEmpty(discovery, $"Runtime member discovery in {Path.GetFileName(file)}");
        }

        var types = declarations
            .Where(type =>
                type.Ancestors()
                    .OfType<BaseNamespaceDeclarationSyntax>()
                    .Any(ns => ns.Name.ToString().StartsWith("Musoq.Parser.Nodes", StringComparison.Ordinal))
            )
            .GroupBy(type => type.Identifier.ValueText)
            .ToDictionary(group => group.Key, group => group.First());
        var nodes = new HashSet<string> { "Node" };
        int count;
        do
        {
            count = nodes.Count;
            nodes.UnionWith(
                declarations.Where(type => nodes.Contains(BaseName(type))).Select(type => type.Identifier.ValueText)
            );
        } while (nodes.Count != count);
        var rules = structuralFiles
            .SelectMany(Declarations)
            .SelectMany(type => type.DescendantNodes().OfType<SwitchSectionSyntax>())
            .Where(section =>
                section.Labels.FirstOrDefault() is CasePatternSwitchLabelSyntax { Pattern: DeclarationPatternSyntax }
            )
            .ToDictionary(section =>
                (
                    (DeclarationPatternSyntax)((CasePatternSwitchLabelSyntax)section.Labels.Single()).Pattern
                ).Type.ToString()
            );
        var missing = new List<string>();
        foreach (
            var type in declarations.Where(type =>
                nodes.Contains(type.Identifier.ValueText) && !type.Modifiers.Any(SyntaxKind.AbstractKeyword)
            )
        )
        {
            var name = type.Identifier.ValueText;
            if (Leaves.Contains(name))
            {
                foreach (var member in StructuralMembers(type, nodes, types))
                    missing.Add($"{name}.{member} is a child on a declared leaf");
                continue;
            }

            var key = Inherited.Contains(name) ? BaseName(type) : name;
            if (!rules.TryGetValue(key, out var rule))
            {
                missing.Add($"{name} has no traversal rule or leaf classification");
                continue;
            }
            CheckMembers(type, rule, nodes, types, missing);
        }
        Assert.IsTrue(
            rules.Count > 0 && nodes.Count > rules.Count,
            "The source inventory must include derived parser nodes."
        );
        Assert.IsEmpty(missing, string.Join(Environment.NewLine, missing));
    }

    private static IEnumerable<TypeDeclarationSyntax> Declarations(string file) =>
        CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>();

    private static string BaseName(TypeDeclarationSyntax type) =>
        type.BaseList?.Types.FirstOrDefault()?.Type.ToString().Split('.').Last() ?? "";

    private static void CheckMembers(
        TypeDeclarationSyntax type,
        SwitchSectionSyntax rule,
        HashSet<string> nodes,
        Dictionary<string, TypeDeclarationSyntax> types,
        List<string> missing
    )
    {
        var reads = rule.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(member =>
                !member
                    .Ancestors()
                    .OfType<InvocationExpressionSyntax>()
                    .Any(call => call.Expression.ToString() == "nameof")
            )
            .Select(member => member.Name.Identifier.ValueText)
            .ToHashSet();
        foreach (var member in StructuralMembers(type, nodes, types))
        {
            var path = $"{type.Identifier.ValueText}.{member}";
            if (reads.Contains(member) == Aliases.Contains(path))
                missing.Add(path + " must be visited once through its canonical representation");
        }
    }

    private static IEnumerable<string> StructuralMembers(
        TypeDeclarationSyntax type,
        HashSet<string> nodes,
        Dictionary<string, TypeDeclarationSyntax> types,
        HashSet<string>? ancestors = null
    )
    {
        ancestors ??= [];
        if (!ancestors.Add(type.Identifier.ValueText))
            yield break;
        foreach (var (name, syntax) in Members(type))
        {
            foreach (var identifier in syntax.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            {
                var target = identifier.Identifier.ValueText;
                if (nodes.Contains(target))
                {
                    yield return name;
                    break;
                }
                if (!types.TryGetValue(target, out var container) || container == type)
                    continue;
                var nested = StructuralMembers(container, nodes, types, ancestors).ToArray();
                if (nested.Length == 0)
                    continue;
                yield return name;
                foreach (var child in nested)
                    yield return child;
            }
        }
        ancestors.Remove(type.Identifier.ValueText);
    }

    private static IEnumerable<(string Name, TypeSyntax Type)> Members(TypeDeclarationSyntax type)
    {
        foreach (
            var member in type.Members.Where(member =>
                member.Modifiers.Any(SyntaxKind.PublicKeyword) && !member.Modifiers.Any(SyntaxKind.StaticKeyword)
            )
        )
        {
            if (member is PropertyDeclarationSyntax property)
                yield return (property.Identifier.ValueText, property.Type);
            if (member is FieldDeclarationSyntax field)
                foreach (var variable in field.Declaration.Variables)
                    yield return (variable.Identifier.ValueText, field.Declaration.Type);
        }
        if (type is RecordDeclarationSyntax { ParameterList: { } parameters })
            foreach (var parameter in parameters.Parameters)
                yield return (parameter.Identifier.ValueText, parameter.Type!);
    }
}
