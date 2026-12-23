using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Shouldly.Analyzers;

/// <summary>
/// Fixes SHLDLY0003 by awaiting the assertion, where the function around it is already async. Making one async changes
/// what it returns, and its callers would have to await it too.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp), Shared]
public sealed class UnawaitedAssertionCodeFix : CodeFixProvider
{
    private const string Title = "Await the assertion";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(Rules.NotAwaited.Id);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || AssertionCall.Find(root, context.Span) is not { } assertion)
            return;

        // The whole of the discarded expression, which goes on after the assertion if there is a ConfigureAwait.
        ExpressionSyntax discarded = assertion;
        while (discarded.Parent is MemberAccessExpressionSyntax or InvocationExpressionSyntax or ConditionalAccessExpressionSyntax)
            discarded = (ExpressionSyntax)discarded.Parent;

        // Awaiting one of these throws when the value is null, or doesn't compile. SHLDLY0002's fix comes first.
        if (discarded is ConditionalAccessExpressionSyntax)
            return;

        var function = discarded.Ancestors().FirstOrDefault(node =>
            node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or MemberDeclarationSyntax or AccessorDeclarationSyntax);
        if (function is null || !CanAwait(function) || discarded.Ancestors().TakeWhile(node => node != function).Any(node => node is LockStatementSyntax))
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(
                    discarded,
                    SyntaxFactory.AwaitExpression(discarded.WithoutTrivia()).WithTriviaFrom(discarded)))),
                equivalenceKey: Title),
            context.Diagnostics);
    }

    private static bool CanAwait(SyntaxNode function) => function switch
    {
        GlobalStatementSyntax => true,
        AnonymousFunctionExpressionSyntax lambda => lambda.AsyncKeyword != default,
        LocalFunctionStatementSyntax local => local.Modifiers.Any(SyntaxKind.AsyncKeyword),
        MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
        _ => false
    };
}
