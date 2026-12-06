using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;
using Musoq.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class AppliedCollectionStorageTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ScriptCollectionSurvivesIntermediateInterpretedApply(bool empty)
    {
        const string sql = """
            param(columns: string[])
            binary Marker { Present: byte magic 1 };
            with inputs as (select $columns as Names from system.dual())
            select item.Value
            from inputs i
            cross apply Interpret<Marker>(i.FromHexToBytes('01')) marker
            cross apply i.Names item
            where marker.Present = 1
            """;
        string[] columns = empty ? [] : ["id", "id", "route"];
        using var query = InstanceCreator.CompileForExecution(
            sql,
            nameof(ScriptCollectionSurvivesIntermediateInterpretedApply),
            new SerialProvider(),
            new TestsLoggerResolver(),
            new CompilationOptions(
                usePrimitiveTypeValidation: false,
                instrumentationMode: QueryInstrumentationMode.SourceBoundaries,
                forceTableResultMaterialization: true
            )
        );
        NativeParameterFixture.Set(query.TypedParameters, query.ParameterDefinitions, "columns", columns);
        using var rows = query.Run();

        CollectionAssert.AreEqual(columns, rows.Select(row => row.GetValue<string>(0)).ToArray());
    }

    private sealed class SerialProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema) => new SerialSystemSchema();
    }

    private sealed class SerialSystemSchema : SystemSchema
    {
        public override SourceDescriptor DescribeSource(
            string name,
            SourceDescribeContext context,
            params object?[] parameters
        ) =>
            base.DescribeSource(name, context, parameters) with
            {
                ExecutionPermissions = SourceExecutionPermissions.None,
            };
    }
}
