using System.Collections.Generic;

namespace Musoq.Abstractions.Diagnostics;

internal static partial class SemanticErrorMetadataCatalog
{
    public static IEnumerable<ErrorMetadata> Build() =>
        [
            .. BuildCoreMetadata(),
            .. BuildAsOfJoinMetadata(),
            .. BuildStarModifierMetadata(),
            .. BuildStarRenameMetadata(),
            .. BuildQueryFeatureMetadata(),
            .. BuildSourceRuntimeSettingsMetadata(),
            .. BuildSourceContractMetadata(),
            .. BuildGeneratedExecutionMetadata(),
            .. BuildRecursiveCteMetadata(),
            .. BuildNamedSourceArgumentMetadata(),
            .. BuildPrecisionMetadata(),
            .. BuildEnumMetadata(),
        ];
}
