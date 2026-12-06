using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Lexing;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Tokens;

namespace Musoq.Parser.Tests;

[TestClass]
public sealed class SqlRenderingRoundTripTests
{
    [TestMethod]
    public void NodeDispatchUsesSqlThroughObjectAndFormattingApis()
    {
        Node expression = new AddNode(new IntegerNode(2), new IntegerNode(3));

        Assert.AreEqual("2 + 3", expression.ToString());
        Assert.AreEqual("2 + 3", ((object)expression).ToString());
        Assert.AreEqual("2 + 3", $"{expression}");
        Assert.AreEqual("2 + 3, 2 + 3", string.Join<Node>(", ", [expression, expression]));
    }

    [TestMethod]
    [DataRow("raw", SubstreamMode.Raw)]
    [DataRow("as Item exact", SubstreamMode.Exact)]
    [DataRow("as { Code: byte } lax", SubstreamMode.Lax)]
    public void SubstreamKeepsSizeExpressionModeAndTarget(string target, SubstreamMode mode)
    {
        var original = Parse(
            $"binary Item {{ Code: byte }}; binary Frame {{ Size: byte, Body: substream[Size + 1] {target} }};"
        );

        var reparsed = Parse(original.ToString());

        var body = BinaryField<SubstreamTypeNode>(reparsed, statementIndex: 1);
        var size = Assert.IsInstanceOfType<AddNode>(body.SizeExpression);
        Assert.AreEqual("Size", Assert.IsInstanceOfType<IdentifierNode>(size.Left).Name);
        Assert.AreEqual(1, Assert.IsInstanceOfType<IntegerNode>(size.Right).ObjValue);
        Assert.AreEqual(mode, body.Mode);
        Assert.AreEqual(BinaryField<SubstreamTypeNode>(original, statementIndex: 1).Target?.Id, body.Target?.Id);
    }

    [TestMethod]
    public void BinarySwitchKeepsNamedAndPrimitiveBranchTypes()
    {
        const string query =
            "binary Item { Code: byte }; binary Frame { Kind: byte, "
            + "Body: switch Kind { 1 => Value: Item, _ => Unknown: byte[1] } };";

        var branch = BinaryField<BinarySwitchTypeNode>(Parse(Parse(query).ToString()), statementIndex: 1);

        Assert.HasCount(2, branch.Cases);
        var named = branch.Cases[0];
        Assert.AreEqual(1, Assert.IsInstanceOfType<IntegerNode>(named.CaseValue).ObjValue);
        Assert.AreEqual("Value", named.BranchAlias);
        Assert.AreEqual("Item", Assert.IsInstanceOfType<SchemaReferenceTypeNode>(named.BranchType).ToString());
        Assert.IsTrue(branch.Cases[1].IsDefault);
        Assert.AreEqual("Unknown", branch.Cases[1].BranchAlias);
        Assert.AreEqual("byte[1]", branch.Cases[1].BranchType.ToString());
    }

    [TestMethod]
    [DataRow("desc query (select 7 as Value from system.dual())")]
    [DataRow("select d.Value from (select 7 as Value from system.dual()) d")]
    [DataRow("select d.Value from system.range(1, 2) a cross apply (select a.Value from system.dual()) d")]
    [DataRow("param(n: int = 7) let x: int = 3; select $n, $x from system.dual()")]
    public void NestedQueryAndDeclarationFormsKeepTheirStructure(string query)
    {
        var original = Parse(query);

        var rendered = original.ToString();

        Assert.DoesNotContain("Musoq.Parser.Nodes.", rendered);
        Assert.AreEqual(original.Id, Parse(rendered).Id);
    }

    public static IEnumerable<object[]> QuantifiedComparisons() =>
        from comparison in new[]
        {
            ("=", TokenType.Equality),
            ("<>", TokenType.Diff),
            ("<", TokenType.Less),
            ("<=", TokenType.LessEqual),
            (">", TokenType.Greater),
            (">=", TokenType.GreaterEqual),
        }
        from quantifier in new[] { ("any", TokenType.Any), ("some", TokenType.Some), ("all", TokenType.All) }
        select new object[] { comparison.Item1, comparison.Item2, quantifier.Item1, quantifier.Item2 };

    [TestMethod]
    [DynamicData(nameof(QuantifiedComparisons))]
    public void QuantifiedSubqueryKeepsComparisonAndGrouping(
        string comparison,
        TokenType comparisonType,
        string quantifier,
        TokenType quantifierType
    )
    {
        var original = Parse(
            $"select 1 from system.dual() where (1 + 2) * 3 {comparison} {quantifier} (select 7 from system.dual())"
        );

        var predicate = Assert.IsInstanceOfType<QuantifiedSubqueryNode>(
            Query(Parse(original.ToString())).Where!.Expression
        );

        Assert.AreEqual(comparisonType, predicate.Comparison);
        Assert.AreEqual(quantifierType, predicate.Quantifier);
        var product = Assert.IsInstanceOfType<StarNode>(predicate.Left);
        Assert.IsInstanceOfType<AddNode>(product.Left);
        var nested = UnwrapQuery(predicate.Subquery);
        Assert.AreEqual(7, Assert.IsInstanceOfType<IntegerNode>(nested.Select.Fields[0].Expression).ObjValue);
    }

    [TestMethod]
    [DataRow(@"r'\u0041%'", @"\u0041%")]
    [DataRow(@"'don\u0027t%'", "don't%")]
    public void StarPatternRoundTripKeepsTheDecodedValue(string literal, string expected)
    {
        var row = Query(Parse(Parse($"select * not like {literal} from values {{ (A: 1) }} v").ToString()));

        var star = Assert.IsInstanceOfType<AllColumnsNode>(row.Select.Fields[0].Expression);
        Assert.IsTrue(star.IsNotLike);
        Assert.AreEqual(expected, star.LikePattern);
    }

    [TestMethod]
    public void StarModifiersKeepDecodedNamesAndReplacementOperand()
    {
        const string query =
            "select v.* exclude ([Ignored field]) replace ((1 + 2) * 3 as [A field]) "
            + "rename (v.[A field] as [New field]) from values { ([A field]: 1, [Ignored field]: 2) } v";
        var result = Query(Parse(Parse(query).ToString()));

        var star = Assert.IsInstanceOfType<AllColumnsNode>(result.Select.Fields[0].Expression);
        CollectionAssert.AreEqual(new[] { "Ignored field" }, star.ExcludeColumns);
        var replacement = star.ReplaceItems!.Single();
        Assert.AreEqual("A field", replacement.ColumnName);
        Assert.IsInstanceOfType<AddNode>(Assert.IsInstanceOfType<StarNode>(replacement.Expression).Left);
        Assert.AreEqual(new StarRenameItemNode("v.A field", "New field"), star.RenameItems!.Single());
        var values = Assert.IsInstanceOfType<ValuesFromNode>(
            Assert.IsInstanceOfType<ExpressionFromNode>(result.From).Expression
        );
        Assert.AreEqual("A field", values.Rows[0].Fields[0].Name);
    }

    [TestMethod]
    public void ReplacementExpressionContributesToStarIdentity()
    {
        var first = Parse("select * replace (1 as A) from values { (A: 3) } v");
        var second = Parse("select * replace (2 as A) from values { (A: 3) } v");

        Assert.AreNotEqual(first.Id, second.Id);
    }

    [TestMethod]
    public void UnpivotKeepsSourceLabelsKeepFieldsAndPaging()
    {
        const string query =
            "unpivot values { (A: 1, B: 2) } v on [Label column] in (v.A + 1 as [First label]) "
            + "using [Value column] keep v.B as [Kept column] order by [Label column] skip 1 take 2";

        var result = Query(Parse(Parse(query).ToString()));

        var source = Assert.IsInstanceOfType<ExpressionFromNode>(result.From);
        var unpivot = Assert.IsInstanceOfType<UnpivotFromNode>(source.Expression);
        Assert.IsInstanceOfType<ValuesFromNode>(Assert.IsInstanceOfType<ExpressionFromNode>(unpivot.Source).Expression);
        Assert.AreEqual("Label column", unpivot.NameColumn);
        Assert.AreEqual("Value column", unpivot.ValueColumn);
        Assert.AreEqual("First label", unpivot.Entries.Single().NameValue);
        Assert.IsInstanceOfType<AddNode>(unpivot.Entries.Single().Expression);
        Assert.AreEqual("Kept column", unpivot.KeepFields.Single().FieldName);
        Assert.IsNotNull(result.OrderBy);
        Assert.AreEqual(
            "Label column",
            Assert.IsInstanceOfType<IdentifierNode>(result.OrderBy.Fields.Single().Expression).Name
        );
        Assert.AreEqual(1L, result.Skip!.Value);
        Assert.AreEqual(2L, result.Take!.Value);
    }

    [TestMethod]
    public void QueryWithUnpivotAndAnOuterFilterRendersTheFilterOutsideUnpivot()
    {
        var unpivot = Query(Parse("unpivot values { (A: 1) } v on Label in (v.A as A) using Value"));
        var outer = Query(Parse("select Label from system.dual() where Value = 1"));
        var rewritten = new QueryNode(outer.Select, unpivot.From, outer.Where, null, null, null, null);

        var result = Query(Parse(rewritten.ToString()));

        Assert.AreEqual(outer.Select.Id, result.Select.Id);
        Assert.AreEqual(outer.Where!.Id, result.Where!.Id);
        var source = Assert.IsInstanceOfType<ExpressionFromNode>(result.From);
        var derived = Assert.IsInstanceOfType<DerivedTableFromNode>(source.Expression);
        Assert.AreEqual(unpivot.Id, UnwrapQuery(derived.Query).Id);
    }

    [TestMethod]
    public void CteRoundTripKeepsTheUnpivotDefinition()
    {
        const string query =
            "with u as (unpivot values { (A: 7) } v on Label in (v.A as A) using Value) select Value from u";

        var reparsed = Statement(Parse(Parse(query).ToString()), 0);

        var cte = Assert.IsInstanceOfType<CteExpressionNode>(reparsed);
        var definition = cte.InnerExpression.Single();
        Assert.AreEqual("u", definition.Name);
        var source = Assert.IsInstanceOfType<ExpressionFromNode>(UnwrapQuery(definition.Value).From);
        var unpivot = Assert.IsInstanceOfType<UnpivotFromNode>(source.Expression);
        Assert.AreEqual("A", unpivot.Entries.Single().NameValue);
    }

    [TestMethod]
    public void RecordLiteralKeepsASpacedFieldName()
    {
        const string query = "let item = ([File name]: 7); select 1 from system.dual()";

        var statement = Statement(Parse(Parse(query).ToString()), 0);

        var declaration = Assert.IsInstanceOfType<ScriptVariableDeclarationNode>(statement);
        var field = Assert.IsInstanceOfType<RecordLiteralNode>(declaration.Initializer).Fields.Single();
        Assert.AreEqual("File name", field.Name);
        Assert.AreEqual(7, Assert.IsInstanceOfType<IntegerNode>(field.Expression).ObjValue);
    }

    private static T BinaryField<T>(RootNode root, int statementIndex)
        where T : TypeAnnotationNode
    {
        var schema = Assert.IsInstanceOfType<BinarySchemaNode>(Statement(root, statementIndex));
        var field = Assert.IsInstanceOfType<FieldDefinitionNode>(schema.Fields[1]);
        return Assert.IsInstanceOfType<T>(field.TypeAnnotation);
    }

    private static QueryNode Query(RootNode root) => UnwrapQuery(Statement(root, 0));

    private static QueryNode UnwrapQuery(Node node) =>
        node is SingleSetNode set ? set.Query : Assert.IsInstanceOfType<QueryNode>(node);

    private static Node Statement(RootNode root, int index) =>
        Assert.IsInstanceOfType<StatementsArrayNode>(root.Expression).Statements[index].Node;

    private static RootNode Parse(string query)
    {
        var lexer = new Lexer(query, true);
        var root = new Parser(lexer).ComposeAll();
        ParserContractAssertions.AssertCompleteScript(root, lexer);
        return root;
    }
}
