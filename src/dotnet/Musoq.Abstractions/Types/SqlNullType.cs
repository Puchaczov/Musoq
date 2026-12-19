using System.Globalization;
using System.Reflection;

namespace Musoq.Abstractions.Types;

/// <summary>Type marker for an untyped SQL NULL. Type member queries delegate to Object for CLR compatibility.</summary>
public sealed class SqlNullType : Type
{
    private readonly Type _underlyingType = typeof(object);

    private SqlNullType() { }

    public static SqlNullType Instance { get; } = new();

    /// <summary>Recognizes both a SQL NULL literal and its CLR type token in a signature.</summary>
    public static bool IsNull(Type? type) => type is SqlNullType || type == typeof(SqlNullType);

    public override Assembly Assembly => typeof(SqlNullType).Assembly;
    public override string? AssemblyQualifiedName => _underlyingType.AssemblyQualifiedName;
    public override Type? BaseType => _underlyingType.BaseType;
    public override string? FullName => typeof(SqlNullType).FullName;
    public override Guid GUID => typeof(SqlNullType).GUID;
    public override Module Module => typeof(SqlNullType).Module;
    public override string? Namespace => typeof(SqlNullType).Namespace;
    public override string Name => "Null";

    public override Type UnderlyingSystemType => _underlyingType.UnderlyingSystemType;

    protected override bool IsArrayImpl()
    {
        return false;
    }

    protected override bool IsByRefImpl()
    {
        return false;
    }

    protected override bool IsCOMObjectImpl()
    {
        return false;
    }

    protected override bool IsPointerImpl()
    {
        return false;
    }

    protected override bool IsPrimitiveImpl()
    {
        return false;
    }

    protected override TypeAttributes GetAttributeFlagsImpl()
    {
        return _underlyingType.Attributes;
    }

    protected override ConstructorInfo? GetConstructorImpl(
        BindingFlags bindingAttr,
        Binder? binder,
        CallingConventions callConvention,
        Type[]? types,
        ParameterModifier[]? modifiers
    )
    {
        return _underlyingType.GetConstructor(bindingAttr, binder, callConvention, types ?? EmptyTypes, modifiers);
    }

    public override ConstructorInfo[] GetConstructors(BindingFlags bindingAttr)
    {
        return _underlyingType.GetConstructors(bindingAttr);
    }

    public override Type? GetElementType()
    {
        return _underlyingType.GetElementType();
    }

    public override EventInfo? GetEvent(string name, BindingFlags bindingAttr)
    {
        return _underlyingType.GetEvent(name, bindingAttr);
    }

    public override EventInfo[] GetEvents(BindingFlags bindingAttr)
    {
        return _underlyingType.GetEvents(bindingAttr);
    }

    public override FieldInfo? GetField(string name, BindingFlags bindingAttr)
    {
        return _underlyingType.GetField(name, bindingAttr);
    }

    public override FieldInfo[] GetFields(BindingFlags bindingAttr)
    {
        return _underlyingType.GetFields(bindingAttr);
    }

    public override MemberInfo[] GetMembers(BindingFlags bindingAttr)
    {
        return _underlyingType.GetMembers(bindingAttr);
    }

    protected override MethodInfo? GetMethodImpl(
        string name,
        BindingFlags bindingAttr,
        Binder? binder,
        CallingConventions callConvention,
        Type[]? types,
        ParameterModifier[]? modifiers
    )
    {
        return _underlyingType.GetMethod(name, bindingAttr, binder, callConvention, types ?? EmptyTypes, modifiers);
    }

    public override MethodInfo[] GetMethods(BindingFlags bindingAttr)
    {
        return _underlyingType.GetMethods(bindingAttr);
    }

    public override PropertyInfo[] GetProperties(BindingFlags bindingAttr)
    {
        return _underlyingType.GetProperties(bindingAttr);
    }

    public override object? InvokeMember(
        string name,
        BindingFlags invokeAttr,
        Binder? binder,
        object? target,
        object?[]? args,
        ParameterModifier[]? modifiers,
        CultureInfo? culture,
        string[]? namedParameters
    )
    {
        return _underlyingType.InvokeMember(
            name,
            invokeAttr,
            binder,
            target,
            args,
            modifiers,
            culture,
            namedParameters
        );
    }

    protected override PropertyInfo? GetPropertyImpl(
        string name,
        BindingFlags bindingAttr,
        Binder? binder,
        Type? returnType,
        Type[]? types,
        ParameterModifier[]? modifiers
    )
    {
        return _underlyingType.GetProperty(name, bindingAttr, binder, returnType, types ?? EmptyTypes, modifiers);
    }

    protected override bool HasElementTypeImpl()
    {
        return _underlyingType.HasElementType;
    }

    public override Type? GetNestedType(string name, BindingFlags bindingAttr)
    {
        return _underlyingType.GetNestedType(name, bindingAttr);
    }

    public override Type[] GetNestedTypes(BindingFlags bindingAttr)
    {
        return _underlyingType.GetNestedTypes(bindingAttr);
    }

    public override Type? GetInterface(string name, bool ignoreCase)
    {
        return _underlyingType.GetInterface(name, ignoreCase);
    }

    public override Type[] GetInterfaces()
    {
        return _underlyingType.GetInterfaces();
    }

    public override object[] GetCustomAttributes(bool inherit)
    {
        return _underlyingType.GetCustomAttributes(inherit);
    }

    public override object[] GetCustomAttributes(Type attributeType, bool inherit)
    {
        return _underlyingType.GetCustomAttributes(attributeType, inherit);
    }

    public override bool IsDefined(Type attributeType, bool inherit)
    {
        return _underlyingType.IsDefined(attributeType, inherit);
    }
}
