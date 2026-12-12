namespace Musoq.Runtime;

public interface IKnownCountRows<out T> : IQueryRows<T>
{
    int Count { get; }
}
