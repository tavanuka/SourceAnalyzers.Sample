namespace SourceAnalyzers.Sample.Analyzers.Generators.Permissions;

internal sealed partial class PermissionsModuleGenerator
{
    #region Nested type: PermissionModuleModel

    internal readonly record struct PermissionModuleModel(
        string? Namespace,
        string ClassName,
        bool IsStatic,
        string ModuleKey,
        int Permissions,
        bool IsPartial,
        LocationInfo Location);

    #endregion
}