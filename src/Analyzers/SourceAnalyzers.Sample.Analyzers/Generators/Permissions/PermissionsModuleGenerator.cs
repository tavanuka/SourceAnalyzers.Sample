using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SourceAnalyzers.Sample.Analyzers.Generators.Permissions;

[Generator(LanguageNames.CSharp)]
internal sealed partial class PermissionsModuleGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "SourceAnalyzers.Sample.Generated.PermissionsModuleAttribute`1";
    #region IIncrementalGenerator Members

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static postInit => {
            postInit.AddSource("SampleAnalyzers.Generated.Permissions.g.cs",
                PermissionsModuleEnumFlags);
            postInit.AddSource(
                "SampleAnalyzers.Generated.PermissionsModuleAttribute.g.cs",
                PermissionsModuleAttribute);
        });

        var modules = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                // This should actually evaluate candidate.Modifiers.Any(SyntaxKind.PartialKeyword),
                // but for the sake of demonstration of diagnostics has been omitted.
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (context, _) => Extract(context))
            .Where(static model => model is not null)
            .Select(static (model, _) => model!.Value);

        context.RegisterSourceOutput(modules, action: static (context, model) => Execute(context, model));

        context.RegisterSourceOutput(
            modules.Collect(),
            action: static (context, models) => ReportDuplicateModuleKeys(context, models));

        // Aggregate catalog: the union of every module's keys, plus an ASP.NET Core policy-registration
        // extension emitted only when Microsoft.AspNetCore.Authorization is referenced by the consumer.
        var hasAuthorization = context.CompilationProvider.Select(
            static (compilation, _) => compilation.GetTypeByMetadataName(AuthorizationOptionsMetadataName) is not null);

        context.RegisterSourceOutput(
            modules.Collect().Combine(hasAuthorization),
            action: static (context, source) => EmitCatalog(context, (source.Left, source.Right)));
    }

    #endregion

    private static PermissionModuleModel? Extract(GeneratorAttributeSyntaxContext context)
    {
        Debug.Assert(context.TargetNode is ClassDeclarationSyntax);
        Debug.Assert(context.TargetSymbol is INamedTypeSymbol);
        Debug.Assert(!context.Attributes.IsEmpty);

        var declaration = Unsafe.As<ClassDeclarationSyntax>(context.TargetNode);
        var symbol = Unsafe.As<INamedTypeSymbol>(context.TargetSymbol);

        if (symbol.ContainingType is not null)
            return null;

        if (context.Attributes is not [{ AttributeClass.TypeArguments: [var moduleType] } moduleAttribute, ..])
            return null;

        if (moduleType is not INamedTypeSymbol { TypeKind: not TypeKind.Error } moduleSymbol)
            return null;

        var @namespace = symbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace
            ? containingNamespace.ToDisplayString()
            : null;

        var moduleKey = PermissionVocabulary.ReadModuleName(moduleAttribute) ?? moduleSymbol.Name.ToLowerInvariant();
        var permissions = PermissionVocabulary.ReadPermissions(moduleAttribute);
        var isPartial = declaration.Modifiers.Any(SyntaxKind.PartialKeyword);
        var location = LocationInfo.CreateFrom(declaration.Identifier.GetLocation());

        return new PermissionModuleModel(
            @namespace, symbol.Name, symbol.IsStatic, moduleKey, permissions, isPartial, location);
    }
}