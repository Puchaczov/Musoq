using Microsoft.CodeAnalysis;

namespace Musoq.Evaluator.CompilerServices;

internal interface IRuntimeReferenceProvider
{
    MetadataReference[] References { get; }

    void CreateReferences();
}
