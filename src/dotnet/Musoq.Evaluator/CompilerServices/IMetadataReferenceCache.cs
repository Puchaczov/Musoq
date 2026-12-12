using Microsoft.CodeAnalysis;

namespace Musoq.Evaluator.CompilerServices;

internal interface IMetadataReferenceCache
{
    int Count { get; }

    MetadataReference GetOrCreate(string assemblyPath);

    void Clear();
}
