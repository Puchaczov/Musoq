using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Utils.Symbols;

internal sealed class ApplyOrdinalityColumn(int index, Type columnType) : SchemaColumn(Name, index, columnType)
{
    internal const string Name = "Ordinal";
}
