using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using SourceAnalyzers.Sample.Analyzers.Diagnostics;
using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;

namespace SourceAnalyzers.Sample.Analyzers.Analyzers.Permissions;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class UnknownPermissionAnalyzer : DiagnosticAnalyzer
{
    private const int MaxSuggestionDistance = 2;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticsCatalog.UnknownPermissionRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var permissionsAttribute = context.Compilation.GetTypeByMetadataName("SourceAnalyzers.Sample.Generated.PermissionsModuleAttribute`1");
        if (permissionsAttribute is null)
            return;

        var authorizeAttribute = context.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Authorization.AuthorizeAttribute");

        // Value store of the currently compiled assembly's permissions
        var validKeys = new Lazy<ImmutableHashSet<string>>(
            valueFactory: () => BuildValidKeys(context.Compilation, permissionsAttribute),
            LazyThreadSafetyMode.ExecutionAndPublication
        );

        // Skip analysis if the attribute is not present -> otherwise analyse
        if (authorizeAttribute is not null)
            context.RegisterSyntaxNodeAction(
                action: nodeContext => AnalyzeAuthorizeAttribute(nodeContext, validKeys.Value, authorizeAttribute),
                SyntaxKind.Attribute);

        context.RegisterOperationAction(
            action: opContext => AnalyzeInvocation(opContext, validKeys.Value),
            OperationKind.Invocation);
    }

    private static bool IsAuthorizeAttribute(INamedTypeSymbol? attributeType, INamedTypeSymbol authorizeAttribute)
    {
        // Subclassing -> check the inheritance chain
        for (var type = attributeType; type is not null; type = type.BaseType)
            if (SymbolEqualityComparer.Default.Equals(type, authorizeAttribute))
                return true;
        return false;
    }

    private static void AnalyzeAuthorizeAttribute(SyntaxNodeAnalysisContext nodeContext, ImmutableHashSet<string> validKeysValue, INamedTypeSymbol authorizeAttribute)
    {
        if (validKeysValue.IsEmpty)
            return;

        var attribute = (AttributeSyntax)nodeContext.Node;
        var attributeType = nodeContext.SemanticModel
            .GetSymbolInfo(attribute, nodeContext.CancellationToken).Symbol?.ContainingType;

        if (!IsAuthorizeAttribute(attributeType, authorizeAttribute))
            return;

        if (attribute.ArgumentList is null)
            return;
        
        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.NameEquals?.Name.Identifier.Text != "Policy")
                continue;
            
            var constant = nodeContext.SemanticModel.GetConstantValue(argument.Expression, nodeContext.CancellationToken);
            if (constant is not { HasValue: true, Value: string key } || validKeysValue.Contains(key))
                continue;

            var location = argument.Expression.GetLocation();
            if (PermissionSuggestion.FindClosest(key, validKeysValue) is not {} closest)
                return;
            nodeContext.ReportDiagnostic(DiagnosticsCatalog.UnknownPermission(location, key, closest.Key, closest.Distance <= MaxSuggestionDistance));
        }
    }

    [SuppressMessage("Major Code Smell", "S3267:Loops should be simplified with LINQ expressions", Justification = "Hot analyzer callback — avoid per-invocation LINQ iterator/delegate allocations")]
    private static void AnalyzeInvocation(OperationAnalysisContext opContext, ImmutableHashSet<string> validKeysValue)
    {
        if (validKeysValue.IsEmpty)
            return;

        var invocation = (IInvocationOperation)opContext.Operation;

        if (invocation.TargetMethod.Name is not ("RequirePermission" or "HasPermission"))
            return;

        foreach (var argument in invocation.Arguments)
        {
            if (argument.Value.ConstantValue is not
                    { HasValue: true, Value: string key } || validKeysValue.Contains(key))
                continue;
            if (PermissionSuggestion.FindClosest(key, validKeysValue) is not {} closest)
                return;

            var location = argument.Value.Syntax.GetLocation();
            opContext.ReportDiagnostic(DiagnosticsCatalog.UnknownPermission(location, key, closest.Key, closest.Distance <= MaxSuggestionDistance));
        }
    }

    private static ImmutableHashSet<string> BuildValidKeys(Compilation compilation, INamedTypeSymbol permissionsAttribute)
    {
        var builder = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);

        foreach (var namedTypeSymbol in compilation.GetSymbolsWithName(predicate: static _ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>())
        {
            var marker = namedTypeSymbol.GetAttributes()
                .FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass?.OriginalDefinition, permissionsAttribute));

            if (marker is null)
                continue;

            builder.UnionWith(PermissionVocabulary.DeriveKeys(marker));
        }
        return builder.ToImmutable();
    }
}