using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Abstractions.Types;

namespace Musoq.Abstractions.Tests;

[TestClass]
public sealed class SqlNullTypeTests
{
    [TestMethod]
    public void OnlyUntypedNullAndItsSignatureRepresentSqlNull()
    {
        Assert.IsTrue(SqlNullType.IsNull(SqlNullType.Instance));
        Assert.IsTrue(SqlNullType.IsNull(typeof(SqlNullType)));
        Assert.IsFalse(SqlNullType.IsNull(null));
        Assert.IsFalse(SqlNullType.IsNull(typeof(DBNull)));
        Assert.IsFalse(SqlNullType.IsNull(typeof(object)));
        Assert.IsFalse(SqlNullType.IsNull(typeof(int?)));
    }
}
