using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class InterpretationSchemaDiagnosticTests
{
    private const string SourcePrefix = "select h.Value from values { (Seed: 1) } s cross apply ";
    private const string InterpretationSources =
        "binary Header { Value: byte }; text Line { Value: rest }; select 1 from values { (Seed: 1) } s cross apply ";

    [TestMethod]
    [DataRow("InterpretAt", "array { 1ub }, 0", "data, offset")]
    [DataRow("Interpret", "array { 1ub }", "data")]
    public void MissingInterpretationSchema_ReportsWhereToInsertIt(string name, string args, string exampleArgs)
    {
        var prefix = $"binary Header {{ Value: byte }}; {SourcePrefix}{name}";
        var result = CompileInterpretationCall($"{prefix}({args}) h");

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2002_MissingToken, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains($"{name} requires a schema type parameter", error.Message);
        Assert.Contains($"{name}<Schema>({exampleArgs})", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, 0), error.Span);
    }

    [TestMethod]
    [DataRow("InterpretAt", "array { 1ub }, 0", "data, offset")]
    [DataRow("Interpret", "array { 1ub }", "data")]
    public void LegacyInterpretationSchema_ReportsTheSchemaArgumentAndReplacement(
        string name,
        string args,
        string exampleArgs
    )
    {
        var query = $"binary Header {{ Value: byte }}; {SourcePrefix}{name}({args}, 'Header') h";
        var result = CompileInterpretationCall(query);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2030_UnsupportedSyntax, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("no longer supported", error.Message);
        Assert.Contains($"{name}<Header>({exampleArgs})", error.Message);
        Assert.AreEqual(
            new TextSpan(query.IndexOf("'Header'", StringComparison.Ordinal), "'Header'".Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow("InterpretAt<Header>(array { 1ub }, 0)")]
    [DataRow("Interpret<Header>(array { 1ub })")]
    public void TypedInterpretationSchema_Compiles(string source)
    {
        var result = CompileInterpretationCall($"binary Header {{ Value: byte }}; {SourcePrefix}{source} h");

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult CompileInterpretationCall(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(InterpretationSchemaDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

    [TestMethod]
    [DataRow("Interpret<Absent>(array { 1ub })")]
    [DataRow("PartialInterpret<Absent>(array { 1ub })")]
    [DataRow("Parse<Absent>('x')")]
    public void UnknownInterpretationType_ReportsTheAuthoredTypeParameter(string call)
    {
        var query = InterpretationSources + call + " h";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(UnknownInterpretationType_ReportsTheAuthoredTypeParameter),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3010_UnknownSchema, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'Absent'", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("Absent", StringComparison.Ordinal), 6), error.Span);
    }

    [TestMethod]
    [DataRow("Parse<Header>('x')", "Header", "text", "binary")]
    [DataRow("Interpret<Line>(array { 1ub })", "Line", "binary", "text")]
    public void WrongInterpretationType_IdentifiesTheSchemaKind(
        string call,
        string type,
        string expectedKind,
        string actualKind
    )
    {
        var query = InterpretationSources + call + " h";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(WrongInterpretationType_IdentifiesTheSchemaKind),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3005_TypeMismatch, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains($"requires a {expectedKind} interpretation schema", error.Message);
        Assert.Contains($"'{type}' is {actualKind}", error.Message);
        Assert.AreEqual(new TextSpan(query.LastIndexOf(type, StringComparison.Ordinal), type.Length), error.Span);
    }

    [TestMethod]
    [DataRow("Interpret<Header>(array { 1ub })")]
    [DataRow("PartialInterpret<Header>(array { 1ub })")]
    [DataRow("Parse<Line>('x')")]
    public void Interpretation_WithMatchingSchemaKind_Compiles(string call)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            InterpretationSources + call + " h",
            nameof(Interpretation_WithMatchingSchemaKind_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow("()", "received 0")]
    [DataRow("(array { 1ub }, 0)", "received 2")]
    public void InterpretationArgumentCount_IsACompilationArityError(string args, string actualCount)
    {
        var query = $"binary Header {{ Value: byte }}; {SourcePrefix}Interpret<Header>{args} h";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(InterpretationArgumentCount_IsACompilationArityError),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3087_InvalidCallableArity, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("Interpret<Header>", error.Message);
        Assert.Contains("expects 1 argument", error.Message);
        Assert.Contains(actualCount, error.Message);
        Assert.AreEqual(new TextSpan(query.LastIndexOf(args, StringComparison.Ordinal), args.Length), error.Span);
    }

    [TestMethod]
    [DataRow("binary Header { Value: byte };", "Interpret<Header>", "'x'", "byte[]", "string")]
    [DataRow("text Line { Value: rest };", "Parse<Line>", "7", "string", "int")]
    public void InterpretationInputType_IdentifiesTheArgumentAndBothTypes(
        string declaration,
        string callable,
        string argument,
        string expectedType,
        string actualType
    )
    {
        var query = $"{declaration} {SourcePrefix}{callable}({argument}) h";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(InterpretationInputType_IdentifiesTheArgumentAndBothTypes),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3005_TypeMismatch, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains(callable, error.Message);
        Assert.Contains($"requires {expectedType}", error.Message);
        Assert.Contains($"received {actualType}", error.Message);
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(argument, StringComparison.Ordinal), argument.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow("binary Header { Value: byte };", "Interpret<Header>(array { 1ub })")]
    [DataRow("text Line { Value: rest };", "Parse<Line>('x')")]
    public void Interpretation_WithMatchingInput_Compiles(string declaration, string call)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"{declaration} {SourcePrefix}{call} h",
            nameof(Interpretation_WithMatchingInput_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow(
        "binary Packet extends Missing { Number: byte };",
        "Missing",
        DiagnosticCode.MQ4003_UndefinedSchemaReference
    )]
    [DataRow("binary Packet { Item: Missing };", "Missing", DiagnosticCode.MQ4003_UndefinedSchemaReference)]
    [DataRow("binary Packet extends Packet { Number: byte };", "Packet", DiagnosticCode.MQ4004_CircularSchemaReference)]
    [DataRow("binary Packet { Item: Packet };", "Packet", DiagnosticCode.MQ4004_CircularSchemaReference)]
    public void InvalidBinarySchemaReference_IdentifiesTheReference(
        string declaration,
        string reference,
        DiagnosticCode expectedCode
    )
    {
        var query = declaration + " select 1 from #system.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(InvalidBinarySchemaReference_IdentifiesTheReference),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(expectedCode, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Schema, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Schema, error.SourceKind);
        Assert.Contains(reference, error.Message);
        Assert.Contains(reference == "Missing" ? "undefined" : "circular", error.Message);
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(reference, StringComparison.Ordinal), reference.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow("binary Packet extends Base { Number: byte };")]
    [DataRow("binary Packet { Item: Base };")]
    public void EarlierBinarySchemaReference_Compiles(string declaration)
    {
        var query = "binary Base { Value: byte }; " + declaration + " select 1 from #system.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(EarlierBinarySchemaReference_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        Assert.IsEmpty(result.Errors);
    }

    [TestMethod]
    [DataRow("binary Header { Value: byte }; binary Header { Other: byte };", "Header")]
    [DataRow("binary Header { Value: byte }; text header { Other: rest };", "header")]
    public void RepeatedInterpretationSchemaName_ReportsTheSecondName(string declarations, string duplicate)
    {
        var query = declarations + " select 1 from #system.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(RepeatedInterpretationSchemaName_ReportsTheSecondName),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ4009_InvalidSchemaName, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Schema, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Schema, error.SourceKind);
        Assert.Contains($"Schema '{duplicate}' is already defined.", error.Message);
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(duplicate, StringComparison.Ordinal), duplicate.Length),
            error.Span
        );
    }

    [TestMethod]
    public void DistinctInterpretationSchemaNames_Compile()
    {
        const string query = "binary Header { Value: byte }; text Footer { Other: rest }; select 1 from #system.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(DistinctInterpretationSchemaNames_Compile),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        Assert.IsEmpty(result.Errors);
    }
}
