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
            // Exercise the closure, foreach and generic call lowering used by generated methods.
            // The input is fixed and only needs runtime references. No emitted code is loaded.
            const string source = """
                using System;
                using System.Collections.Generic;

                internal static class CompilerStartup
                {
                    internal static Func<IEnumerable<T>, List<TResult>> Map<T, TResult>(Func<T, TResult> selector)
                    {
                        return source =>
                        {
                            var results = new List<TResult>();
                            foreach (var item in source)
                                results.Add(selector(item));
                            return results;
                        };
                    }
                }
                """;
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
