using System.Collections.Generic;

namespace SourceAnalyzers.Sample.Analyzers;

internal static class PermissionSuggestion
{
    public static (string Key, int Distance)? FindClosest(string value, IEnumerable<string> candidates)
    {
        string? best = null;
        var bestDistance = int.MaxValue;

        foreach (var candidate in candidates)
        {
            var distance = Levenshtein.TwoRow(value, candidate);
            if (distance >= bestDistance)
                continue;

            best = candidate;
            bestDistance = distance;
        }

        return best is null 
            ? null 
            : (best, bestDistance);
    }
}