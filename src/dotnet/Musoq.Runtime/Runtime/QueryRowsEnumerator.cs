using System.Collections;
using System.Collections.Generic;

namespace Musoq.Runtime;

internal sealed class QueryRowsEnumerator<T> : IEnumerator<T>
{
    private readonly IEnumerator<T> _inner;
    private readonly QueryRowsScope<T> _scope;
    private bool _finished;

    public QueryRowsEnumerator(IEnumerator<T> inner, QueryRowsScope<T> scope)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _scope = scope ?? throw new ArgumentNullException(nameof(scope));
    }

    public T Current => _inner.Current;

    object? IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (_finished)
            return false;

        try
        {
            if (_inner.MoveNext())
                return true;

            _finished = true;
            _inner.Dispose();
            _scope.Complete();
            return false;
        }
        catch (Exception ex)
        {
            if (!_finished)
            {
                _finished = true;
                try
                {
                    _inner.Dispose();
                }
                catch (Exception cleanup)
                {
                    ex.Data["RowEnumeration.Dispose"] = cleanup;
                }
            }

            try
            {
                _scope.Fail(ex);
            }
            catch (Exception callback)
            {
                ex.Data["RowEnumeration.OnException"] = callback;
            }

            throw ExecutionFailureConverter.Convert("RowEnumeration", ex);
        }
    }

    public void Reset()
    {
        throw new NotSupportedException();
    }

    public void Dispose()
    {
        if (_finished)
            return;

        _finished = true;
        try
        {
            _scope.DisposeEnumerator(_inner);
        }
        catch (Exception exception)
        {
            throw ExecutionFailureConverter.Convert("RowEnumeration", exception);
        }
    }
}
