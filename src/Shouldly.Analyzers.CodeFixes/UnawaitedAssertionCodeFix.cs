using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Simplification;

namespace Shouldly.Analyzers;

/// <summary>
/// Fixes SHLDLY0003 by awaiting the assertion, and making the test around it async if it returns void.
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
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null || AssertionCall.Find(root, context.Span) is not { } assertion)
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
        if (function is null || discarded.Ancestors().TakeWhile(node => node != function).Any(node => node is LockStatementSyntax))
            return;

        if (!CanAwait(function) && !CanBecomeAsync(function, model, context.CancellationToken))
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                cancellationToken => AwaitAsync(context.Document, discarded, function, cancellationToken),
                equivalenceKey: Title),
            context.Diagnostics);
    }

    private static async Task<Document> AwaitAsync(Document document, ExpressionSyntax discarded, SyntaxNode function, CancellationToken cancellationToken)
    {
        var editor = await DocumentEditor.CreateAsync(document, cancellationToken).ConfigureAwait(false);
        editor.ReplaceNode(
            discarded,
            SyntaxFactory.AwaitExpression(discarded.WithoutTrivia()).WithTriviaFrom(discarded));

        if (!CanAwait(function) && function is MethodDeclarationSyntax method && editor.SemanticModel.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task") is { } task)
        {
            var returnType = editor.Generator.TypeExpression(task).WithAdditionalAnnotations(Simplifier.AddImportsAnnotation);
            editor.SetModifiers(function, editor.Generator.GetModifiers(function).WithAsync(true));
            editor.ReplaceNode(method.ReturnType, (current, _) => returnType.WithTriviaFrom(current));
        }

        return editor.GetChangedDocument();
    }

    private static bool CanAwait(SyntaxNode function) => function switch
    {
        GlobalStatementSyntax => true,
        AnonymousFunctionExpressionSyntax lambda => lambda.AsyncKeyword != default,
        LocalFunctionStatementSyntax local => local.Modifiers.Any(SyntaxKind.AsyncKeyword),
        MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
        _ => false
    };

    /// <summary>
    /// Whether a function is a test that can return a Task instead of void. Only the test runner calls one, and it
    /// awaits it; a helper's callers would each need an await too.
    /// </summary>
    private static bool CanBecomeAsync(SyntaxNode function, SemanticModel model, CancellationToken cancellationToken)
    {
        if (function is not MethodDeclarationSyntax
            || model.GetDeclaredSymbol(function, cancellationToken) is not IMethodSymbol { ReturnsVoid: true } symbol
            || !symbol.GetAttributes().Any(attribute => MarksTest(attribute.AttributeClass)))
            return false;

        return symbol is { IsOverride: false, IsVirtual: false, IsPartialDefinition: false, PartialDefinitionPart: null }
               && symbol.Parameters.All(parameter => parameter.RefKind == RefKind.None && !parameter.Type.IsRefLikeType)
               && !ImplementsInterface(symbol);
    }

    /// <summary>
    /// Whether an attribute is, or derives from, one that xUnit, NUnit, MSTest or TUnit marks a test with.
    /// </summary>
    private static bool MarksTest(INamedTypeSymbol? attribute)
    {
        for (; attribute != null; attribute = attribute.BaseType)
        {
            if (attribute.Name is "FactAttribute" or "TheoryAttribute" or "TestAttribute" or "TestCaseAttribute" or "TestCaseSourceAttribute" or "TestMethodAttribute")
                return true;
        }

        return false;
    }

    private static bool ImplementsInterface(IMethodSymbol method) =>
        method.MethodKind == MethodKind.ExplicitInterfaceImplementation
        || method.ContainingType.AllInterfaces
            .SelectMany(type => type.GetMembers(method.Name))
            .Any(member => SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(member), method));
}
