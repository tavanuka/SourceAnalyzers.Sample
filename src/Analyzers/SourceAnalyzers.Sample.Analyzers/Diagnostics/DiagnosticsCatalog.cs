using Microsoft.CodeAnalysis;

namespace SourceAnalyzers.Sample.Analyzers.Diagnostics;

/// <summary>
/// Single source of truth for the generator/analyzer diagnostics: the descriptors live here, and each
/// rule exposes a factory that builds a ready-to-report <see cref="Diagnostic"/> from its arguments.
/// </summary>
internal static class DiagnosticsCatalog
{
    private static readonly DiagnosticDescriptor MustBePartial = new(
        id: RuleIdentifiers.MustBePartial,
        title: "Permission module must be partial",
        messageFormat: "'{0}' is marked [PermissionsModule] but is not partial, so no permission members were generated",
        category: RuleCategories.DevwareDomain,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NoPermissionsSelected = new(
        id: RuleIdentifiers.NoPermissionsSelected,
        title: "Permission module declares no permissions",
        messageFormat: "Permission module '{0}' selects no permissions; only the module key was generated",
        category: RuleCategories.DevwareDomain,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DuplicateModuleKey = new(
        id: RuleIdentifiers.DuplicateModuleKey,
        title: "Duplicate permission module key",
        messageFormat: "Module key '{0}' is declared by more than one permission module; keys must be unique",
        category: RuleCategories.DevwareDomain,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static Diagnostic ClassMustBePartial(Location? location, string className)
        => Create(MustBePartial, location, className);

    public static Diagnostic ModuleHasNoPermissions(Location? location, string moduleKey)
        => Create(NoPermissionsSelected, location, moduleKey);

    public static Diagnostic DuplicateModuleKeyDeclared(Location? location, string moduleKey)
        => Create(DuplicateModuleKey, location, moduleKey);

    private static Diagnostic Create(DiagnosticDescriptor descriptor, Location? location, params object?[] args)
        => Diagnostic.Create(descriptor, location ?? Location.None, args);
}
