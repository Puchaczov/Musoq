using Musoq.Abstractions.Diagnostics;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Lexing;

var sql = args.Length == 0 ? "select 37 as Value from system.dual()" : args[0];
var diagnostics = new DiagnosticBag { SourceText = new SourceText(sql) };
var parser = new Musoq.Parser.Parser(new Lexer(sql, true), diagnostics);
var result = parser.ParseWithDiagnostics();
Console.WriteLine($"HasErrors={result.HasErrors}, HasRoot={result.Root is not null}");
return result.HasErrors || result.Root is null ? 1 : 0;
