using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

/// <summary>
///     Additional tests for Tables and Helpers with low coverage (Session 4 - Phase 2)
/// </summary>
[global::Musoq.Tests.Common.CultureTestClass]
public partial class SafeDataAccessTests : Musoq.Evaluator.Tests.Schema.Generic.GenericEntityTestBase
{
    #region Helper Classes

    private static ISchemaTable CreateVariableTable(ISchemaColumn[] columns, Type? metadata = null)
    {
        return new Musoq.Runtime.Tables.VariableTable(columns, metadata);
    }

    private sealed class TestSchemaColumn(string name, Type type, int index) : ISchemaColumn
    {
        public string ColumnName { get; } = name;
        public int ColumnIndex { get; } = index;
        public Type ColumnType { get; } = type;
        public Type SourceReadType { get; } = type;
        public EnumTypeDescriptor? EnumType => null;
    }

    #endregion
}
