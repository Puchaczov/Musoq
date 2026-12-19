namespace Musoq.Targets.Abstractions;

internal enum TargetRuntimeEntrypointKind
{
    RowQuery = 0,
    TypedQuery = 1,
    Diagnostics = 2,
    Metadata = 3,
}
