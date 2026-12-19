using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace Musoq.Parser.Nodes;

public class NullNode : Node
{
    public NullNode()
        : this(default(TextSpan)) { }

    public NullNode(TextSpan span)
    {
        Id = nameof(NullNode);
        ReturnType = new NullType();
        Span = span;
        FullSpan = span;
    }

    public NullNode(Type ofType)
        : this(ofType, default) { }

    public NullNode(Type ofType, TextSpan span)
    {
        Id = nameof(NullNode);
        ReturnType = ofType;
        Span = span;
        FullSpan = span;
    }

    public override Type ReturnType { get; }

    public string? IntendedTypeName { get; init; }

    public override string Id { get; }

    public override void Accept(IExpressionVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.Visit(this);
    }

    public override string ToString()
    {
        return "null";
    }

    public class NullType : Type
    {
        // Keep the masks aligned with System.Type.GetMembers and InvokeMember.
        private const DynamicallyAccessedMemberTypes Invocable =
            DynamicallyAccessedMemberTypes.PublicFields
            | DynamicallyAccessedMemberTypes.NonPublicFields
            | DynamicallyAccessedMemberTypes.PublicMethods
            | DynamicallyAccessedMemberTypes.NonPublicMethods
            | DynamicallyAccessedMemberTypes.PublicProperties
            | DynamicallyAccessedMemberTypes.NonPublicProperties
            | DynamicallyAccessedMemberTypes.PublicConstructors
            | DynamicallyAccessedMemberTypes.NonPublicConstructors;
        private const DynamicallyAccessedMemberTypes Members =
            Invocable
            | DynamicallyAccessedMemberTypes.PublicEvents
            | DynamicallyAccessedMemberTypes.NonPublicEvents
            | DynamicallyAccessedMemberTypes.PublicNestedTypes
            | DynamicallyAccessedMemberTypes.NonPublicNestedTypes;

        public static NullType Instance { get; } = new();

        public override Assembly Assembly => typeof(NullNode).Assembly;
        public override string? AssemblyQualifiedName => typeof(object).AssemblyQualifiedName;
        public override Type? BaseType => typeof(object).BaseType;
        public override string? FullName => typeof(NullType).FullName;
        public override Guid GUID => typeof(NullType).GUID;
        public override Module Module => typeof(NullType).Module;
        public override string? Namespace => typeof(NullType).Namespace;
        public override string Name => "Null";

        public override Type UnderlyingSystemType => typeof(object).UnderlyingSystemType;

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
            return typeof(object).Attributes;
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors
        )]
        protected override ConstructorInfo? GetConstructorImpl(
            BindingFlags bindingAttr,
            Binder? binder,
            CallingConventions callConvention,
            Type[]? types,
            ParameterModifier[]? modifiers
        )
        {
            return typeof(object).GetConstructor(bindingAttr, binder, callConvention, types ?? EmptyTypes, modifiers);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors
        )]
        public override ConstructorInfo[] GetConstructors(BindingFlags bindingAttr)
        {
            return typeof(object).GetConstructors(bindingAttr);
        }

        public override Type? GetElementType()
        {
            return typeof(object).GetElementType();
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicEvents | DynamicallyAccessedMemberTypes.NonPublicEvents
        )]
        public override EventInfo? GetEvent(string name, BindingFlags bindingAttr)
        {
            return typeof(object).GetEvent(name, bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicEvents | DynamicallyAccessedMemberTypes.NonPublicEvents
        )]
        public override EventInfo[] GetEvents(BindingFlags bindingAttr)
        {
            return typeof(object).GetEvents(bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields
        )]
        public override FieldInfo? GetField(string name, BindingFlags bindingAttr)
        {
            return typeof(object).GetField(name, bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields
        )]
        public override FieldInfo[] GetFields(BindingFlags bindingAttr)
        {
            return typeof(object).GetFields(bindingAttr);
        }

        [DynamicallyAccessedMembers(Members)]
        public override MemberInfo[] GetMembers(BindingFlags bindingAttr)
        {
            return typeof(object).GetMembers(bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods
        )]
        protected override MethodInfo? GetMethodImpl(
            string name,
            BindingFlags bindingAttr,
            Binder? binder,
            CallingConventions callConvention,
            Type[]? types,
            ParameterModifier[]? modifiers
        )
        {
            return typeof(object).GetMethod(name, bindingAttr, binder, callConvention, types ?? EmptyTypes, modifiers);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods
        )]
        public override MethodInfo[] GetMethods(BindingFlags bindingAttr)
        {
            return typeof(object).GetMethods(bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties
        )]
        public override PropertyInfo[] GetProperties(BindingFlags bindingAttr)
        {
            return typeof(object).GetProperties(bindingAttr);
        }

        [DynamicallyAccessedMembers(Invocable)]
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
            return typeof(object).InvokeMember(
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

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties
        )]
        protected override PropertyInfo? GetPropertyImpl(
            string name,
            BindingFlags bindingAttr,
            Binder? binder,
            Type? returnType,
            Type[]? types,
            ParameterModifier[]? modifiers
        )
        {
            return typeof(object).GetProperty(name, bindingAttr, binder, returnType, types ?? EmptyTypes, modifiers);
        }

        protected override bool HasElementTypeImpl()
        {
            return typeof(object).HasElementType;
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicNestedTypes | DynamicallyAccessedMemberTypes.NonPublicNestedTypes
        )]
        public override Type? GetNestedType(string name, BindingFlags bindingAttr)
        {
            return typeof(object).GetNestedType(name, bindingAttr);
        }

        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicNestedTypes | DynamicallyAccessedMemberTypes.NonPublicNestedTypes
        )]
        public override Type[] GetNestedTypes(BindingFlags bindingAttr)
        {
            return typeof(object).GetNestedTypes(bindingAttr);
        }

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)]
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)]
        public override Type? GetInterface(string name, bool ignoreCase)
        {
            return typeof(object).GetInterface(name, ignoreCase);
        }

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)]
        public override Type[] GetInterfaces()
        {
            return typeof(object).GetInterfaces();
        }

        public override object[] GetCustomAttributes(bool inherit)
        {
            return typeof(object).GetCustomAttributes(inherit);
        }

        public override object[] GetCustomAttributes(Type attributeType, bool inherit)
        {
            return typeof(object).GetCustomAttributes(attributeType, inherit);
        }

        public override bool IsDefined(Type attributeType, bool inherit)
        {
            return typeof(object).IsDefined(attributeType, inherit);
        }
    }
}
