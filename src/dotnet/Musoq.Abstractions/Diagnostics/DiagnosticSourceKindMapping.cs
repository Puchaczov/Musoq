namespace Musoq.Abstractions.Diagnostics;

/// <summary>
///     Supplies the default source domain for diagnostics whose originating
///     boundary is encoded by their stable code family.
/// </summary>
internal static class DiagnosticSourceKindMapping
{
    public static DiagnosticSourceKind FromCode(DiagnosticCode code)
    {
        var value = (int)code;

        return value switch
        {
            5027 or 7020 => DiagnosticSourceKind.DataSource,
            >= 4001 and <= 4016 => DiagnosticSourceKind.Schema,
            >= 7003 and <= 7009 => DiagnosticSourceKind.Runtime,
            >= 7010 and <= 7012 => DiagnosticSourceKind.DataSource,
            >= 7014 and <= 7115 => DiagnosticSourceKind.Runtime,
            (int)DiagnosticCode.MQ8001_CodeGenerationFailed
            or (int)DiagnosticCode.MQ8002_CompiledArtifactIncompatible
            or (int)DiagnosticCode.MQ8003_GeneratedSourceWarning => DiagnosticSourceKind.GeneratedSource,
            (int)DiagnosticCode.MQ9001_InternalCompilerError or (int)DiagnosticCode.MQ9002_InternalExecutionError =>
                DiagnosticSourceKind.Internal,
            _ => DiagnosticSourceKind.Query,
        };
    }
}
