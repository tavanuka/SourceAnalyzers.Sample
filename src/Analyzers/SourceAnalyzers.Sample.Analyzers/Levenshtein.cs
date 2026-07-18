using System;
using System.Collections.Generic;

namespace SourceAnalyzers.Sample.Analyzers;

/// <summary>
///     Provides methods to compute the Levenshtein distance between sequences.
/// </summary>
internal static class Levenshtein
{
    public static int TwoRow(string source, string target)
        => TwoRow(source.AsSpan(), target.AsSpan());

    public static int TwoRow<T>(ReadOnlySpan<T> source, ReadOnlySpan<T> target, IEqualityComparer<T>? comparer = null)
    {
        comparer ??= EqualityComparer<T>.Default;

        if (source.Length == 0)
            return target.Length;

        if (target.Length == 0)
            return source.Length;

        var previous = new int[target.Length + 1];
        var current = new int[target.Length + 1];

        for (var j = 0; j <= target.Length; j++)
            previous[j] = j;
        for (var i = 1; i <= source.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= target.Length; j++)
            {
                var cost = comparer.Equals(source[i - 1], target[j - 1])
                    ? 0
                    : 1;
                current[j] = Math.Min(
                    Math.Min(
                        current[j - 1] + 1,
                        previous[j] + 1),
                    previous[j - 1] + cost
                );
            }
            (previous, current) = (current, previous);
        }
        return previous[target.Length];
    }
}