using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.CompilerServices;
using Musoq.Targets.CSharpClr;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class CSharpCompilerStartupTests
{
    [TestMethod]
    public async Task Start_ConcurrentCallsSharePreparationWithoutChangingTheTemplate()
    {
        using var environment = new EvaluatorRuntimeEnvironment();
        var startup = new CSharpCompilerStartup(environment);
        var calls = new Task<bool>[16];

        Parallel.For(0, calls.Length, index => calls[index] = startup.Start());
        var result = await calls[0].WaitAsync(TimeSpan.FromSeconds(30));

        Assert.IsTrue(result);
        Assert.IsTrue(calls.All(task => ReferenceEquals(task, calls[0])));
        var actual = environment.CreateCompilation("Actual");
        Assert.AreEqual("Actual", actual.AssemblyName);
        Assert.IsEmpty(actual.SyntaxTrees);
        Assert.IsNull(actual.GetTypeByMetadataName("CompilerStartup"));
    }

    [TestMethod]
    public async Task Start_SuppressedCallerKeepsItsContextAndAnUnavailableEnvironmentDoesNotRetry()
    {
        using var environment = new EvaluatorRuntimeEnvironment();
        var startup = new CSharpCompilerStartup(environment);
        environment.Dispose();
        Task<bool> attempt;
        using (ExecutionContext.SuppressFlow())
        {
            attempt = startup.Start();
            Assert.IsTrue(ExecutionContext.IsFlowSuppressed());
        }

        Assert.IsFalse(await attempt.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.AreSame(attempt, startup.Start());
        Assert.ThrowsExactly<ObjectDisposedException>(() => environment.CreateCompilation("Actual"));
    }
}
