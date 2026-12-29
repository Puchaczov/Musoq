using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Musoq.Evaluator.CompilerServices;

namespace Musoq.Targets.CSharpClr;

/// <summary>
/// Overlaps the first JIT of Roslyn's binder and method emitter with query planning.
/// Only the shared runtime references participate. No query or assembly is retained.
/// </summary>
internal sealed class CSharpCompilerStartup(EvaluatorRuntimeEnvironment environment)
{
    private readonly Lazy<Task<bool>> _preparation = new(() => Schedule(environment));

    internal Task<bool> Start() => _preparation.Value;

    private static Task<bool> Schedule(EvaluatorRuntimeEnvironment environment)
    {
        // This work belongs to the compiler lifetime. Do not carry the first caller's
        // execution context, diagnostics, provider or cancellation into it.
        using var suppression = ExecutionContext.SuppressFlow();
        return Task.Run(() => Prepare(environment));
    }

    private static bool Prepare(EvaluatorRuntimeEnvironment environment)
    {
        try
        {
            // An empty compilation skips most of method lowering. Use one fixed method
            // and discard the PE directly, without activating or caching any code.
            const string source =
                "internal static class CompilerStartup { internal static T Identity<T>(T value) => value; }";
            var tree = CSharpSyntaxTree.ParseText(source);
            var compilation = environment.CreateCompilation("CompilerStartup").AddSyntaxTrees(tree);
            return compilation.Emit(Stream.Null).Success;
        }
        catch (Exception exception)
        {
            // Speculative preparation cannot decide whether the query is valid. The
            // foreground compiler owns reference failures and actual query diagnostics.
            Trace.TraceWarning("Roslyn initialization failed. {0}", exception.Message);
            return false;
        }
    }
}
