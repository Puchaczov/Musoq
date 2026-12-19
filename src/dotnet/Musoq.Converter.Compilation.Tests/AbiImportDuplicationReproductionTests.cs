using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Helpers;
using Musoq.Schema.Managers;
using Musoq.Schema.Reflection;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class AbiImportDuplicationReproductionTests
{
    private readonly TestsLoggerResolver _loggerResolver = new();

    [TestMethod]
    public void CompileArtifact_WhenNullablePluginPredicateIsNestedOrRepeated_ShouldNotDuplicateAbiImport()
    {
        var provider = new PluginArtifactSchemaProvider("folder/file");

        var queries = new[]
        {
            (
                "select\n"
                + "    case\n"
                + "        when Contains(i.Value, '/') then 'path'\n"
                + "        else 'name'\n"
                + "    end as Kind\n"
                + "from #artifact.items() i"
            ),
            (
                "with first as (\n"
                + "    select i.Value\n"
                + "    from #artifact.items() i\n"
                + "), second as (\n"
                + "    select\n"
                + "        case\n"
                + "            when f.Value = '' then 'empty'\n"
                + "            else case\n"
                + "                when Contains(f.Value, '/') then 'path'\n"
                + "                else 'name'\n"
                + "            end\n"
                + "        end as Kind\n"
                + "    from first f\n"
                + ")\n"
                + "select s.Kind\n"
                + "from second s"
            ),
        };

        for (var queryIndex = 0; queryIndex < queries.Length; queryIndex++)
        {
            var query = queries[queryIndex];
            var direct = InstanceCreator.CompileWithDiagnostics(
                query,
                $"AbiImportDuplication_Direct_{queryIndex}",
                provider,
                _loggerResolver
            );

            Assert.IsTrue(direct.Succeeded, FormatFailure($"Direct compilation {queryIndex}", direct));

            var directCompiledQuery =
                direct.CompiledQuery
                ?? throw new AssertFailedException("Direct compilation did not produce a compiled query.");
            using (var table = directCompiledQuery.RunTable())
            {
                Assert.HasCount(1, table);
                Assert.AreEqual("path", table[0].ReadValue(0));
            }

            for (var attempt = 0; attempt < 3; attempt++)
            {
                var artifact = InstanceCreator.CompileArtifactWithDiagnostics(
                    query,
                    $"AbiImportDuplication_Artifact_{queryIndex}_{attempt}",
                    provider,
                    _loggerResolver
                );

                Assert.IsTrue(
                    artifact.Succeeded,
                    FormatFailure($"Artifact compilation {queryIndex}/{attempt}", artifact)
                );
                Assert.IsNotNull(artifact.Artifact);

                var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
                    query,
                    artifact.Artifact!,
                    provider,
                    _loggerResolver
                );

                Assert.IsTrue(loaded.Succeeded, FormatFailure($"Artifact loading {queryIndex}/{attempt}", loaded));
                var loadedCompiledQuery =
                    loaded.CompiledQuery
                    ?? throw new AssertFailedException("Artifact loading did not produce a compiled query.");
                using (var table = loadedCompiledQuery.RunTable())
                {
                    Assert.HasCount(1, table);
                    Assert.AreEqual("path", table[0].ReadValue(0));
                }

                var package = InstanceCreator.CompileTargetPackageWithDiagnostics(
                    query,
                    $"AbiImportDuplication_Package_{queryIndex}_{attempt}",
                    provider,
                    _loggerResolver,
                    ExecutionTargetIds.CSharpClr
                );

                Assert.IsTrue(package.Succeeded, FormatFailure($"Package compilation {queryIndex}/{attempt}", package));
                Assert.IsNotNull(package.Package);
                Assert.HasCount(
                    1,
                    package.Package.HostAbiInventory.Imports.Where(import =>
                        import.Kind == TargetHostAbiImportKind.PluginInvocation
                        && import.Name.Contains(nameof(LibraryBase.Contains), StringComparison.Ordinal)
                    )
                );
            }
        }
    }

    private static string FormatFailure(string attempt, ArtifactBuildResult result)
    {
        return $"{attempt}{Environment.NewLine}"
            + $"{result.CaughtException}{Environment.NewLine}"
            + string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(static diagnostic => diagnostic.ToDetailedString())
            );
    }

    private static string FormatFailure(string attempt, BuildResult result)
    {
        return $"{attempt}{Environment.NewLine}"
            + $"{result.CaughtException}{Environment.NewLine}"
            + string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(static diagnostic => diagnostic.ToDetailedString())
            );
    }

    private static string FormatFailure(string attempt, TargetPackageBuildResult result)
    {
        return $"{attempt}{Environment.NewLine}"
            + $"{result.CaughtException}{Environment.NewLine}"
            + string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(static diagnostic => diagnostic.ToDetailedString())
            );
    }
}

public sealed class PluginArtifactSchemaProvider(string value, LibraryBase? library = null) : ISchemaProvider
{
    private readonly PluginArtifactSchema _schema = new(value, library);

    public ISchema GetSchema(string schemaName)
    {
        return _schema;
    }
}

public sealed class PluginArtifactSchema(string value, LibraryBase? library = null)
    : SchemaBase("artifact", CreateLibrary(library))
{
    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext metadataContext,
        params object?[] parameters
    )
    {
        return new ArtifactTable(typeof(ArtifactRow), typeof(string));
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext executionContext,
        TArguments nativeArguments
    )
    {
        return EnsureSourceType<T, ArtifactRow>(name, new ArtifactRowSource(value));
    }

    public override SchemaMethodInfo[] GetConstructors()
    {
        return TypeHelper.GetSchemaMethodInfosForType<ArtifactRowSource>("items");
    }

    private static MethodsAggregator CreateLibrary(LibraryBase? library)
    {
        var methodsManager = new MethodsManager();
        methodsManager.RegisterLibraries(library ?? new LibraryBase());
        return new MethodsAggregator(methodsManager);
    }
}
