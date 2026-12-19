namespace Musoq.Schema;

/// <summary>Identifies one immutable set of compilation dependencies within a provider implementation.</summary>
/// <param name="Scope">A nonempty identity shared only by equivalent provider configurations.</param>
/// <param name="Revision">A nonnegative revision. Never reuse a revision for a different contract within this scope.</param>
public readonly record struct CompilationDependencyIdentity(string Scope, long Revision);

/// <summary>
/// Optional contract allowing exact execution compilations to reuse previously validated plans.
/// The identity covers every schema, column and source signature, callable binding, capability,
/// ordering, replay guarantee, pushdown decision and provider setting affecting compilation.
/// Source plans must be immutable and portable between instances with equal identities.
/// Query data may change. Change the identity before changing a dependency and keep it stable
/// throughout compilation. Return null if any dependency cannot be versioned reliably.
/// </summary>
public interface ICompilationDependencyProvider : ISchemaProvider
{
    /// <summary>Gets the current identity or null to require full validation.</summary>
    CompilationDependencyIdentity? CompilationIdentity { get; }
}
