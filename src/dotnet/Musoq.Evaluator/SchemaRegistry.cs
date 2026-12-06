using System.Collections.Generic;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator;

/// <summary>
///     Registry for tracking interpretation schema definitions within a query batch.
///     Schemas must be defined before they can be referenced by other schemas or queries.
/// </summary>
public class SchemaRegistry
{
    private readonly List<SchemaRegistration> _orderedSchemas = [];
    private readonly Dictionary<string, SchemaRegistration> _schemas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Gets all registered schemas in the order they were defined.
    /// </summary>
    public IReadOnlyList<SchemaRegistration> Schemas => _orderedSchemas;

    /// <summary>
    ///     Gets the number of registered schemas.
    /// </summary>
    public int Count => _schemas.Count;
    private readonly Dictionary<TextSchemaNode, TextResultTypeNames> _textResultTypes = new(
        ReferenceEqualityComparer.Instance
    );

    internal TextResultTypeNames TextResultTypes(TextSchemaNode schema)
    {
        if (!_textResultTypes.TryGetValue(schema, out var names))
            _textResultTypes.Add(
                schema,
                names = new TextResultTypeNames(schema.Name, InterpretationSchemaFields.GetFields(schema, this))
            );
        return names;
    }

    internal TextResultTypeNames TextResultTypes(string owner) =>
        TextResultTypes((TextSchemaNode)GetSchema(owner).Node);

    private bool _hasTextSchemas;
    private EmbeddedTextShapeBinding? _embeddedTextShapes;
    internal EmbeddedTextShapeBinding? EmbeddedTextShapes => _hasTextSchemas ? _embeddedTextShapes ??= new(this) : null;

    private Visitors.BinarySchemaParentBindings? _parentBindings;
    private Visitors.BinaryCompositionTypes? _binaryCompositions;
    internal Visitors.BinaryCompositionTypes BinaryCompositions => _binaryCompositions ??= new(this);

    internal Visitors.BinarySchemaParentBindings ParentBindings
    {
        get
        {
            if (_parentBindings is not null)
                return _parentBindings;
            var bindings = new Visitors.BinarySchemaParentBindings(this);
            _parentBindings = bindings;
            try
            {
                bindings.BindAll();
            }
            catch
            {
                _parentBindings = null;
                throw;
            }
            return bindings;
        }
    }

    /// <summary>
    ///     Registers a schema definition.
    /// </summary>
    /// <param name="name">The unique name of the schema.</param>
    /// <param name="node">The AST node representing the schema definition.</param>
    /// <exception cref="ArgumentNullException">Thrown when name or node is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a schema with the same name is already registered.</exception>
    public void Register(string name, Node node)
    {
        if (!TryRegister(name, node))
            throw new InvalidOperationException(
                $"Schema '{name}' is already defined. Schema names must be unique within a query batch."
            );
    }

    internal bool TryRegister(string name, Node node)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentNullException(nameof(name));
        ArgumentNullException.ThrowIfNull(node);

        var registration = new SchemaRegistration(name, node);
        if (!_schemas.TryAdd(name, registration))
            return false;

        _orderedSchemas.Add(registration);
        _parentBindings = null;
        _binaryCompositions = null;
        _textResultTypes.Clear();
        _hasTextSchemas |= node is TextSchemaNode;
        _embeddedTextShapes = null;
        return true;
    }

    /// <summary>
    ///     Attempts to get a registered schema by name.
    /// </summary>
    /// <param name="name">The schema name to look up.</param>
    /// <param name="registration">The schema registration if found; otherwise, null.</param>
    /// <returns>True if the schema was found; otherwise, false.</returns>
    public bool TryGetSchema(string name, out SchemaRegistration? registration)
    {
        return _schemas.TryGetValue(name, out registration);
    }

    /// <summary>
    ///     Gets a registered schema by name.
    /// </summary>
    /// <param name="name">The schema name to look up.</param>
    /// <returns>The schema registration.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the schema is not found.</exception>
    public SchemaRegistration GetSchema(string name)
    {
        if (!_schemas.TryGetValue(name, out var registration))
            throw new KeyNotFoundException($"Schema '{name}' is not defined. Ensure it is declared before use.");
        return registration;
    }

    /// <summary>
    ///     Gets a value indicating whether a schema with the specified name is registered.
    /// </summary>
    /// <param name="name">The schema name to check.</param>
    /// <returns>True if the schema exists; otherwise, false.</returns>
    public bool ContainsSchema(string name)
    {
        return _schemas.ContainsKey(name);
    }

    /// <summary>
    ///     Validates that a schema reference is valid (schema exists and was defined before the reference).
    /// </summary>
    /// <param name="referencedName">The name of the referenced schema.</param>
    /// <param name="referencingName">The name of the schema making the reference.</param>
    /// <exception cref="InvalidOperationException">Thrown when the reference is invalid.</exception>
    public void ValidateReference(string referencedName, string referencingName)
    {
        if (GetInvalidReference(referencedName, referencingName) is { } error)
            throw new InvalidOperationException(error.Message);
    }

    internal (DiagnosticCode Code, string Message)? GetInvalidReference(string referencedName, string referencingName)
    {
        if (referencedName.Equals(referencingName, StringComparison.OrdinalIgnoreCase))
            return (
                DiagnosticCode.MQ4004_CircularSchemaReference,
                $"Schema '{referencingName}' references itself, creating a circular schema reference."
            );

        if (!_schemas.TryGetValue(referencedName, out var referenced))
            return (
                DiagnosticCode.MQ4003_UndefinedSchemaReference,
                $"Schema '{referencingName}' references undefined schema '{referencedName}'. Define it before '{referencingName}'."
            );

        var referencedIndex = _orderedSchemas.IndexOf(referenced);
        var referencingIndex = -1;
        for (var i = 0; i < _orderedSchemas.Count; i++)
            if (_orderedSchemas[i].Name.Equals(referencingName, StringComparison.OrdinalIgnoreCase))
            {
                referencingIndex = i;
                break;
            }

        if (referencingIndex >= 0 && referencedIndex >= referencingIndex)
            return (
                DiagnosticCode.MQ4003_UndefinedSchemaReference,
                $"Schema '{referencingName}' references '{referencedName}', but '{referencedName}' is defined later. Referenced schemas must be defined first."
            );

        return null;
    }

    /// <summary>
    ///     Clears all registered schemas.
    /// </summary>
    public void Clear()
    {
        _schemas.Clear();
        _orderedSchemas.Clear();
        _hasTextSchemas = false;
        _embeddedTextShapes = null;
        _parentBindings = null;
        _binaryCompositions = null;
        _textResultTypes.Clear();
    }
}
