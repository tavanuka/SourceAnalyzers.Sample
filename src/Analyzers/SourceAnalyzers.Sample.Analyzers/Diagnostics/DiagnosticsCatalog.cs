using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace SourceAnalyzers.Sample.Analyzers.Diagnostics;

/// <summary>
///     Single source of truth for the generator/analyzer diagnostics: the descriptors live here, and each
///     rule exposes a factory that builds a ready-to-report <see cref="Diagnostic" /> from its arguments.
/// </summary>
internal static class DiagnosticsCatalog
{

    private static readonly DiagnosticDescriptor _mustBePartial = new(
        RuleIdentifiers.MustBePartial,
        "Permission module must be partial",
        "'{0}' is marked [PermissionsModule] but is not partial, so no permission members were generated",
        RuleCategories.DevwareDomain,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor NoPermissionsSelected = new(
        RuleIdentifiers.NoPermissionsSelected,
        "Permission module declares no permissions",
        "Permission module '{0}' selects no permissions; only the module key was generated",
        RuleCategories.DevwareDomain,
        DiagnosticSeverity.Warning,
        true);

    private static readonly DiagnosticDescriptor DuplicateModuleKey = new(
        RuleIdentifiers.DuplicateModuleKey,
        "Duplicate permission module key",
        "Module key '{0}' is declared by more than one permission module; keys must be unique",
        RuleCategories.DevwareDomain,
        DiagnosticSeverity.Warning,
        true);

    public static readonly DiagnosticDescriptor UnknownPermissionRule = new(
        RuleIdentifiers.UnknownPermission,
        "Unknown permission",
        "Permission '{0}' is not referenced in any of the permission modules; did you mean '{1}'?",
        RuleCategories.DevwareDomain,
        DiagnosticSeverity.Error,
        true);

    public static Diagnostic UnknownPermission(Location? location, string permissionName, string didYouMean, bool offerFix)
    {
        var properties = offerFix
            ? ImmutableDictionary<string, string?>.Empty.Add(PermissionDiagnosticProperties.Suggestion, didYouMean)
            : ImmutableDictionary<string, string?>.Empty;
        
        return Diagnostic.Create(UnknownPermissionRule,
            location,
            properties: properties,
            permissionName,
            didYouMean);
    }

    public static Diagnostic ClassMustBePartial(Location? location, string className)
        => Create(_mustBePartial, location, className);

    public static Diagnostic ModuleHasNoPermissions(Location? location, string moduleKey)
        => Create(NoPermissionsSelected, location, moduleKey);

    public static Diagnostic DuplicateModuleKeyDeclared(Location? location, string moduleKey)
        => Create(DuplicateModuleKey, location, moduleKey);

    private static Diagnostic Create(DiagnosticDescriptor descriptor, Location? location, params object?[] args)
        => Diagnostic.Create(descriptor, location ?? Location.None, args);
}