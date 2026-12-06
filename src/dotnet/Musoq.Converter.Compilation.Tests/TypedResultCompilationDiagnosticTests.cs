using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class TypedResultCompilationDiagnosticTests
{
    private const string Query = "select 1 as Value from #system.dual()";

    [TestMethod]
    public void TypedOutputWithPrivateSetter_IdentifiesTheUnwritableMember()
    {
        var exception = Assert.Throws<Exception>(() =>
            InstanceCreator.CompileForTypedExecution<PrivateSetterResult>(
                Query,
                nameof(TypedOutputWithPrivateSetter_IdentifiesTheUnwritableMember),
                new SystemSchemaProvider(),
                new TestsLoggerResolver()
            )
        );

        Assert.AreEqual(typeof(InvalidOperationException), exception.GetType(), exception.Message);
        Assert.Contains("public writable member 'Value'", exception.Message);
        Assert.Contains(nameof(PrivateSetterResult), exception.Message);
    }

    [TestMethod]
    public void TypedOutputWithPublicSetter_Compiles()
    {
        var compiled = InstanceCreator.CompileForTypedExecution<WritableResult>(
            Query,
            nameof(TypedOutputWithPublicSetter_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
        Assert.IsNotNull(compiled);
    }

    [TestMethod]
    public void InaccessibleTypedOutput_IdentifiesTheResultType()
    {
        var exception = Assert.Throws<Exception>(() =>
            InstanceCreator.CompileForTypedExecution<HiddenResult>(
                Query,
                nameof(InaccessibleTypedOutput_IdentifiesTheResultType),
                new SystemSchemaProvider(),
                new TestsLoggerResolver()
            )
        );

        Assert.AreEqual(typeof(InvalidOperationException), exception.GetType(), exception.Message);
        Assert.Contains(nameof(HiddenResult), exception.Message);
        Assert.Contains("must be public", exception.Message);
    }

    [TestMethod]
    public void AbstractTypedOutput_IdentifiesTheResultType()
    {
        var exception = Assert.Throws<Exception>(() =>
            InstanceCreator.CompileForTypedExecution<AbstractResult>(
                Query,
                nameof(AbstractTypedOutput_IdentifiesTheResultType),
                new SystemSchemaProvider(),
                new TestsLoggerResolver()
            )
        );

        Assert.AreEqual(typeof(InvalidOperationException), exception.GetType(), exception.Message);
        Assert.Contains(nameof(AbstractResult), exception.Message);
        Assert.Contains("is abstract", exception.Message);
    }

    private sealed class HiddenResult
    {
        public HiddenResult() { }

        public int Value { get; set; }
    }

    public abstract class AbstractResult
    {
        public AbstractResult() { }

        public int Value { get; set; }
    }

    public sealed class PrivateSetterResult
    {
        public int Value { get; private set; }
    }

    public sealed class WritableResult
    {
        public int Value { get; set; }
    }
}
