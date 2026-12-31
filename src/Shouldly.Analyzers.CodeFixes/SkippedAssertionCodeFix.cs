using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Options;
using Microsoft.CodeAnalysis.Text;

namespace Shouldly.Analyzers;

/// <summary>
/// Fixes SHLDLY1001, <c>person?.Name.ShouldBe("Homer")</c>, with <c>person.ShouldNotBeNull().Name.ShouldBe("Homer")</c>,
/// <c>(person?.Name).ShouldBe("Homer")</c> or <c>if (person is not null) person.Name.ShouldBe("Homer")</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp), Shared]
public sealed class SkippedAssertionCodeFix : CodeFixProvider
{
    private const string AssertNotNullTitle = "Assert that the value is not null first";
    private const string AlwaysAssertTitle = "Run the assertion when the value is null too";
    private const string AssertIfNotNullTitle = "Only run the assertion when the value is not null";

    private static readonly SyntaxAnnotation NewIf = new();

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

        Register(AssertNotNullTitle, fixes.Access, fixes.AssertNotNull);
        if (fixes.AlwaysAssert is { } alwaysAssert && !alwaysAssert.IsEquivalentTo(fixes.AssertNotNull))
            Register(AlwaysAssertTitle, fixes.Access, alwaysAssert);
        if (fixes.AssertIfNotNull is { } assertIfNotNull)
            Register(AssertIfNotNullTitle, fixes.Access.Parent!, assertIfNotNull);

        void Register(string title, SyntaxNode original, SyntaxNode replacement) => context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => FormatAsync(
                    context.Document.WithSyntaxRoot(root.ReplaceNode(original, replacement.WithTriviaFrom(original))),
                    LineEndingOf(root),
                    cancellationToken),
                equivalenceKey: title),
            context.Diagnostics);
    }

    private static Fixes? GetFixes(InvocationExpressionSyntax assertion, SemanticModel model, CancellationToken cancellationToken)
    {
        var accesses = NullConditionalChain.Around(assertion);
        if (accesses.Count == 0)
            return null;

        return new(
            accesses[0],
            AssertNotNull(accesses, assertion, model, cancellationToken),
            AlwaysAssert(accesses, assertion, model),
            AssertIfNotNull(accesses, assertion, model, cancellationToken));
    }

    /// <summary>
    /// What can replace the whole chain, <paramref name="Access"/>, or the statement it is in for
    /// <paramref name="AssertIfNotNull"/>.
    /// </summary>
    private sealed record Fixes(
        ConditionalAccessExpressionSyntax Access,
        ExpressionSyntax AssertNotNull,
        ExpressionSyntax? AlwaysAssert,
        StatementSyntax? AssertIfNotNull);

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

        var lineEnding = LineEndingOf(root);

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

            var replacements = new Dictionary<SyntaxNode, SyntaxNode>();
            foreach (var entry in batch)
            {
                if (root.GetCurrentNode(entry.Assertion) is not { } assertion ||
                    GetFixes(assertion, model, cancellationToken) is not { } fixes)
                    continue;

                var (original, replacement) = context.CodeActionEquivalenceKey switch
                {
                    AssertNotNullTitle => (fixes.Access, fixes.AssertNotNull),
                    AlwaysAssertTitle => (fixes.Access, fixes.AlwaysAssert),
                    AssertIfNotNullTitle => (fixes.Access.Parent!, fixes.AssertIfNotNull),
                    _ => ((SyntaxNode)fixes.Access, (SyntaxNode?)null)
                };

                if (replacement is not null)
                    replacements.Add(original, replacement.WithTriviaFrom(original));
            }

            if (replacements.Count > 0)
                document = document.WithSyntaxRoot(root.ReplaceNodes(replacements.Keys, (original, _) => replacements[original]));
        }

        return await FormatAsync(document, lineEnding, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Formats each new <c>if</c>. Left to do it, Roslyn would write the line ending of the machine, or of an
    /// .editorconfig, which needn't be the one that the file has.
    /// </summary>
    private static async Task<Document> FormatAsync(Document document, string lineEnding, CancellationToken cancellationToken)
    {
        OptionSet options = await document.GetOptionsAsync(cancellationToken).ConfigureAwait(false);
        if (lineEnding.Length > 0)
            options = options.WithChangedOption(FormattingOptions.NewLine, LanguageNames.CSharp, lineEnding);

        return await Formatter.FormatAsync(document, NewIf, options, cancellationToken).ConfigureAwait(false);
    }

    // Of the file as it was: a fix can add a line break before the first one. Empty when there is only one line.
    private static string LineEndingOf(SyntaxNode root)
    {
        var text = root.SyntaxTree.GetText();
        return text.ToString(TextSpan.FromBounds(text.Lines[0].End, text.Lines[0].EndIncludingLineBreak));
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

    /// <summary>
    /// <c>a?.B?.C.ShouldBe(1);</c> to <c>if (a?.B is not null) a.B.C.ShouldBe(1);</c>, which does what the original does,
    /// but says so. Null when the chain isn't a statement of its own, or declares a variable, which could be used after it.
    /// Null too when the value isn't only names and properties, because it is written twice: a call would run twice, and
    /// the compiler wouldn't know that the second isn't null.
    /// </summary>
    private static StatementSyntax? AssertIfNotNull(
        List<ConditionalAccessExpressionSyntax> accesses,
        InvocationExpressionSyntax assertion,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var last = accesses[accesses.Count - 1];
        if (accesses[0].Parent is not ExpressionStatementSyntax statement ||
            assertion.Expression is MemberBindingExpressionSyntax { Name.Identifier.ValueText: "ShouldNotBeNull" } ||
            DeclaresAVariable(statement))
            return null;

        // Decided up front, because the model only knows the nodes of the original tree.
        var unwraps = accesses.ConvertAll(access =>
            model.GetTypeInfo(access.Expression, cancellationToken).Type is { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T });

        ExpressionSyntax rewritten = accesses[0];
        ExpressionSyntax value = rewritten;
        foreach (var unwrap in unwraps)
        {
            var access = (ConditionalAccessExpressionSyntax)rewritten;
            value = access.Expression;
            if (unwrap)
            {
                value = SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        value.WithoutTrailingTrivia(),
                        SyntaxFactory.IdentifierName("Value"))
                    .WithTrailingTrivia(value.GetTrailingTrivia());
            }

            rewritten = ApplyTo(value, access);
        }

        if (!CanBeRepeated(value))
            return null;

        var tested = accesses.Count == 1 ? last.Expression : accesses[0].ReplaceNode(last, last.Expression.WithoutTrailingTrivia());
        StatementSyntax result = SyntaxFactory.IfStatement(
            IsNotNull(tested.WithoutTrivia(), model),
            statement.WithExpression(rewritten).WithoutTrivia().WithLeadingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed, IndentationOf(statement)));

        // Where a single statement is expected, an else that follows would become this if's.
        if (statement.Parent is not (BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax))
            result = SyntaxFactory.Block(result);

        return result.WithAdditionalAnnotations(NewIf);
    }

    // The formatter moves the lines that follow the first as far as it moves the first.
    private static SyntaxTrivia IndentationOf(SyntaxNode node)
    {
        var trivia = node.GetLeadingTrivia();
        return trivia.Count > 0 && trivia[trivia.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia)
            ? trivia[trivia.Count - 1]
            : SyntaxFactory.ElasticMarker;
    }

    // Those of a lambda stay inside it.
    private static bool DeclaresAVariable(StatementSyntax statement) =>
        statement.DescendantNodes(node => node is not AnonymousFunctionExpressionSyntax).Any(node => node is SingleVariableDesignationSyntax);

    // Before C# 9 it is "is object", not "!= null", which could be the type's own operator. A ?. doesn't ask that.
    private static ExpressionSyntax IsNotNull(ExpressionSyntax value, SemanticModel model) =>
        ((CSharpCompilation)model.Compilation).LanguageVersion >= LanguageVersion.CSharp9
            ? SyntaxFactory.IsPatternExpression(value, SyntaxFactory.UnaryPattern(
                SyntaxFactory.ConstantPattern(SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression))))
            : SyntaxFactory.BinaryExpression(
                SyntaxKind.IsExpression, value, SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword)));

    private static bool CanBeRepeated(ExpressionSyntax value) => value switch
    {
        SimpleNameSyntax or AliasQualifiedNameSyntax or PredefinedTypeSyntax or ThisExpressionSyntax or BaseExpressionSyntax => true,
        MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access => CanBeRepeated(access.Expression),
        _ => false
    };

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
