using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

public partial class ErrorQualityBinaryTextSchemaTests
{
    #region E-TEXT: Parse<LogLine>() with non-string column

    [TestMethod]
    public void E_TEXT_01_ParseOnNonStringColumn()
    {
        // Arrange — Parse() called on integer column
        var analyzer = CreateAnalyzer();
        var query = (
            "text LogLine {\n"
            + "    Data: rest\n"
            + "};\n"
            + "select l.Data from #A.Entities() a cross apply Parse<LogLine>(a.Population) l"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Parse() on integer should produce type error
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3005_TypeMismatch, "Parse() on numeric column");
    }

    #endregion

    #region E-TEXT: Parse<UndefinedFormat>() referencing undefined text schema

    [TestMethod]
    public void E_TEXT_02_ParseReferencingUndefinedSchema()
    {
        // Arrange — Parse() references undefined schema
        var analyzer = CreateAnalyzer();
        var query = @"select l.Data from #A.Entities() a cross apply Parse<NonExistentSchema>(a.Name) l";

        // Act
        var result = analyzer.Analyze(query);

        // Assert — undefined schema in Parse() should produce error
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3010_UnknownSchema, "Parse() referencing undefined schema");
    }

    #endregion

    #region E-TEXT: Parse() with wrong number of arguments

    [TestMethod]
    public void E_TEXT_03_ParseWrongArgCount()
    {
        // Arrange — Parse has a schema argument but no input value.
        var analyzer = CreateAnalyzer();
        var query = (
            "text LogLine {\n"
            + "    Data: rest\n"
            + "};\n"
            + "select l.Data from #A.Entities() a cross apply Parse<LogLine>() l"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Parse() with wrong arg count should produce error
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3087_InvalidCallableArity, "Parse() with wrong arg count");
    }

    #endregion

    #region E-TEXT: Accessing non-existent field from text schema

    [TestMethod]
    public void E_TEXT_04_AccessingNonExistentTextField()
    {
        // Arrange — schema defines Data but query accesses Content
        var analyzer = CreateAnalyzer();
        var query = (
            "text LogLine {\n"
            + "    Data: rest\n"
            + "};\n"
            + "select l.Content from #A.Entities() a cross apply Parse<LogLine>(a.Name) l"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — accessing non-existent text field should error
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3001_UnknownColumn, "accessing non-existent text field");
    }

    #endregion

    #region E-TEXT: Multiple text schemas, one referencing wrong one

    [TestMethod]
    public void E_TEXT_05_ParseReferencingWrongSchemaType()
    {
        // Arrange — Define binary schema but use Parse<Header>() (text function) with it
        var analyzer = CreateAnalyzer();
        var query = (
            "binary Header {\n"
            + "    Magic: int le\n"
            + "};\n"
            + "select l.Magic from #A.Entities() a cross apply Parse<Header>(a.Name) l"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Parse() with binary schema name may confuse
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3005_TypeMismatch, "Parse() with binary schema name");
    }

    #endregion

    #region E-TEXT: Interpret<LogLine>() referencing text schema

    [TestMethod]
    public void E_TEXT_06_InterpretReferencingTextSchema()
    {
        // Arrange — Define text schema but use Interpret() (binary function) with it
        var analyzer = CreateAnalyzer();
        var query = (
            "text LogLine {\n"
            + "    Data: rest\n"
            + "};\n"
            + "select h.Data from #A.Entities() a cross apply Interpret<LogLine>(a.Name) h"
        );

        // Act
        var result = analyzer.Analyze(query);

        // Assert — Interpret() with text schema name should error
        AssertHasDiagnosticCode(result, DiagnosticCode.MQ3005_TypeMismatch, "Interpret() with text schema name");
    }

    #endregion
}
