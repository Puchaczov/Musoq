using System.Collections.Generic;

namespace Musoq.Schema;

/// <summary>
///     Lets an <see cref="ISchemaTable" /> supply column names for diagnostics when its binding columns are projected.
/// </summary>
public interface IColumnDiagnosticMetadata
{
    /// <summary>
    ///     Returns names visible on this source, with their original spelling, from metadata already available to the table.
    ///     The method and its enumeration must avoid additional source access and leave the table layout unchanged.
    /// </summary>
    IEnumerable<string> GetDiagnosticColumnNames();
}
