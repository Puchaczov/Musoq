using System.Collections.Generic;

namespace Musoq.Runtime;

public interface IQueryRows<out T> : IEnumerable<T> { }
