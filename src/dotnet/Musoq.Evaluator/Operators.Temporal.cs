namespace Musoq.Evaluator;

public partial class Operators
{
    // C# supplies timestamp + duration. These overloads retain SQL operand evaluation order for duration + timestamp.
    public static DateTime AddDuration(TimeSpan duration, DateTime timestamp) => timestamp + duration;

    public static DateTime? AddDuration(TimeSpan? duration, DateTime? timestamp) => timestamp + duration;

    public static DateTimeOffset AddDuration(TimeSpan duration, DateTimeOffset timestamp) => timestamp + duration;

    public static DateTimeOffset? AddDuration(TimeSpan? duration, DateTimeOffset? timestamp) => timestamp + duration;
}
