using Musoq.Parser.Helpers;

namespace Musoq.Parser.Nodes;

public sealed record StarRenameItemNode(string SourceName, string TargetName)
{
    public override string ToString()
    {
        return $"{SqlIdentifierText.Format(SourceName)} as {SqlIdentifierText.Format(TargetName)}";
    }
}
