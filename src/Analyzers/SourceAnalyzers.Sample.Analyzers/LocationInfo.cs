using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace SourceAnalyzers.Sample.Analyzers;

/// <summary>
///     A value-equatable surrogate for <see cref="Location" />. Storing the raw <see cref="Location" /> (or a
///     <see cref="SyntaxNode" />) in an incremental model roots the syntax tree and breaks caching; this keeps
///     only primitives/structs and rebuilds the location at report time.
/// </summary>
internal readonly record struct LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    public Location ToLocation()
        => string.IsNullOrEmpty(FilePath)
            ? Location.None
            : Location.Create(FilePath, TextSpan, LineSpan);

    public static LocationInfo CreateFrom(Location location)
    {
        var lineSpan = location.GetLineSpan();
        return new LocationInfo(location.SourceTree?.FilePath ?? string.Empty, location.SourceSpan, lineSpan.Span);
    }
}