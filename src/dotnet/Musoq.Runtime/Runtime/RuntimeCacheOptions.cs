namespace Musoq.Runtime;

internal static class RuntimeCacheOptions
{
    public const int PatternCacheSize = 512;

    public const int XmlDocumentationCacheSize = 128;

    public const int CastableTypeCacheSize = 512;

    public static readonly TimeSpan DefaultRegexTimeout = TimeSpan.FromSeconds(2);
}
