using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceAnalyzers.Sample.Analyzers.Diagnostics;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace SourceAnalyzers.Sample.CodeFixers.Permissions;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnknownPermissionCodeFix)), Shared]
internal sealed class UnknownPermissionCodeFix : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIdentifiers.UnknownPermission];
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = context.Diagnostics[0];

        if (!diagnostic.Properties.TryGetValue(PermissionDiagnosticProperties.Suggestion, out var suggestion) || string.IsNullOrEmpty(suggestion))
            return;
        
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root?.FindNode(diagnostic.Location.SourceSpan) is not LiteralExpressionSyntax literal)
            return;
        
        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Change to '{suggestion}'",
                createChangedDocument: ct => ReplaceAsync(context.Document, literal, suggestion!, ct),
                equivalenceKey: nameof(UnknownPermissionCodeFix)),
            diagnostic);

    }
    private static async Task<Document> ReplaceAsync(Document contextDocument, LiteralExpressionSyntax literal, string suggestion, CancellationToken ct)
    {
        var root = await contextDocument.GetSyntaxRootAsync(ct).ConfigureAwait(false);
        if (root is null)
            return contextDocument;
        
        var newLiteral = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(suggestion))
            .WithTriviaFrom(literal);
        
        return contextDocument.WithSyntaxRoot(root.ReplaceNode(literal, newLiteral));
    }
}