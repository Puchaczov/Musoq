using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Converter.Tests;

public static class GeneratedQueryReferences
{
    public static void AssertStandalone(byte[] image)
    {
        using var stream = new MemoryStream(image, writable: false);
        using var reader = new PEReader(stream);
        var metadata = reader.GetMetadataReader();
        var references = metadata
            .AssemblyReferences.Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))
            .ToArray();
        Assert.Contains("Musoq.Runtime", references);
        foreach (var name in references)
        {
            Assert.IsFalse(
                name is "Musoq.Evaluator" or "Musoq.Converter" or "Musoq.Parser" or "Musoq.Formatter"
                    || name.StartsWith("Musoq.Targets.", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal),
                $"Generated assembly depends on compiler component {name}."
            );
        }
    }
}
