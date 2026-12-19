using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Abstractions.Diagnostics;
using Musoq.Abstractions.Types;

namespace Musoq.Abstractions.Tests;

[TestClass]
public sealed class SourceContractTests
{
    [TestMethod]
    public void DiagnosticPreservesCrLfOffsetsAndSourceIdentity()
    {
        var source = new SourceText("select\r\n  name", "input.sql");
        var span = new TextSpan(10, 4);
        var diagnostic = Diagnostic
            .Error(DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, "limit", span)
            .WithSourceContext(source, span);

        Assert.AreEqual(7008, (int)diagnostic.Code);
        Assert.AreEqual(new SourceLocation(10, 2, 3, "input.sql"), diagnostic.Location);
        Assert.AreEqual(span, diagnostic.Span);
        Assert.AreEqual("name", source.GetText(diagnostic.Span));
    }

    [TestMethod]
    public void ScalarAliasesResolveWithoutParser()
    {
        Assert.IsTrue(ScriptParameterTypeCatalog.TryResolveScalar("int", out var value));
        Assert.AreEqual(typeof(int), value.ClrType);
    }
}
