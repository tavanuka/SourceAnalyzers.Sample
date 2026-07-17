using Microsoft.CodeAnalysis;
using SourceAnalyzers.Sample.Analyzers.Diagnostics;
using System;
using System.Collections.Immutable;
using System.Linq;

namespace SourceAnalyzers.Sample.Analyzers.Generators.Permissions;

internal sealed partial class PermissionsModuleGenerator
{
    private static void Execute(SourceProductionContext context, PermissionModuleModel model)
    {
        if (!model.IsPartial)
        {
            context.ReportDiagnostic(DiagnosticsCatalog.ClassMustBePartial(model.Location.ToLocation(), model.ClassName));
            return;
        }

        if (model.Permissions == 0)
            context.ReportDiagnostic(DiagnosticsCatalog.ModuleHasNoPermissions(model.Location.ToLocation(), model.ModuleKey));

        context.AddSource(HintName(model), Emit(model));
    }

    private static void ReportDuplicateModuleKeys(
        SourceProductionContext context,
        ImmutableArray<PermissionModuleModel> models)
    {
        // Only partial modules produce output, so only they can collide.
        var collidingGroups = models
            .Where(static model => model.IsPartial)
            .GroupBy(static model => model.ModuleKey, StringComparer.Ordinal)
            .Where(static group => group.Count() > 1);

        foreach (var group in collidingGroups)
            foreach (var model in group)
                context.ReportDiagnostic(DiagnosticsCatalog.DuplicateModuleKeyDeclared(model.Location.ToLocation(), model.ModuleKey));
    }
}