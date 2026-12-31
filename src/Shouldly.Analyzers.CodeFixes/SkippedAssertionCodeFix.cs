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
        if (root is null || model is null || AssertionCall.Find(root, context.Span) is not { } assertion)
            return;

        var lineEnding = LineEndingOf(root);
        if (GetFixes(assertion, model, [], lineEnding, context.CancellationToken) is not { } fixes)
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
                    lineEnding,
                    cancellationToken),
                equivalenceKey: title),
            context.Diagnostics);
    }

    private static Fixes? GetFixes(
        InvocationExpressionSyntax assertion,
        SemanticModel model,
        Dictionary<SyntaxNode, HashSet<string>> namesByMember,
        string lineEnding,
        CancellationToken cancellationToken)
    {
        var accesses = NullConditionalChain.Around(assertion);
        if (accesses.Count == 0)
            return null;

        return new(
            accesses[0],
            AssertNotNull(accesses, assertion, model, cancellationToken),
            AlwaysAssert(accesses, assertion, model),
            AssertIfNotNull(accesses, assertion, model, namesByMember, lineEnding, cancellationToken));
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
        var batches = assertionsByChain.OrderBy(pair => pair.Key.SpanStart).SelectMany(pair =>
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
            var namesByMember = new Dictionary<SyntaxNode, HashSet<string>>();
            foreach (var entry in batch)
            {
                if (root.GetCurrentNode(entry.Assertion) is not { } assertion ||
                    GetFixes(assertion, model, namesByMember, lineEnding, cancellationToken) is not { } fixes)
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
        var options = await document.GetOptionsAsync(cancellationToken).ConfigureAwait(false);
        return await Formatter.FormatAsync(
            document,
            NewIf,
            options.WithChangedOption(FormattingOptions.NewLine, LanguageNames.CSharp, lineEnding),
            cancellationToken).ConfigureAwait(false);
    }

    // Of the file as it was: a fix can add a line break before the first one.
    private static string LineEndingOf(SyntaxNode root)
    {
        var text = root.SyntaxTree.GetText();
        var lineEnding = text.ToString(TextSpan.FromBounds(text.Lines[0].End, text.Lines[0].EndIncludingLineBreak));
        return lineEnding.Length > 0 ? lineEnding : "\n";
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
    /// <c>a?.B?.C.ShouldBe(1);</c> to <c>if (a?.B is { } b) b.C.ShouldBe(1);</c>, and <c>a?.C.ShouldBe(1);</c> to
    /// <c>if (a is not null) a.C.ShouldBe(1);</c> when <c>a</c> is a variable. Both do what the original does, but say so.
    /// Null when the chain isn't a statement of its own, or declares a variable, which could be used after it. Null too
    /// when the value can't be written twice, and the language version has no pattern to declare a variable with.
    /// </summary>
    private static StatementSyntax? AssertIfNotNull(
        List<ConditionalAccessExpressionSyntax> accesses,
        InvocationExpressionSyntax assertion,
        SemanticModel model,
        Dictionary<SyntaxNode, HashSet<string>> namesByMember,
        string lineEnding,
        CancellationToken cancellationToken)
    {
        if (accesses[0].Parent is not ExpressionStatementSyntax statement ||
            assertion.Expression is MemberBindingExpressionSyntax { Name.Identifier.ValueText: "ShouldNotBeNull" } ||
            DeclaresAVariable(statement))
            return null;

        var language = ((CSharpCompilation)model.Compilation).LanguageVersion;
        var last = accesses[accesses.Count - 1];
        ExpressionSyntax condition, value;
        if (accesses.Count == 1 && IsVariable(last.Expression, model, cancellationToken))
        {
            condition = IsNotNull(last.Expression.WithoutTrivia(), language);
            value = last.Expression.WithoutTrivia();
            if (model.GetTypeInfo(last.Expression, cancellationToken).Type is { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            {
                value = SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression, value, SyntaxFactory.IdentifierName("Value"));
            }
        }
        else if (language >= LanguageVersion.CSharp8)
        {
            var tested = accesses.Count == 1 ? last.Expression : accesses[0].ReplaceNode(last, last.Expression.WithoutTrailingTrivia());
            var name = NewNameFor(last.Expression, statement, model, namesByMember);
            condition = IsValueNamed(tested.WithoutTrivia(), name);
            value = SyntaxFactory.IdentifierName(name);
        }
        else
        {
            return null;
        }

        var body = ApplyTo(value.WithTrailingTrivia(last.Expression.GetTrailingTrivia()), last);
        StatementSyntax result = SyntaxFactory.IfStatement(
            condition,
            statement.WithExpression(body).WithoutTrivia().WithLeadingTrivia(SyntaxFactory.ElasticEndOfLine(lineEnding), IndentationOf(statement)));

        // Where a single statement is expected, an else that follows would become this if's.
        if (statement.Parent is not (BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax))
            result = SyntaxFactory.Block(result);

        return result.WithAdditionalAnnotations(NewIf);
    }

    // The formatter would put braces without spaces of their own on separate lines.
    private static ExpressionSyntax IsValueNamed(ExpressionSyntax value, string name)
    {
        return SyntaxFactory.IsPatternExpression(
            value.WithTrailingTrivia(SyntaxFactory.Space),
            FollowedBySpace(SyntaxKind.IsKeyword),
            SyntaxFactory.RecursivePattern()
                .WithPropertyPatternClause(SyntaxFactory.PropertyPatternClause(
                    FollowedBySpace(SyntaxKind.OpenBraceToken), default, FollowedBySpace(SyntaxKind.CloseBraceToken)))
                .WithDesignation(SyntaxFactory.SingleVariableDesignation(SyntaxFactory.Identifier(name))));

        static SyntaxToken FollowedBySpace(SyntaxKind kind) =>
            SyntaxFactory.Token(default, kind, SyntaxFactory.TriviaList(SyntaxFactory.Space));
    }

    // Reading one of these twice gives the same value. A property or a call could give another the second time, and the
    // assertion would then check a value that the original didn't.
    private static bool IsVariable(ExpressionSyntax value, SemanticModel model, CancellationToken cancellationToken) =>
        value is IdentifierNameSyntax &&
        model.GetSymbolInfo(value, cancellationToken).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol;

    /// <summary>
    /// A name for the variable that holds a value: <c>innerException</c> for <c>exception.InnerException</c>, and
    /// <c>value</c> for a call. It is one that nothing in the member uses, as the variable of an <c>if</c> is in scope
    /// after it too, and is added to the names of the member.
    /// </summary>
    private static string NewNameFor(
        ExpressionSyntax value,
        StatementSyntax statement,
        SemanticModel model,
        Dictionary<SyntaxNode, HashSet<string>> namesByMember)
    {
        var member = statement.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax and not GlobalStatementSyntax or CompilationUnitSyntax) ?? statement;
        if (!namesByMember.TryGetValue(member, out var names))
        {
            names = [.. member.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken)).Select(token => token.ValueText)];
            namesByMember.Add(member, names);
        }

        // Some of these may not be mentioned, such as the parameter of a setter.
        names.UnionWith(model.LookupSymbols(statement.SpanStart).Where(symbol => symbol is ILocalSymbol or IParameterSymbol).Select(symbol => symbol.Name));

        var name = CamelCase(value switch
        {
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
            _ => ""
        });
        if (!SyntaxFacts.IsValidIdentifier(name))
            name = "value";
        else if (SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None)
            name += "Value";

        var unique = name;
        for (var number = 2; !names.Add(unique); number++)
            unique = name + number;

        return unique;
    }

    // Lowers a leading abbreviation as a whole: urlPath for URLPath.
    private static string CamelCase(string name)
    {
        var characters = name.TrimStart('_').ToCharArray();
        for (var i = 0; i < characters.Length && char.IsUpper(characters[i]); i++)
        {
            if (i > 0 && i + 1 < characters.Length && !char.IsUpper(characters[i + 1]))
                break;

            characters[i] = char.ToLowerInvariant(characters[i]);
        }

        return new(characters);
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
    private static ExpressionSyntax IsNotNull(ExpressionSyntax value, LanguageVersion language) =>
        language >= LanguageVersion.CSharp9
            ? SyntaxFactory.IsPatternExpression(value, SyntaxFactory.UnaryPattern(
                SyntaxFactory.ConstantPattern(SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression))))
            : SyntaxFactory.BinaryExpression(
                SyntaxKind.IsExpression, value, SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword)));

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
