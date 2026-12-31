using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Shouldly.Analyzers;

/// <summary>
/// Fixes SHLDLY1001, <c>person?.Name.ShouldBe("Homer")</c>, with either
/// <c>person.ShouldNotBeNull().Name.ShouldBe("Homer")</c> or <c>(person?.Name).ShouldBe("Homer")</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp), Shared]
public sealed class SkippedAssertionCodeFix : CodeFixProvider
{
    private const string AssertNotNullTitle = "Assert that the value is not null first";
    private const string AlwaysAssertTitle = "Run the assertion when the value is null too";

    private static readonly FixAllProvider FixAll = FixAllProvider.Create(
        FixDocumentAsync,
        ImmutableArray.Create(FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution,
            FixAllScope.ContainingMember, FixAllScope.ContainingType));

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(Rules.SkippedByNullConditional.Id);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => FixAll;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null || AssertionCall.Find(root, context.Span) is not { } assertion ||
            GetFixes(assertion, model, context.CancellationToken) is not { } fixes)
            return;

        Register(AssertNotNullTitle, fixes.AssertNotNull);
        if (fixes.AlwaysAssert is { } alwaysAssert)
            Register(AlwaysAssertTitle, alwaysAssert);

        void Register(string title, ExpressionSyntax replacement) => context.RegisterCodeFix(
            CodeAction.Create(
                title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(fixes.Access, replacement.WithTriviaFrom(fixes.Access)))),
                equivalenceKey: title),
            context.Diagnostics);
    }

    private static (ConditionalAccessExpressionSyntax Access, ExpressionSyntax AssertNotNull, ExpressionSyntax? AlwaysAssert)? GetFixes(
        InvocationExpressionSyntax assertion, SemanticModel model, CancellationToken cancellationToken)
    {
        var accesses = NullConditionalChain.Around(assertion);
        if (accesses.Count == 0)
            return null;

        var assertNotNull = AssertNotNull(accesses, assertion, model, cancellationToken);

        // The two are the same for person?.ShouldNotBeNull().
        var alwaysAssert = AlwaysAssert(accesses, assertion, model);
        if (alwaysAssert is not null && alwaysAssert.IsEquivalentTo(assertNotNull))
            alwaysAssert = null;

        return (accesses[0], assertNotNull, alwaysAssert);
    }

    private static async Task<Document?> FixDocumentAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        var cancellationToken = context.CancellationToken;
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
            return document;

        var assertionsByChain = new Dictionary<ConditionalAccessExpressionSyntax, HashSet<InvocationExpressionSyntax>>();
        foreach (var diagnostic in diagnostics)
        {
            if (AssertionCall.Find(root, diagnostic.Location.SourceSpan) is not { } assertion ||
                NullConditionalChain.Around(assertion) is not { Count: > 0 } accesses)
                continue;

            if (!assertionsByChain.TryGetValue(accesses[0], out var assertions))
                assertionsByChain.Add(accesses[0], assertions = []);

            assertions.Add(assertion);
        }

        if (assertionsByChain.Count == 0)
            return document;

        // Fix nested chains before their parents and process assertions in a shared chain from left to right.
        // Each step can change the following assertion's receiver, so bind it again before fixing it.
        var batches = assertionsByChain.SelectMany(pair =>
        {
            var depth = pair.Key.Ancestors().OfType<ConditionalAccessExpressionSyntax>().Count(assertionsByChain.ContainsKey);
            return pair.Value.OrderBy(assertion => assertion.Span.End)
                .Select((assertion, position) => (Assertion: assertion, Depth: depth, Position: position));
        }).GroupBy(entry => (entry.Depth, entry.Position))
            .OrderByDescending(group => group.Key.Depth)
            .ThenBy(group => group.Key.Position);
        document = document.WithSyntaxRoot(root.TrackNodes(assertionsByChain.Values.SelectMany(assertions => assertions)));

        foreach (var batch in batches)
        {
            root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (root is null || model is null)
                return document;

            var replacements = new Dictionary<ConditionalAccessExpressionSyntax, ExpressionSyntax>();
            foreach (var entry in batch)
            {
                if (root.GetCurrentNode(entry.Assertion) is not { } assertion ||
                    GetFixes(assertion, model, cancellationToken) is not { } fixes)
                    continue;

                var replacement = context.CodeActionEquivalenceKey switch
                {
                    AssertNotNullTitle => fixes.AssertNotNull,
                    AlwaysAssertTitle => fixes.AlwaysAssert,
                    _ => null
                };

                if (replacement is not null)
                    replacements.Add(fixes.Access, replacement.WithTriviaFrom(fixes.Access));
            }

            if (replacements.Count > 0)
                document = document.WithSyntaxRoot(root.ReplaceNodes(replacements.Keys, (original, _) => replacements[original]));
        }

        return document;
    }

    /// <summary>
    /// <c>a?.B?.C.ShouldBe(1)</c> to <c>a.ShouldNotBeNull().B.ShouldNotBeNull().C.ShouldBe(1)</c>, without the
    /// <c>ShouldNotBeNull</c> for a value that is known not to be null, or when that is the assertion itself. A
    /// <see cref="Nullable{T}"/> always gets one, because that is what unwraps it.
    /// </summary>
    private static ExpressionSyntax AssertNotNull(
        List<ConditionalAccessExpressionSyntax> accesses,
        InvocationExpressionSyntax assertion,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var isShouldNotBeNull = assertion.Expression is MemberBindingExpressionSyntax { Name.Identifier.ValueText: "ShouldNotBeNull" };

        // Decided up front, because the model only knows the nodes of the original tree.
        var asserts = accesses.ConvertAll(access =>
            (!SkippedAssertionAnalyzer.IsNeverNull(access.Expression, model, cancellationToken)
             || model.GetTypeInfo(access.Expression, cancellationToken).Type is { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            && !(isShouldNotBeNull && access == accesses[accesses.Count - 1]));

        // Each access is the whole of what follows the one before it, so rewriting one leaves the next at the top.
        ExpressionSyntax rewritten = accesses[0];
        foreach (var assert in asserts)
        {
            var access = (ConditionalAccessExpressionSyntax)rewritten;
            var value = access.Expression;
            if (assert)
            {
                value = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            value.WithoutTrailingTrivia(),
                            SyntaxFactory.IdentifierName("ShouldNotBeNull")))
                    .WithTrailingTrivia(value.GetTrailingTrivia());
            }

            rewritten = ApplyTo(value, access);
        }

        return rewritten;
    }

    /// <summary>
    /// <c>a?.B?.C.ShouldBe(1)</c> to <c>(a?.B?.C).ShouldBe(1)</c>, and <c>a?.ShouldBe(1)</c> to <c>a.ShouldBe(1)</c>.
    /// Null when Shouldly doesn't have the assertion for a value that can be null, such as <c>ShouldBePositive</c> for
    /// an <c>int?</c>. The call either doesn't compile then, or finds an extension method of someone else's.
    /// </summary>
    private static ExpressionSyntax? AlwaysAssert(
        List<ConditionalAccessExpressionSyntax> accesses,
        InvocationExpressionSyntax assertion,
        SemanticModel model)
    {
        var last = accesses[accesses.Count - 1];
        ExpressionSyntax rewritten, call;
        if (assertion.Expression is MemberAccessExpressionSyntax { Expression: var checkedPart })
        {
            var value = Parenthesize(accesses[0].ReplaceNode(last.WhenNotNull, checkedPart.WithoutTrailingTrivia()))
                .WithTrailingTrivia(checkedPart.GetTrailingTrivia());
            rewritten = last.WhenNotNull.ReplaceNode(checkedPart, value);
            call = assertion.ReplaceNode(checkedPart, value);
        }
        else
        {
            var value = accesses.Count == 1
                ? last.Expression
                : Parenthesize(accesses[0].ReplaceNode(last, last.Expression.WithoutTrailingTrivia())).WithTrailingTrivia(last.Expression.GetTrailingTrivia());
            rewritten = ApplyTo(value, last);
            call = (ExpressionSyntax)ApplyTo(value, last.WithWhenNotNull(assertion));
        }

        var bound = model.GetSpeculativeSymbolInfo(assertion.SpanStart, call, SpeculativeBindingOption.BindAsExpression).Symbol;
        return bound != null && SymbolEqualityComparer.Default.Equals(bound.ContainingAssembly, model.GetSymbolInfo(assertion).Symbol?.ContainingAssembly)
            ? rewritten
            : null;
    }

    private static ParenthesizedExpressionSyntax Parenthesize(ExpressionSyntax expression) =>
        SyntaxFactory.ParenthesizedExpression(expression.WithoutLeadingTrivia());

    /// <summary>
    /// What follows the <c>?</c> of an access, applied to a value without it: <c>value.B.C</c> for <c>a?.B.C</c>.
    /// </summary>
    private static ExpressionSyntax ApplyTo(ExpressionSyntax value, ConditionalAccessExpressionSyntax access)
    {
        var binding = access.WhenNotNull;
        while (NullConditionalChain.Receiver(binding) is { } receiver)
            binding = receiver;

        // Keeps the line break in front of a ?. that starts a line.
        var trivia = access.OperatorToken.LeadingTrivia;
        ExpressionSyntax applied = binding switch
        {
            MemberBindingExpressionSyntax member => SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression, value, member.OperatorToken.WithLeadingTrivia(trivia), member.Name),
            ElementBindingExpressionSyntax element => SyntaxFactory.ElementAccessExpression(
                value, element.ArgumentList.WithLeadingTrivia(trivia)),
            _ => throw new InvalidOperationException($"Unexpected {binding.Kind()} after a null-conditional operator.")
        };

        return access.WhenNotNull.ReplaceNode(binding, applied.WithTrailingTrivia(binding.GetTrailingTrivia()));
    }
}
