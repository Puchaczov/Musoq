using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class StreamingBoundaryTests
{
    [TestMethod]
    [DataRow("src/dotnet/Musoq.Benchmarks")]
    [DataRow("src/dotnet/Musoq.Benchmarks.Scenarios")]
    [DataRow("scripts/benchmarks/StreamingProbe")]
    public void MeasurementProjectsCannotDependOnTestCollectors(string relative)
    {
        var directory = Path.Combine(ProvenanceCollector.RepositoryRoot(), relative);
        var project = XDocument.Load(Directory.EnumerateFiles(directory, "*.csproj").Single());
        foreach (
            var reference in project
                .Descendants()
                .Where(node => node.Name.LocalName is "ProjectReference" or "PackageReference" or "Using")
        )
            Assert.DoesNotContain("Musoq.Testing", reference.Attribute("Include")?.Value ?? "");

        foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(directory, file);
            if (path.Split(Path.DirectorySeparatorChar).Any(name => name is "obj" or "bin"))
                continue;
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("RunTable", text, path);
            Assert.DoesNotContain("Musoq.Testing.", text, path);
            Assert.DoesNotContain(".ToTable(", text, path);
        }
    }

    [TestMethod]
    public void FullReadsUseTheNativeConsumerForEachBinding()
    {
        var cases = CampaignCases.CreateComplete(new CampaignOptions(), Path.GetTempPath());
        var manifest = ArtifactJson.Read<BenchmarkSnapshotManifest>(
            Path.Combine(
                ProvenanceCollector.RepositoryRoot(),
                BenchmarkSnapshotManifest.RelativeDirectory,
                BenchmarkSnapshotManifest.FileName
            )
        );
        Assert.AreEqual("engine-v4", manifest.SuiteVersion);
        Assert.AreEqual(ScenarioCatalog.SuiteVersion, manifest.SuiteVersion);
        Assert.IsFalse(cases.Any(item => item.Definition.ResultApi == "Table"));
        var full = cases.Select(item => item.Definition).Where(item => item.Phase == "execution").ToArray();
        Assert.AreEqual(312, full.Count(item => item.ResultApi == "Stream"));
        Assert.AreEqual(9, full.Count(item => item.ResultApi == "Typed"));
        Assert.IsTrue(full.All(item => !item.Consumption.Contains("table", StringComparison.OrdinalIgnoreCase)));
    }
}
