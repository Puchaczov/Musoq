namespace Musoq.Evaluator;

public partial class CompilationOptions
{
    /// <summary>Gets whether compilation reports optional hints about likely query intent.</summary>
    public bool EnableQueryIntentHints { get; private init; }

    /// <summary>Returns a copy with query intent hints enabled or disabled.</summary>
    public CompilationOptions WithQueryIntentHints(bool enabled = true) => Clone(queryIntentHints: enabled);
}
