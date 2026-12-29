using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class ScriptParameterBinderTests
{
    [TestMethod]
    public void GetRequired_WhenValueExists_ShouldReturnTypedValue()
    {
        var parameters = Capture(slots =>
        {
            slots.Set("author", "Ada");
        });

        var value = ScriptParameterBinder.GetRequired<string>(parameters, "author");

        Assert.AreEqual("Ada", value);
    }

    [TestMethod]
    public void GetRequired_WhenSnapshotIsCaptured_ShouldReturnTypedValue()
    {
        var parameters = Capture(slots => slots.Set("author", "Ada"));
        Assert.AreEqual("Ada", ScriptParameterBinder.GetRequired<string>(parameters, "author"));
    }

    [TestMethod]
    public void GetRequired_WhenValueIsMissing_ShouldThrow()
    {
        var parameters = Capture(static _ => { });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetRequired<string>(parameters, "author")
        );
        Assert.AreEqual(DiagnosticCode.MQ7003_RequiredScriptParameterMissing, ex.Code);
        StringAssert.Contains(ex.Message, "author");
    }

    [TestMethod]
    public void GetOptional_WhenValueIsMissing_ShouldReturnDefault()
    {
        var parameters = Capture(static _ => { });

        var value = ScriptParameterBinder.GetOptional(parameters, "limit", 100);

        Assert.AreEqual(100, value);
    }

    [TestMethod]
    public void GetOptional_WhenValueExists_ShouldReturnTypedValue()
    {
        var parameters = Capture(slots =>
        {
            slots.Set("limit", 25);
        });

        var value = ScriptParameterBinder.GetOptional(parameters, "limit", 100);

        Assert.AreEqual(25, value);
    }

    [TestMethod]
    public void GetRequired_WhenValueTypeValueIsNull_ShouldThrow()
    {
        var parameters = Capture(slots =>
        {
            slots.Set<int?>("limit", null);
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetRequired<int>(parameters, "limit")
        );
        Assert.AreEqual(DiagnosticCode.MQ7005_ScriptParameterNullNotAllowed, ex.Code);
        StringAssert.Contains(ex.Message, "limit");
    }

    [TestMethod]
    public void GetRequired_WhenReferenceTypeValueIsNull_ShouldReturnNull()
    {
        var parameters = Capture(slots =>
        {
            slots.Set<string?>("author", null);
        });

        var value = ScriptParameterBinder.GetRequired<string>(parameters, "author");

        Assert.IsNull(value);
    }

    [TestMethod]
    public void GetOptional_WhenNullableValueTypeValueIsNull_ShouldReturnNull()
    {
        var parameters = Capture(slots =>
        {
            slots.Set<int?>("limit", null);
        });

        var value = ScriptParameterBinder.GetOptional<int?>(parameters, "limit", 100);

        Assert.IsNull(value);
    }

    [TestMethod]
    public void GetRequired_WhenValueHasDifferentType_ShouldThrow()
    {
        var parameters = Capture(slots =>
        {
            slots.Set("limit", "100");
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetRequired<int>(parameters, "limit")
        );
        Assert.AreEqual(DiagnosticCode.MQ7004_ScriptParameterTypeMismatch, ex.Code);
        StringAssert.Contains(ex.Message, "limit");
    }

    [TestMethod]
    public void GetRequiredCollection_WhenValueIsArray_ShouldReturnReadOnlyList()
    {
        var values = new[] { 1, 2, 3 };
        var parameters = Capture(slots =>
        {
            slots.SetCollection("ids", values);
        });

        var result = ScriptParameterBinder.GetRequiredCollection<int>(parameters, "ids");

        Assert.AreNotSame(values, result);
        CollectionAssert.AreEqual(values.ToArray(), result.ToArray());
    }

    [TestMethod]
    public void GetRequiredCollection_WhenValueIsList_ShouldReturnReadOnlyList()
    {
        var values = new List<int> { 1, 2, 3 };
        var parameters = Capture(slots =>
        {
            slots.SetCollection("ids", values);
        });

        var result = ScriptParameterBinder.GetRequiredCollection<int>(parameters, "ids");

        Assert.AreNotSame(values, result);
        CollectionAssert.AreEqual(values.ToArray(), result.ToArray());
    }

    [TestMethod]
    public void GetRequiredCollection_WhenValueIsReadOnlyList_ShouldReturnTypedValue()
    {
        IReadOnlyList<int> values = Array.AsReadOnly(new[] { 1, 2, 3 });
        var parameters = Capture(slots =>
        {
            slots.SetCollection("ids", values);
        });

        var result = ScriptParameterBinder.GetRequiredCollection<int>(parameters, "ids");

        Assert.AreNotSame(values, result);
        CollectionAssert.AreEqual(values.ToArray(), result.ToArray());
    }

    [TestMethod]
    public void GetRequiredCollection_WhenValueIsNull_ShouldThrow()
    {
        var parameters = Capture(slots =>
        {
            slots.SetCollection<int>("ids", null);
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetRequiredCollection<int>(parameters, "ids")
        );
        Assert.AreEqual(DiagnosticCode.MQ7005_ScriptParameterNullNotAllowed, ex.Code);
        StringAssert.Contains(ex.Message, "ids");
    }

    [TestMethod]
    public void GetRequiredCollection_WhenValueHasDifferentElementType_ShouldThrow()
    {
        var parameters = Capture(slots =>
        {
            slots.SetCollection("ids", new[] { "1", "2" });
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetRequiredCollection<int>(parameters, "ids")
        );
        Assert.AreEqual(DiagnosticCode.MQ7004_ScriptParameterTypeMismatch, ex.Code);
        StringAssert.Contains(ex.Message, "ids");
    }

    [TestMethod]
    public void GetOptional_WhenValueHasDifferentType_ShouldThrowDiagnosticException()
    {
        var parameters = Capture(slots =>
        {
            slots.Set("limit", "100");
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.GetOptional(parameters, "limit", 100)
        );
        Assert.AreEqual(DiagnosticCode.MQ7004_ScriptParameterTypeMismatch, ex.Code);
        StringAssert.Contains(ex.Message, "int");
    }

    [TestMethod]
    public void ValidateNoUnknownParameters_WhenParameterIsNotDeclared_ShouldThrowDiagnosticException()
    {
        var parameters = Capture(slots =>
        {
            slots.Set("limit", 100);
            slots.Set("extra", "value");
        });

        var ex = Assert.Throws<ScriptParameterBindingException>(() =>
            ScriptParameterBinder.ValidateNoUnknownParameters(parameters, ["limit"])
        );

        Assert.AreEqual(DiagnosticCode.MQ7006_UnknownScriptParameter, ex.Code);
        Assert.AreEqual("Script parameter 'extra' was provided but is not declared.", ex.Message);
    }

    [TestMethod]
    public void IntegerMembership_RemainsIsolatedAcrossMutationAndRebinding()
    {
        var source = Enumerable.Repeat(-7, 128).ToArray();
        source[127] = int.MinValue;
        var parameters = new TypedParameterValues();
        parameters.SetCollection("ids", source);
        var first = ScriptParameterBinder.GetRequiredCollection<int>(
            ExecutionState.Capture(parameters.Capture()),
            "ids"
        );
        source[127] = int.MaxValue;
        parameters.SetCollection("ids", new[] { int.MaxValue });
        var second = ScriptParameterBinder.GetRequiredCollection<int>(
            ExecutionState.Capture(parameters.Capture()),
            "ids"
        );

        Parallel.For(
            0,
            256,
            i =>
            {
                var key = i % 2 == 0 ? int.MinValue : int.MaxValue;
                Assert.AreEqual(i % 2 == 0, EvaluationHelper.CollectionParameterContains(key, first));
                Assert.AreEqual(i % 2 == 0, EvaluationHelper.CollectionParameterNotContains(key, second));
            }
        );
        Assert.IsTrue(EvaluationHelper.CollectionParameterContains(-7, first));
        Assert.IsFalse(EvaluationHelper.CollectionParameterNotContains(-7, first));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(7)]
    [DataRow(33)]
    [DataRow(129)]
    public void IntegerMembership_HandlesEveryPositionAndMissingKeys(int count)
    {
        var keys = Enumerable.Range(0, count).Select(i => i * 13 - 71).ToArray();
        var captured = ScriptParameterBinder.GetRequiredCollection<int>(
            Capture(slots => slots.SetCollection("ids", keys)),
            "ids"
        );

        foreach (var key in keys.Append(int.MinValue).Append(int.MaxValue))
        {
            var expected = Array.IndexOf(keys, key) >= 0;
            Assert.AreEqual(expected, EvaluationHelper.CollectionParameterContains(key, captured));
            Assert.AreEqual(!expected, EvaluationHelper.CollectionParameterNotContains(key, captured));
        }
    }

    [TestMethod]
    public void UnsignedIntegerCollection_PreservesItsDeclaredType()
    {
        var captured = ScriptParameterBinder.GetRequiredCollection<uint>(
            Capture(slots => slots.SetCollection<uint>("ids", [0u, uint.MaxValue])),
            "ids"
        );
        Assert.IsTrue(EvaluationHelper.CollectionParameterContains(uint.MaxValue, captured));
        Assert.IsTrue(EvaluationHelper.CollectionParameterNotContains(1u, captured));
    }

    [TestMethod]
    public void NullableIntegerMembership_PreservesUnknownForNegation()
    {
        var values = ScriptParameterBinder.GetRequiredCollection<int?>(
            Capture(slots => slots.SetCollection<int?>("ids", [7, null])),
            "ids"
        );
        Assert.IsTrue(EvaluationHelper.CollectionParameterContains<int?>(7, values));
        Assert.IsFalse(EvaluationHelper.CollectionParameterContains<int?>(8, values));
        Assert.IsFalse(EvaluationHelper.CollectionParameterNotContains<int?>(8, values));
        Assert.IsFalse(EvaluationHelper.CollectionParameterNotContains<int?>(null, values));
    }

    [TestMethod]
    public void CapturedStringMembership_PreservesSnapshotOrderAndThreeValuedEquality()
    {
        var input = Enumerable.Repeat<string?>("first", 128).ToArray();
        input[1] = null;
        input[^1] = "second";
        var expected = input.ToArray();
        var captured = ScriptParameterBinder.GetRequiredCollection<string?>(
            Capture(slots => slots.SetCollection("names", input)),
            "names"
        );
        input[0] = "changed";
        input[1] = "also changed";

        CollectionAssert.AreEqual(expected, captured.ToArray());
        Assert.IsTrue(EvaluationHelper.CollectionParameterMembership("first", captured));
        Assert.IsTrue(EvaluationHelper.CollectionParameterMembership("second", captured));
        Assert.IsNull(EvaluationHelper.CollectionParameterMembership("FIRST", captured));
        Assert.IsNull(EvaluationHelper.CollectionParameterMembership("changed", captured));
        Assert.IsNull(EvaluationHelper.CollectionParameterMembership(null, captured));
    }

    [TestMethod]
    public void CapturedStringMembership_WithoutNullsAndWithEmptyInput_ShouldDistinguishMisses()
    {
        var captured = ScriptParameterBinder.GetRequiredCollection<string?>(
            Capture(slots => slots.SetCollection<string?>("names", ["first"])),
            "names"
        );
        var empty = ScriptParameterBinder.GetRequiredCollection<string?>(
            Capture(slots => slots.SetCollection<string?>("names", [])),
            "names"
        );

        Assert.IsTrue(EvaluationHelper.CollectionParameterNotContains("missing", captured));
        Assert.IsFalse(EvaluationHelper.CollectionParameterMembership<string?>(null, empty));
    }

    [TestMethod]
    public void RepeatedLargeIntegerProbesPreserveDuplicatesAndSnapshotOwnership()
    {
        var keys = Enumerable.Range(0, 10000).Select(i => i / 2).ToArray();
        var values = new TypedParameterValues();
        values.SetCollection("keys", keys);
        var captured = values.Capture().GetRequiredCollection<int>("keys");
        Array.Fill(keys, -1);
        values.SetCollection<int>("keys", [-1]);
        Parallel.For(
            0,
            4096,
            i =>
            {
                var key = i % 2 == 0 ? 4999 : -1;
                Assert.AreEqual(i % 2 == 0, EvaluationHelper.CollectionParameterContains(key, captured));
                Assert.AreEqual(i % 2 != 0, EvaluationHelper.CollectionParameterNotContains(key, captured));
            }
        );
        Assert.AreEqual(10000, captured.Count);
        Assert.AreEqual(4999, captured[^2]);
        Assert.AreEqual(4999, captured[^1]);
        Assert.IsTrue(
            EvaluationHelper.CollectionParameterContains(-1, values.Capture().GetRequiredCollection<int>("keys"))
        );
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RepeatedLargeStringProbesPreserveOrdinalComparisonAndUnknown(bool includeNull)
    {
        var keys = Enumerable.Repeat<string?>("x", 10000).ToArray();
        if (includeNull)
            keys[0] = null;
        keys[^1] = "last";
        var snapshot = Capture(slots => slots.SetCollection("keys", keys));
        var captured = ScriptParameterBinder.GetRequiredCollection<string?>(snapshot, "keys");
        for (var i = 0; i < 128; i++)
        {
            Assert.IsTrue(EvaluationHelper.CollectionParameterContains("last", captured));
            Assert.AreEqual(
                includeNull ? null : (bool?)false,
                EvaluationHelper.CollectionParameterMembership("LAST", captured)
            );
            Assert.AreEqual(!includeNull, EvaluationHelper.CollectionParameterNotContains("LAST", captured));
            Assert.IsNull(EvaluationHelper.CollectionParameterMembership(null, captured));
        }
        CollectionAssert.AreEqual(keys, captured.ToArray());
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(17)]
    [DataRow(128)]
    [DataRow(513)]
    public void IntegralMembershipUsesExactCapturedValuesAcrossVectorBoundaries(int length)
    {
        CheckCapturedKeys(length, long.MinValue, long.MaxValue);
        CheckCapturedKeys(length, 0UL, ulong.MaxValue);
        CheckCapturedKeys(length, 0U, uint.MaxValue);
        CheckCapturedKeys(length, short.MinValue, short.MaxValue);
        CheckCapturedKeys(length, ushort.MinValue, ushort.MaxValue);
        CheckCapturedKeys(length, byte.MinValue, byte.MaxValue);
        CheckCapturedKeys(length, sbyte.MinValue, sbyte.MaxValue);
    }

    private static void CheckCapturedKeys<T>(int length, T first, T last)
        where T : struct
    {
        var keys = Enumerable.Repeat(first, length).Append(last).ToArray();
        var values = new TypedParameterValues();
        values.SetCollection("keys", keys);
        var captured = values.Capture().GetRequiredCollection<T>("keys");
        keys[^1] = first;
        values.SetCollection<T>("keys", []);
        Assert.IsTrue(EvaluationHelper.CollectionParameterContains(last, captured));
        Assert.AreEqual(length != 0, EvaluationHelper.CollectionParameterContains(first, captured));
        Assert.IsFalse(
            EvaluationHelper.CollectionParameterContains(last, values.Capture().GetRequiredCollection<T>("keys"))
        );
    }

    private static ExecutionState Capture(Action<TypedParameterValues> configure)
    {
        var slots = new TypedParameterValues();
        configure(slots);
        return ExecutionState.Capture(slots.Capture());
    }
}
