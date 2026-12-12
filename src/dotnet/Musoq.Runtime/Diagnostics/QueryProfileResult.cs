using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Diagnostics;

public sealed record QueryProfileResult(Table Result, QueryProfileSnapshot Profile, string ProfileText);
