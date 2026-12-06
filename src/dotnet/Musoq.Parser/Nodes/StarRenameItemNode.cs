using Musoq.Parser.Helpers;

namespace Musoq.Parser.Nodes;

public sealed record StarRenameItemNode(string SourceName, string TargetName)
{
    public TextSpan? SourceSpan { get; init; }

    public bool Equals(StarRenameItemNode? other) =>
        other is not null && SourceName == other.SourceName && TargetName == other.TargetName;

    public override int GetHashCode() => HashCode.Combine(SourceName, TargetName);

    public override string ToString()
    {
        return $"{SqlIdentifierText.Format(SourceName)} as {SqlIdentifierText.Format(TargetName)}";
    }
}
