using Musoq.Runtime.Tables;

namespace Musoq.Evaluator.IR.Expressions;

public sealed record CteTableRef(string Name) : IrExpression(typeof(System.Collections.Generic.List<Row>));
