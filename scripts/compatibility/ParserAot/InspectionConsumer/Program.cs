using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Musoq.Abstractions.Diagnostics;
using Musoq.Abstractions.Types;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Lexing;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Parser.Traversal;

CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
if (args is ["--extensions"])
{
    var counter = new CountingWalker();
    var root = new CustomRoot(new IntegerNode(1), new IntegerNode(2));
    counter.Walk(root);
    GC.KeepAlive(root.Extra);
    Console.WriteLine(counter.Visits);
    return 0;
}

var sql = args[0];
var result = Parse();
if (args.Length == 2 && args[1] == "--measure")
{
    var counter = new CountingWalker();
    Measure("parse", () => GC.KeepAlive(Parse()));
    Measure("walk", () => counter.Walk(result.Root));
    Console.WriteLine($"visits={counter.Visits}");
    return 0;
}

Console.WriteLine($"dynamic={RuntimeFeature.IsDynamicCodeSupported}");
Console.WriteLine($"HasErrors={result.HasErrors}, HasRoot={result.Root is not null}");
Diagnostics(result.Diagnostics);
if (result.Root?.Expression is StatementsArrayNode script)
{
    foreach (var statement in script.Statements)
    {
        if (statement.Node is BinarySchemaNode binary)
            foreach (var field in binary.Fields)
                Console.WriteLine($"field={field.Name}:{Describe(field.ReturnType)}");
        if (statement.Node is TextSchemaNode text)
            foreach (var field in text.Fields)
                Console.WriteLine($"field={field.Name}:{Describe(field.ReturnType)}");
        if (statement.Node is SingleSetNode { Query: var query })
            foreach (var field in query.Select.Fields)
                Console.WriteLine($"projection={field.Expression.GetType().Name}:{Describe(field.ReturnType)}");
    }
}
var syntax = Parser.ParseSyntax(sql);
Console.WriteLine($"syntax={syntax.Success}");
Diagnostics(syntax.Diagnostics);
foreach (var token in syntax.Tokens)
    Console.WriteLine(
        $"token={token.TokenType}|{token.Role}|{token.Span.Start},{token.Span.Length}|{Escape(token.Text)}"
    );
if (result.Success)
    Console.WriteLine($"compose={new Parser(new Lexer(sql, true)).ComposeAll().Expression.GetType().Name}");
new InspectionWalker().Walk(result.Root);
return result.HasErrors || result.Root is null ? 1 : 0;

ParseResult Parse() =>
    new Parser(new Lexer(sql, true), new DiagnosticBag { SourceText = new SourceText(sql) }).ParseWithDiagnostics();

static void Diagnostics(IEnumerable<Diagnostic> diagnostics)
{
    foreach (var item in diagnostics)
        Console.WriteLine(
            $"diagnostic={item.CodeString}|{item.Span.Start},{item.Span.Length},{item.Location.Line},{item.Location.Column}|{item.Severity}|{item.Phase}|{item.EndLocation.Line},{item.EndLocation.Column}|{Escape(item.Message)}"
        );
}

static void Measure(string name, Action operation)
{
    const int iterations = 256;
    for (var i = 0; i < 32; ++i)
        operation();
    var start = Stopwatch.GetTimestamp();
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    for (var i = 0; i < iterations; i++)
        operation();
    var bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    var elapsed = Stopwatch.GetElapsedTime(start);
    Console.WriteLine($"{name}={elapsed.TotalMicroseconds / iterations:F3}us,{bytes / iterations}B");
}

internal partial class Program
{
    internal static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("|", "\\|");

    // Do not root expected array or nullable types in this executable.
    internal static string Describe(Type? type)
    {
        if (type is null)
            return "unresolved";
        if (SqlNullType.IsNull(type))
            return "sql-null";
        if (type.IsSZArray)
            return Describe(type.GetElementType()) + "[]";
        if (Nullable.GetUnderlyingType(type) is { } underlying)
            return Describe(underlying) + "?";
        return type.FullName ?? type.Name;
    }
}

sealed class CustomRoot(Node first, Node second) : RootNode(first)
{
    public Node Extra { get; } = second;
}

sealed class CountingWalker : AstWalker
{
    public int Visits { get; private set; }

    protected override bool Enter(Node node)
    {
        Visits++;
        return true;
    }
}

sealed class InspectionWalker : AstWalker
{
    protected override bool Enter(Node node)
    {
        var detail = node switch
        {
            SchemaFromNode source => $"source={source.Schema}.{source.Method}|{source.Alias}",
            ReferentialFromNode reference => reference.Name,
            FieldNode field when field.HasExplicitFieldName => field.FieldName,
            AccessObjectKeyNode key => $"{key.ObjectName}|{key.Token.Key}|{key.DestinationKind}",
            AccessObjectArrayNode index => $"{index.ObjectName}|{index.Token.Index}",
            IdentifierNode identifier => identifier.Name,
            ConstantValueNode literal => $"{literal.ObjValue}",
            AccessMethodNode method => method.Name,
            ParameterReferenceNode parameter => parameter.Name,
            RepeatUntilTypeNode repeat =>
                $"{repeat.StopKind}|{Program.Describe(repeat.ClrType)}|{Program.Describe(repeat.ReturnType)}",
            TypeAnnotationNode type => $"{Program.Describe(type.ClrType)}|{Program.Describe(type.ReturnType)}",
            TextFieldDefinitionNode field => $"{field.Name}|{field.FieldType}|{Program.Describe(field.ReturnType)}",
            SchemaFieldNode field => $"{field.Name}|{Program.Describe(field.ReturnType)}",
            BinarySchemaNode binary => binary.Name,
            TextSchemaNode schema => schema.Name,
            _ => "",
        };
        Console.WriteLine(
            $"+{node.GetType().Name}|{node.Span.Start},{node.Span.Length}|{node.FullSpan.Start},{node.FullSpan.Length}|{Program.Escape(detail)}"
        );
        return true;
    }

    protected override void Leave(Node node) => Console.WriteLine($"-{node.GetType().Name}");
}
