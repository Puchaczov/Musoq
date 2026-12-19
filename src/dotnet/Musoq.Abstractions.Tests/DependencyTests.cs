using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Abstractions.Tests;

[TestClass]
public sealed class DependencyTests
{
    [TestMethod]
    public void AssemblyReferencesOnlyFrameworkLibraries()
    {
        // Read the emitted reference table without loading any dependencies.
        using var file = File.OpenRead(Path.Combine(System.AppContext.BaseDirectory, "Musoq.Abstractions.dll"));
        using var pe = new PEReader(file);
        var metadata = pe.GetMetadataReader();
        foreach (var handle in metadata.AssemblyReferences)
        {
            var name = metadata.GetString(metadata.GetAssemblyReference(handle).Name);
            StringAssert.StartsWith(name, "System.");
        }
    }
}
