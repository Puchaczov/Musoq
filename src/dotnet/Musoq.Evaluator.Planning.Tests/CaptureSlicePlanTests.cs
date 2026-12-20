using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class CaptureSlicePlanTests
{
    [TestMethod]
    [DataRow(@"(?<A>[^|]*)\|(?<B>.*)", '|')]
    [DataRow(@"(?<A>\w+):(?<B>[0-9]+)", ':')]
    [DataRow(@"(?<A>[A-Za-z0-9_]*)\.(?<B>\d+)", '.')]
    public void RequiredGroupsFollowPatternOrder(string pattern, char separator)
    {
        var plan = Plan(pattern);
        Assert.IsNotNull(plan);
        Assert.HasCount(2, plan.Groups);
        Assert.AreEqual(new CaptureSlice("A", separator, false), plan.Groups[0]);
        Assert.AreEqual(new CaptureSlice("B", null, true), plan.Groups[1]);
    }

    [TestMethod]
    [DataRow(@"(?<A>.*):(?<B>.+)")]
    [DataRow(@"(?<A>[a-z:]+):(?<B>.+)")]
    [DataRow(@"(?<A>[a-z]+)?:(?<B>.+)")]
    [DataRow(@"(?<A>[a-z])+:(?<B>.+)")]
    [DataRow(@"(?<A>[a-z]+):(?<B>.+)?")]
    [DataRow(@"(?<A>[a-z]+):(?<A>\d+)")]
    [DataRow(@"(?<A>(?:ab)+):(?<B>.+)")]
    [DataRow(@"(?<A>\w+).(?<B>.+)")]
    [DataRow(@"(?<A>\w+):(?<B>\k<A>)")]
    [DataRow(@"(?<A>\w+):(?<B>.+)$")]
    [DataRow(@"(?<A>\w+):(?<B>.+)|other")]
    [DataRow(@"(?<A>[a-z]+):(?<B>.+):")]
    [DataRow(@"(?<A>\w+):(?<C>.+)")]
    public void AmbiguousOrUnrecognizedGrammarKeepsMatch(string pattern) => Assert.IsNull(Plan(pattern));

    [TestMethod]
    public void ValueModifiersKeepMatch()
    {
        Assert.IsNull(Plan(@"(?<A>\w+):(?<B>.+)", TextFieldModifier.Upper));
    }

    private static CaptureSlicePlan? Plan(string pattern, TextFieldModifier modifiers = TextFieldModifier.None) =>
        CaptureSlicePlan.TryCreate(
            new TextFieldDefinitionNode(
                "Fields",
                TextFieldType.Pattern,
                pattern,
                modifiers: modifiers,
                captureGroups: ["B", "A"]
            ),
            new Dictionary<string, InterpretationFieldDemand> { ["Fields.A"] = InterpretationFieldDemand.Discard }
        );
}
