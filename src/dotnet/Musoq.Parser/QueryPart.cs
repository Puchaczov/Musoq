namespace Musoq.Parser;

public enum QueryPart
{
    None,
    Select,
    From,
    Where,
    GroupBy,
    Having,
    Qualify,
    OrderBy,
    JoinOn,
    AsOfTieBreak,
}
