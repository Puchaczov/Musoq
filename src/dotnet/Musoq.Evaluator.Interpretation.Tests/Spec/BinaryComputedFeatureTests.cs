using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Spec;

/// <summary>
///     Feature tests for Binary Schema Computed Fields (Section 4.6 of specification).
///     Tests fields derived from expressions without consuming input.
/// </summary>
[TestClass]
public class BinaryComputedFeatureTests
{
    private static readonly ILoggerResolver LoggerResolver = new TestsLoggerResolver();
    private static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    #region Section 4.6: Chained Computed Fields

    /// <summary>
    ///     Tests computed field derived from another computed field.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_ChainedComputation_ShouldCalculate()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Base: int le,\n"
            + "                Step1: = Base * 2,\n"
            + "                Step2: = Step1 + 10\n"
            + "            };\n"
            + "            select d.Base, d.Step1, d.Step2 from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = new byte[] { 0x05, 0x00, 0x00, 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(5, table[0].ReadValue(0));
        Assert.AreEqual(10, table[0].ReadValue(1));
        Assert.AreEqual(20, table[0].ReadValue(2));
    }

    #endregion

    #region Section 4.6: Computed Fields in WHERE Clause

    /// <summary>
    ///     Tests filtering by computed field.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_InWhereClause_ShouldFilter()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Value: int le,\n"
            + "                Category: = Value / 10\n"
            + "            };\n"
            + "            select d.Value, d.Category from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d\n"
            + "            where d.Category = 2"
        );

        var data1 = new byte[] { 0x0F, 0x00, 0x00, 0x00 };
        var data2 = new byte[] { 0x19, 0x00, 0x00, 0x00 };
        var data3 = "#\u0000\u0000\u0000"u8.ToArray();
        var entities = new[]
        {
            new BinaryEntity { Name = "1.bin", Data = data1 },
            new BinaryEntity { Name = "2.bin", Data = data2 },
            new BinaryEntity { Name = "3.bin", Data = data3 },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(25, table[0].ReadValue(0));
        Assert.AreEqual(2, table[0].ReadValue(1));
    }

    #endregion

    #region Section 4.6: String Computed Fields

    /// <summary>
    ///     Tests computed field producing string description.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_StringExpression_ShouldWork()
    {
        var query = (
            "\n"
            + "            binary Header { \n"
            + "                Version: byte,\n"
            + "                VersionLabel: = 'v' + ToString(Version)\n"
            + "            };\n"
            + "            select h.Version, h.VersionLabel from #test.bytes() b\n"
            + "            cross apply Interpret<Header>(b.Content) h"
        );

        var data = new byte[] { 0x02 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)2, table[0].ReadValue(0));
        Assert.AreEqual("v2", table[0].ReadValue(1));
    }

    #endregion

    #region Section 4.6: Computed Fields with Aggregate-Like Functions

    /// <summary>
    ///     Tests computed field with conditional expression.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_ConditionalExpression_ShouldWork()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Value: int le,\n"
            + "                IsPositive: = Value > 0\n"
            + "            };\n"
            + "            select d.Value, d.IsPositive from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = "\n\u0000\u0000\u0000"u8.ToArray();
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(10, table[0].ReadValue(0));
        Assert.IsTrue((bool?)table[0].ReadValue(1));
    }

    #endregion

    #region Section 4.6: Basic Computed Fields

    /// <summary>
    ///     Tests computed field from constant.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_Constant_ShouldReturnValue()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Value: int le,\n"
            + "                Constant: = 42\n"
            + "            };\n"
            + "            select d.Value, d.Constant from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = new byte[] { 0x01, 0x00, 0x00, 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(1, table[0].ReadValue(0));
        Assert.AreEqual(42, table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests computed field derived from another field.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_FromField_ShouldCalculate()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                Value: int le,\n"
            + "                Doubled: = Value * 2\n"
            + "            };\n"
            + "            select d.Value, d.Doubled from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = "\n\u0000\u0000\u0000"u8.ToArray();
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(10, table[0].ReadValue(0));
        Assert.AreEqual(20, table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests computed field with multiple input fields.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_FromMultipleFields_ShouldCalculate()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                A: int le,\n"
            + "                B: int le,\n"
            + "                Sum: = A + B,\n"
            + "                Product: = A * B\n"
            + "            };\n"
            + "            select d.A, d.B, d.Sum, d.Product from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = new byte[] { 0x05, 0x00, 0x00, 0x00, 0x03, 0x00, 0x00, 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(5, table[0].ReadValue(0));
        Assert.AreEqual(3, table[0].ReadValue(1));
        Assert.AreEqual(8, table[0].ReadValue(2));
        Assert.AreEqual(15, table[0].ReadValue(3));
    }

    #endregion

    #region Section 4.6: Computed Fields No Input Consumption

    /// <summary>
    ///     Tests that computed fields don't consume input bytes.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_ShouldNotConsumeInput()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                First: int le,\n"
            + "                Computed: = First * 10,\n"
            + "                Second: int le\n"
            + "            };\n"
            + "            select d.First, d.Computed, d.Second from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = new byte[] { 0x01, 0x00, 0x00, 0x00, 0x02, 0x00, 0x00, 0x00 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual(1, table[0].ReadValue(0));
        Assert.AreEqual(10, table[0].ReadValue(1));
        Assert.AreEqual(2, table[0].ReadValue(2));
    }

    /// <summary>
    ///     Tests multiple computed fields interspersed with regular fields.
    /// </summary>
    [TestMethod]
    public void Binary_ComputedField_InterspersedWithRegular_ShouldWork()
    {
        var query = (
            "\n"
            + "            binary Data { \n"
            + "                A: byte,\n"
            + "                ComputedA: = A * 2,\n"
            + "                B: byte,\n"
            + "                ComputedB: = B * 3,\n"
            + "                Sum: = ComputedA + ComputedB\n"
            + "            };\n"
            + "            select d.A, d.ComputedA, d.B, d.ComputedB, d.Sum from #test.bytes() b\n"
            + "            cross apply Interpret<Data>(b.Content) d"
        );

        var data = new byte[] { 0x04, 0x05 };
        var entities = new[]
        {
            new BinaryEntity { Name = "test.bin", Data = data },
        };
        var schemaProvider = new BinarySchemaProvider(
            new Dictionary<string, IEnumerable<BinaryEntity>> { { "#test", entities } }
        );

        var vm = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            LoggerResolver,
            TestCompilationOptions
        );
        var table = vm.RunTable(CancellationToken.None);

        Assert.AreEqual(1, table.Count);
        Assert.AreEqual((byte)4, table[0].ReadValue(0));
        Assert.AreEqual(8, table[0].ReadValue(1));
        Assert.AreEqual((byte)5, table[0].ReadValue(2));
        Assert.AreEqual(15, table[0].ReadValue(3));
        Assert.AreEqual(23, table[0].ReadValue(4));
    }

    #endregion
}
