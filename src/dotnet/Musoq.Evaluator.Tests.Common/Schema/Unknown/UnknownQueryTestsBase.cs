using System;
using System.Collections.Generic;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests.Schema.Unknown;

public class UnknownQueryTestsBase : MSTestContextTestBase
{
    protected static readonly CompilationOptions TestCompilationOptions = new(usePrimitiveTypeValidation: false);

    protected ILoggerResolver LoggerResolver { get; } = new TestsLoggerResolver();

    protected CompiledQuery CreateAndRunVirtualMachine(string script, IReadOnlyCollection<dynamic> values)
    {
        return InstanceCreator.CompileForExecution(
            script,
            Guid.NewGuid().ToString(),
            new UnknownSchemaProvider(values),
            LoggerResolver,
            TestCompilationOptions
        );
    }
}
