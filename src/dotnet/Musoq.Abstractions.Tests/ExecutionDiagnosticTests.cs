using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Abstractions.Diagnostics;

namespace Musoq.Abstractions.Tests;

[TestClass]
public sealed class ExecutionDiagnosticTests
{
    [TestMethod]
    public void ExecutionEnvelopeOffersGuidanceWithoutLeakingTheCause()
    {
        var failure = InternalDiagnosticException.ForExecution(new InvalidOperationException("private data"));
        var envelope = MusoqErrorEnvelope.FromException(failure);
        Assert.AreEqual(DiagnosticCode.MQ9002_InternalExecutionError, envelope.Code);
        Assert.IsFalse(
            MusoqErrorEnvelopeFormatter.FormatJson(envelope).Contains("private data", StringComparison.Ordinal)
        );
        Assert.IsNotNull(envelope.Explanation);
        Assert.IsTrue(envelope.SuggestedFixes.Count > 0);
    }
}
