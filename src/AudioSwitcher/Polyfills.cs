// Small helpers for language features and APIs that .NET Framework 4.8 lacks.

namespace System.Runtime.CompilerServices
{
    // Enables C# records and init-only properties.
    internal static class IsExternalInit
    {
    }
}

namespace AudioSwitcher
{
    internal static class DictionaryExtensions
    {
        public static TValue? GetValueOrDefault<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, TKey key, TValue? fallback = default)
            where TKey : notnull =>
            dictionary.TryGetValue(key, out var value) ? value : fallback;
    }
}
