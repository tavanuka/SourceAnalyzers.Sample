using SourceAnalyzers.Sample.Analyzers.Generators.Permissions;
using System.Reflection;

namespace SourceAnalyzers.Sample.Analyzers;

internal static class Templates
{
    public static readonly AssemblyName AssemblyName = typeof(PermissionsModuleGenerator).Assembly.GetName();

    //language=C#
    public static readonly string GeneratedCodeAttributeTemplate = $"""global::System.CodeDom.Compiler.GeneratedCodeAttribute("{AssemblyName.Name}", "{AssemblyName.Version}")""";
}