using System.Diagnostics.CodeAnalysis;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    [DoesNotReturn]
    public static bool ThrowScalarSubqueryCardinalityViolation()
    {
        throw new Musoq.Plugins.ScalarSubqueryCardinalityException();
    }
}
