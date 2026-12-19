# Parse SQL in a Native AOT application

Use `Musoq.Parser` to validate SQL and discover sources before sending a query to a managed engine. The client needs no datasource installation. A successful parse establishes syntactic validity. The engine still resolves provider names, column types and functions.

## Parse and walk a query

Reference the Musoq.Parser project from a .NET 10 console application. Replace its `Program.cs` with the following code.

```csharp
using System;
using Musoq.Abstractions.Diagnostics;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Lexing;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Traversal;

var sql = args.Length == 0 ? "select 37 as Value from system.dual()" : args[0];
var diagnostics = new DiagnosticBag { SourceText = new SourceText(sql) };
var result = new Parser(new Lexer(sql, true), diagnostics).ParseWithDiagnostics();

foreach (var diagnostic in result.Diagnostics)
{
    var location = diagnostic.Location;
    Console.WriteLine($"{diagnostic.CodeString} at {location.Line},{location.Column}");
}

if (result.HasErrors || result.Root is null)
    return 1;

new Inspector().Walk(result.Root);
return 0;

sealed class Inspector : AstWalker
{
    protected override bool Enter(Node node)
    {
        if (node is SchemaFromNode source)
            Console.WriteLine($"{source.Schema}.{source.Method}");
        if (node is FieldDefinitionNode field)
            Console.WriteLine($"{field.Name} {field.TypeAnnotation.ClrType.FullName}");
        return true;
    }
}
```

Publish the console project on Windows x64 with the .NET 10 SDK, the Visual C++ x64 build tools and the Windows SDK installed.

```powershell
dotnet publish -c Release -r win-x64 -p:PublishAot=true -p:TrimmerSingleWarn=false
```

Run the published executable with a single SQL argument. The example prints the following results.

| Argument | Output | Exit code |
|---|---|---|
| No argument | `#system.dual` | 0 |
| `with inputs as (select Value from stdin.TextBlock()) select Value from inputs` | `#stdin.TextBlock` | 0 |
| `select 9007199254740993 as N from system.dual()` | `MQ1009 at 1,8` | 1 |
| `binary Rec { Items: short le[2][3][4] }` | `Items System.Int16[][][]` | 0 |

## Choose the inspection API

- Use `ParseWithDiagnostics()` for error recovery. Invalid input can still produce a partial root. Check `HasErrors` before using it as a valid script. Diagnostic lines and columns start at one. Span offsets start at zero.
- Use `ComposeAll()` for a complete AST when the caller handles syntax exceptions.
- Use `Parser.ParseSyntax(sql)` for the original tokens, trivia, contextual roles and grammar regions. Its syntax tree serves source-preserving tools.
- Use `AstWalker` for depth-first inspection of parser-produced nodes. Return `false` from `Enter` to skip the children and the matching `Leave`. Each syntactic occurrence is visited once, including repeated uses of the same source. Count or deduplicate sources according to the application's needs.

Indexing, paging and switch expressions can be inspected before binding. Read the expression on `TakeNode` or `SkipNode` for parameterized counts. Inspect `TextSwitchCaseNode.Body` for inline and named arms. The convenience getters `Value` and `TypeName` require a constant count and a named arm respectively.

## Type and platform boundaries

The Windows x64 .NET 10 path supports built-in nullable inference and the exact built-in CLR types exposed by `ReturnType` and schema `ClrType`. Arrays and repetitions preserve their jagged shape at every depth accepted by the managed parser. Each additional layer is a single-dimensional vector. The inspection contract covers the returned type and its element chain. It does not promise that arbitrary array instances can be created in a native executable.

An unbound key access can have an unresolved type. Named schema references can represent their result as `object` until binding. Use the syntax node for the declared schema name. Keep arbitrary provider-defined types, reflected indexers, generated interpreters, query compilation and execution in the managed engine.

Automatic discovery of extra public child members on application-defined AST subclasses is available only in untrimmed managed applications. Use explicit typed access for those extensions in trimmed applications.

For local verification, follow the [parser compatibility runner guide](../scripts/compatibility/ParserAot/README.md).
