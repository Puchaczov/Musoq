using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Tokens;

namespace Musoq.Parser.Tests;

[TestClass]
public sealed class ParserTypeCompatibilityTests
{
    private readonly record struct Amount(int Value);

    private sealed class Indexers
    {
        public Amount this[string key] => new(key.Length);
        public int this[int row, int column] => row + column;
    }

    [TestMethod]
    public void NullArithmetic_ShouldLiftEveryBuiltInValueTypeAndLeaveOtherRepresentationsIntact()
    {
        AssertLift(typeof(int), typeof(int?));
        AssertLift(typeof(long), typeof(long?));
        AssertLift(typeof(byte), typeof(byte?));
        AssertLift(typeof(short), typeof(short?));
        AssertLift(typeof(sbyte), typeof(sbyte?));
        AssertLift(typeof(ushort), typeof(ushort?));
        AssertLift(typeof(uint), typeof(uint?));
        AssertLift(typeof(ulong), typeof(ulong?));
        AssertLift(typeof(float), typeof(float?));
        AssertLift(typeof(double), typeof(double?));
        AssertLift(typeof(bool), typeof(bool?));
        AssertLift(typeof(char), typeof(char?));
        AssertLift(typeof(decimal), typeof(decimal?));
        AssertLift(typeof(DateTime), typeof(DateTime?));
        AssertLift(typeof(DateTimeOffset), typeof(DateTimeOffset?));
        AssertLift(typeof(TimeSpan), typeof(TimeSpan?));
        AssertLift(typeof(Amount), typeof(Amount?));
        AssertLift(typeof(int?), typeof(int?));
        AssertLift(typeof(string), typeof(string));
        AssertLift(typeof(void), typeof(void));

        static void AssertLift(Type input, Type expected)
        {
            var value = new AccessColumnNode("Value", "a", input, default);
            Assert.AreEqual(expected, new AddNode(new NullNode(), value).ReturnType, input.Name);
        }
    }

    [TestMethod]
    public void KeyAccess_ShouldKeepUnboundAndBoundTypeInformationAcrossCopies()
    {
        var token = new KeyAccessToken("Map", "'zero'", new TextSpan(4, 11));
        Assert.IsNull(new AccessObjectKeyNode(token).ReturnType);
        var bound = new AccessObjectKeyNode(token, typeof(Indexers), "r")
        {
            DestinationKind = AccessObjectKeyNode.Destination.Variable,
        };
        bound.WithFullSpan(new TextSpan(0, 15));
        var copy = new AccessObjectKeyNode(bound);
        Assert.AreEqual(typeof(Amount?), copy.ReturnType);
        Assert.AreEqual(bound.Token.Key, copy.Token.Key);
        Assert.AreEqual(bound.TableAlias, copy.TableAlias);
        Assert.AreEqual(bound.DestinationKind, copy.DestinationKind);
        Assert.AreEqual(bound.Span, copy.Span);
        Assert.AreEqual(bound.FullSpan, copy.FullSpan);
        Assert.AreEqual(
            typeof(int?),
            new AccessObjectKeyNode(token, typeof(Dictionary<string, int?>), null).ReturnType
        );
        Assert.AreEqual(
            typeof(string),
            new AccessObjectKeyNode(token, typeof(Dictionary<string, string>), null).ReturnType
        );
        Assert.IsNull(new AccessObjectKeyNode(token, typeof(List<int>), null).ReturnType);
    }

    [TestMethod]
    public void NumericAccess_ShouldResolveOnlyAfterBinding()
    {
        var token = new NumericAccessToken("Items", "2", default);
        Assert.AreEqual(typeof(object), new AccessObjectArrayNode(token).ReturnType);
        Assert.AreEqual(typeof(char), new AccessObjectArrayNode(token, typeof(string)).ReturnType);
        Assert.AreEqual(typeof(Amount), new AccessObjectArrayNode(token, typeof(Amount[])).ReturnType);
        Assert.AreEqual(typeof(Amount), new AccessObjectArrayNode(token, typeof(List<Amount>)).ReturnType);
        Assert.AreEqual(typeof(Amount), new AccessObjectArrayNode(token, typeof(Indexers)).ReturnType);
    }

    [TestMethod]
    public void ArrayAndRepeat_ShouldRetainManagedProviderTypesAndNestedShape()
    {
        var array = new ArrayTypeNode(new CustomAnnotation(), new IntegerNode(2));
        var repeat = RepeatUntilTypeNode.EndOfInput(array, "Items");
        Assert.AreEqual(typeof(Amount[]), array.ReturnType);
        Assert.AreEqual(typeof(Amount[][]), repeat.ClrType);
        Assert.AreEqual(repeat.ReturnType, repeat.ClrType);
    }

    private sealed class CustomAnnotation : TypeAnnotationNode
    {
        public override Type ClrType => typeof(Amount);
        public override Type ReturnType => ClrType;
        public override bool IsFixedSize => true;
        public override int? FixedSizeBytes => 4;
        public override string Id => nameof(Amount);

        public override void Accept(IExpressionVisitor visitor) => throw new NotSupportedException();

        public override string ToString() => Id;
    }
}
