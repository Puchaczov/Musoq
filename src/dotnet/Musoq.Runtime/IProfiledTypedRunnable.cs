namespace Musoq.Runtime;

public interface IProfiledTypedRunnable<TOut>
{
    TypedQueryProfileResult<TOut> RunWithProfile(TypedQueryRunOptions options);
}
