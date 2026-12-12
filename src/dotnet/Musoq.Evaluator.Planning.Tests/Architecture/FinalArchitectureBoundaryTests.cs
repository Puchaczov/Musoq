using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.CompilerServices;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Execution;
using Musoq.Evaluator.IR.Execution.Lowering.Coordinators;
using Musoq.Evaluator.Visitors;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests.Architecture;

[TestClass]
public sealed class FinalArchitectureBoundaryTests
{
    [TestMethod]
    public void PhysicalLoweringFacade_ShouldOwnCompositionAndBoundedDispatchInventory()
    {
        var builderField = CompilerContractSymbols
            .For(typeof(PhysicalToExecutionPlanBuilder))
            .GetField("_physicalLoweringFacade", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(builderField);
        Assert.IsTrue(
            SymbolEqualityComparer.Default.Equals(
                CompilerContractSymbols.For(typeof(PhysicalLoweringFacade)),
                builderField!.FieldType
            )
        );

        var facadeMethods = CompilerContractSymbols
            .For(typeof(PhysicalLoweringFacade))
            .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(static method =>
                SymbolEqualityComparer.Default.Equals(
                    method.DeclaringType,
                    CompilerContractSymbols.For(typeof(PhysicalLoweringFacade))
                ) && !method.IsSpecialName
            )
            .ToArray();
        Assert.IsLessThanOrEqualTo(3, facadeMethods.Length);

        var trace = new LoweringDispatchTrace();
        trace.Exercise();
        CollectionAssert.AreEqual(LoweringDispatchTrace.ExpectedPlanOrder, trace.PlanCalls.ToArray());
        CollectionAssert.AreEqual(LoweringDispatchTrace.ExpectedTableOrder, trace.TableCalls.ToArray());
        CollectionAssert.AreEqual(
            LoweringDispatchTrace.ExpectedPlanOrder,
            PhysicalLoweringDispatchFacade.PlanLoweringDescriptorNames.ToArray()
        );
        CollectionAssert.AreEqual(
            LoweringDispatchTrace.ExpectedTableOrder,
            PhysicalLoweringDispatchFacade.TableLoweringDescriptorNames.ToArray()
        );
    }

    [TestMethod]
    public void LoweringCoordinators_ShouldBeTopLevelAndNotDependOnTheBuilder()
    {
        var assembly = CompilerContractSymbols.For(typeof(PhysicalToExecutionPlanBuilder)).Assembly;
        var coordinators = assembly
            .GetTypes()
            .Where(static type =>
                type.Namespace?.StartsWith("Musoq.Evaluator.IR.Execution.Lowering", StringComparison.Ordinal) == true
                && type.MetadataName.Contains("Lowerer", StringComparison.Ordinal)
            )
            .ToArray();

        Assert.IsNotEmpty(coordinators);
        Assert.IsTrue(coordinators.All(static type => !type.IsNested));

        var builderType = CompilerContractSymbols.For(typeof(PhysicalToExecutionPlanBuilder));
        var nestedLowerers = builderType
            .GetNestedTypes(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(static type =>
                type.MetadataName.Contains("Lower", StringComparison.Ordinal)
                || type.MetadataName.Contains("Coordinator", StringComparison.Ordinal)
            )
            .ToArray();
        Assert.IsEmpty(nestedLowerers.Select(static type => type.FullName).ToArray());

        var forbiddenBuilderDependencies = coordinators
            .SelectMany(type =>
                GetDirectMemberTypes(type)
                    .Where(memberType => SymbolEqualityComparer.Default.Equals(memberType, builderType))
                    .Select(_ => type.FullName!)
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        Assert.IsEmpty(forbiddenBuilderDependencies);
    }

    [TestMethod]
    public void AggregateAndWindowLowerers_ShouldNotDependOnPhysicalLoweringImplementation()
    {
        var engineType = CompilerContractSymbols.For(typeof(PhysicalLoweringImplementation));
        var lowererTypes = new[]
        {
            CompilerContractSymbols.For(typeof(AggregatePlanLowerer)),
            CompilerContractSymbols.For(typeof(WindowPlanLowerer)),
        };

        var dependencies = lowererTypes
            .SelectMany(type =>
                GetDirectMemberTypes(type)
                    .Where(memberType => SymbolEqualityComparer.Default.Equals(memberType, engineType))
                    .Select(_ => type.FullName!)
            )
            .ToArray();

        Assert.IsEmpty(dependencies);
        Assert.IsNull(
            engineType.GetMethod("BuildAggregateOnlyPipeline", BindingFlags.Instance | BindingFlags.NonPublic)
        );
        Assert.IsNull(
            engineType.GetMethod("BuildSingleKeyAggregatePipeline", BindingFlags.Instance | BindingFlags.NonPublic)
        );
        Assert.IsNull(
            engineType.GetMethod("BuildValueTupleAggregatePipeline", BindingFlags.Instance | BindingFlags.NonPublic)
        );
        Assert.IsNull(engineType.GetMethod("BuildWindowPipeline", BindingFlags.Instance | BindingFlags.NonPublic));
    }

    [TestMethod]
    public void PhysicalDomainLowerers_ShouldDependOnTypedDomainContracts()
    {
        var engineType = CompilerContractSymbols.For(typeof(PhysicalLoweringImplementation));
        var lowererTypes = new[]
        {
            CompilerContractSymbols.For(typeof(JoinPlanLowerer)),
            CompilerContractSymbols.For(typeof(CtePlanLowerer)),
            CompilerContractSymbols.For(typeof(PipelinePlanLowerer)),
            CompilerContractSymbols.For(typeof(MultiStatementPlanLowerer)),
            CompilerContractSymbols.For(typeof(DescPlanLowerer)),
        };

        var directDependencies = lowererTypes
            .SelectMany(type =>
                GetDirectMemberTypes(type)
                    .Where(memberType =>
                        SymbolEqualityComparer.Default.Equals(memberType, engineType)
                        || memberType.IsAssignableTo(CompilerContractSymbols.For(typeof(Delegate)))
                    )
                    .Select(_ => type.FullName!)
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.IsEmpty(directDependencies);
        Assert.IsTrue(
            lowererTypes.All(static type =>
                type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Single()
                    .GetParameters()
                    .Single()
                    .ParameterType.IsInterface
            )
        );
    }

    [TestMethod]
    public void LoweringState_ShouldBeImmutableAndSplitByResponsibility()
    {
        var scopeType = CompilerContractSymbols.For(typeof(LoweringScope));
        var mutableFields = scopeType
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(static field => !field.IsInitOnly && !field.IsLiteral)
            .ToArray();
        var writableProperties = scopeType
            .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(static property => property.SetMethod is not null)
            .ToArray();

        Assert.IsEmpty(mutableFields);
        Assert.IsEmpty(writableProperties);
        Assert.IsNotNull(CompilerContractSymbols.For(typeof(PhysicalLoweringFacts)));
        Assert.IsNotNull(CompilerContractSymbols.For(typeof(CteLoweringContext)));
        Assert.IsNotNull(CompilerContractSymbols.For(typeof(DirectTableLoweringContext)));
        Assert.IsNotNull(CompilerContractSymbols.For(typeof(RecursiveCteLoweringContext)));
    }

    [TestMethod]
    public void CSharpRenderingTypes_ShouldNotReferencePlanningOrLoweringContracts()
    {
        var assembly = CompilerContractSymbols.For(typeof(ExecutionCSharpRenderer)).Assembly;
        var forbidden = assembly
            .GetTypes()
            .Where(static type =>
                type.Namespace?.StartsWith("Musoq.Targets.CSharpClr", StringComparison.Ordinal) == true
            )
            .SelectMany(type =>
                GetDirectMemberTypes(type)
                    .Where(IsPlanningOrLoweringType)
                    .Select(memberType => $"{type.FullName} -> {memberType.FullName}")
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.IsEmpty(
            forbidden,
            "C# rendering must consume execution contracts, not planning or lowering implementation types."
        );
    }

    [TestMethod]
    public void NodeDefinitionInventory_ShouldBeTheOnlyNodeMetadataSource()
    {
        var definitions = ExecutionNodeDefinitionCatalog.Definitions;
        var definitionTypes = definitions.Select(static definition => definition.NodeType).ToArray();
        var definitionIds = definitions.Select(static definition => definition.OperationId).ToArray();

        Assert.HasCount(definitionTypes.Length, definitionTypes.Distinct().ToArray());
        Assert.HasCount(definitionIds.Length, definitionIds.Distinct().ToArray());
        Assert.IsTrue(definitionIds.All(ExecutionOperationCatalog.AllOperationIds.Contains));

        CollectionAssert.AreEqual(
            definitionTypes,
            ExecutionNodeRegistry.Descriptors.Select(static descriptor => descriptor.NodeType).ToArray()
        );
        CollectionAssert.AreEqual(
            definitions.Select(static definition => definition.RendererFamily).ToArray(),
            ExecutionNodeRegistry.Descriptors.Select(static descriptor => descriptor.RendererFamily).ToArray()
        );
        CollectionAssert.AreEquivalent(definitionTypes, ExecutionOperationCatalog.RegisteredNodeTypes.ToArray());
    }

    [TestMethod]
    public void PortableExecutionContracts_ShouldNotExposeClrReflectionOrObjectSidecars()
    {
        Assert.IsNull(
            CompilerContractSymbols
                .For(typeof(ExecutionTypeRef))
                .GetProperty("ClrType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        );
        Assert.IsNull(
            CompilerContractSymbols
                .For(typeof(ExecutionCallableRef))
                .GetProperty("ClrMethod", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        );

        var forbidden = new[]
        {
            CompilerContractSymbols.For(typeof(ExecutionPlan)),
            CompilerContractSymbols.For(typeof(ExecutionNode)),
            CompilerContractSymbols.For(typeof(ExecutionExpression)),
        }
            .SelectMany(type =>
                type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .SelectMany(property =>
                        ExpandType(property.PropertyType)
                            .Where(IsClrSidecarType)
                            .Select(memberType => $"{type.FullName}.{property.MetadataName}: {memberType.FullName}")
                    )
            )
            .ToArray();

        Assert.IsEmpty(forbidden);
    }

    [TestMethod]
    public void RuntimeCaches_ShouldUseBoundedContractsAndExplicitOwnership()
    {
        var cacheFields = new[]
        {
            CompilerContractSymbols
                .For(typeof(EvaluationHelper))
                .GetField("XmlDocCache", BindingFlags.Static | BindingFlags.NonPublic),
            CompilerContractSymbols
                .For(typeof(Musoq.Runtime.RuntimeTypeNames))
                .GetField("CastableTypeCache", BindingFlags.Static | BindingFlags.NonPublic),
            CompilerContractSymbols
                .For(typeof(BuildMetadataAndInferTypesVisitorUtilities))
                .GetField("HasIndexerCache", BindingFlags.Static | BindingFlags.NonPublic),
            CompilerContractSymbols
                .For(typeof(BuildMetadataAndInferTypesVisitorUtilities))
                .GetField("IsIndexableCache", BindingFlags.Static | BindingFlags.NonPublic),
            CompilerContractSymbols
                .For(typeof(BuildMetadataAndInferTypesVisitorUtilities))
                .GetField("TypeHintAttributeCache", BindingFlags.Static | BindingFlags.NonPublic),
        };

        Assert.IsTrue(
            cacheFields.All(static field =>
                field is not null
                && field.FieldType.IsGenericType
                && (
                    SymbolEqualityComparer.Default.Equals(
                        field.FieldType.GetGenericTypeDefinition(),
                        CompilerContractSymbols.For(typeof(BoundedRuntimeCache<,>))
                    )
                    || SymbolEqualityComparer.Default.Equals(
                        field.FieldType.GetGenericTypeDefinition(),
                        CompilerContractSymbols.For(typeof(WeakTypeRuntimeCache<>))
                    )
                )
            )
        );

        var metadataCacheField = CompilerContractSymbols
            .For(typeof(DefaultMetadataReferenceCache))
            .GetField("_cache", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(metadataCacheField);
        Assert.IsTrue(
            SymbolEqualityComparer.Default.Equals(
                CompilerContractSymbols.For(typeof(BoundedRuntimeCache<,>)),
                metadataCacheField!.FieldType.GetGenericTypeDefinition()
            )
        );
    }

    private static IEnumerable<ITypeSymbol> GetDirectMemberTypes(ITypeSymbol type)
    {
        foreach (
            var field in type.GetFields(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
            )
        )
        {
            foreach (var memberType in ExpandType(field.FieldType))
                yield return memberType;
        }

        foreach (
            var property in type.GetProperties(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
            )
        )
        {
            foreach (var memberType in ExpandType(property.PropertyType))
                yield return memberType;
        }

        foreach (
            var constructor in type.GetConstructors(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
            )
        )
        {
            foreach (var parameter in constructor.GetParameters())
            {
                foreach (var memberType in ExpandType(parameter.ParameterType))
                    yield return memberType;
            }
        }

        foreach (
            var method in type.GetMethods(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
            )
        )
        {
            foreach (var memberType in ExpandType(method.ReturnType))
                yield return memberType;

            foreach (var parameter in method.GetParameters())
            {
                foreach (var memberType in ExpandType(parameter.ParameterType))
                    yield return memberType;
            }
        }
    }

    private static IEnumerable<ITypeSymbol> ExpandType(ITypeSymbol type)
    {
        yield return type;

        if (type.IsArray || type.IsPointer)
        {
            foreach (var nested in ExpandType(type.GetElementType()!))
                yield return nested;
        }

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var nested in ExpandType(argument))
                    yield return nested;
            }
        }
    }

    private static bool IsPlanningOrLoweringType(ITypeSymbol type)
    {
        return type.Namespace?.StartsWith("Musoq.Evaluator.IR.Planning", StringComparison.Ordinal) == true
            || type.Namespace?.StartsWith("Musoq.Evaluator.IR.Execution.Lowering", StringComparison.Ordinal) == true;
    }

    private static bool IsClrSidecarType(ITypeSymbol type)
    {
        return SymbolEqualityComparer.Default.Equals(type, CompilerContractSymbols.For(typeof(Type)))
            || SymbolEqualityComparer.Default.Equals(type, CompilerContractSymbols.For(typeof(object)))
            || CompilerContractSymbols.For(typeof(MemberInfo)).IsAssignableFrom(type)
            || CompilerContractSymbols.For(typeof(Assembly)).IsAssignableFrom(type);
    }
}
