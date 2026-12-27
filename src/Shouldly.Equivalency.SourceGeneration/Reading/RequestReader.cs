using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Shouldly.Equivalency.SourceGeneration.Model;

namespace Shouldly.Equivalency.SourceGeneration.Reading;

/// <summary>Reads what a call to <c>ShouldBeEquivalentTo</c>, or a <c>[GenerateEquivalencyShape]</c>, asks for.</summary>
internal static class RequestReader
{
    public const string AttributeName = "Shouldly.GenerateEquivalencyShapeAttribute";

    /// <summary>Whether a node looks like a call. This runs for every node on every edit, so it only looks at the name.</summary>
    public static bool MayBeCall(SyntaxNode node) =>
        node is InvocationExpressionSyntax invocation && NameOf(invocation)?.Identifier.ValueText == "ShouldBeEquivalentTo";

    private static SimpleNameSyntax? NameOf(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax access => access.Name,
        MemberBindingExpressionSyntax binding => binding.Name,
        SimpleNameSyntax name => name,
        _ => null
    };

    /// <summary>What a call asks for. Null when it is to another method of the same name.</summary>
    public static ShapeRequest? ReadCall(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetOperation(context.Node, cancellationToken) is not IInvocationOperation call ||
            call.TargetMethod.ContainingType?.ToDisplayString() != "Shouldly.ObjectGraphTestExtensions")
            return null;

        var collector = new ShapeCollector(
            context.SemanticModel.Compilation,
            NameOf((InvocationExpressionSyntax)context.Node)!.GetLocation(),
            cancellationToken);

        foreach (var argument in call.Arguments)
        {
            if (argument.Parameter?.Name is not ("actual" or "expected"))
                continue;

            // The parameters are objects. What the value was before it was converted says more, and so may what a
            // cast in the test says it is.
            var value = argument.Value;
            collector.Visit(value.Type);
            while (value is IConversionOperation conversion)
            {
                value = conversion.Operand;
                collector.Visit(value.Type);
            }

            foreach (var type in TypesWrittenIn(argument.Value, cancellationToken))
                collector.VisitIncidental(type);
        }

        return collector.ToRequest();
    }

    /// <summary>
    /// The types an expression creates, or converts to a less specific type, including in the initializers of the
    /// local variables it uses. A test that puts a <c>Circle</c> in a <c>List&lt;Shape&gt;</c> mostly does so here,
    /// which the type of the list doesn't tell.
    /// </summary>
    private static IEnumerable<ITypeSymbol> TypesWrittenIn(IOperation expression, CancellationToken cancellationToken)
    {
        var locals = new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default);
        var toRead = new Stack<IOperation>();
        toRead.Push(expression);
        while (toRead.Count > 0)
        {
            foreach (var operation in toRead.Pop().DescendantsAndSelf())
            {
                switch (operation)
                {
                    case IObjectCreationOperation or IAnonymousObjectCreationOperation when operation.Type is { } created:
                        yield return created;
                        break;

                    case IConversionOperation { Operand.Type: { } converted }:
                        yield return converted;
                        break;

                    case ILocalReferenceOperation { Local: var local } when locals.Add(local):
                        if (local.DeclaringSyntaxReferences is [var declaration] &&
                            declaration.GetSyntax(cancellationToken) is VariableDeclaratorSyntax { Initializer.Value: { } initializer } &&
                            initializer.SyntaxTree == expression.Syntax.SyntaxTree &&
                            expression.SemanticModel?.GetOperation(initializer, cancellationToken) is { } value)
                            toRead.Push(value);
                        break;
                }
            }
        }
    }

    /// <summary>What the attributes on one type, or on the assembly, ask for.</summary>
    public static ShapeRequest ReadAttributes(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var requests = new List<ShapeRequest>();
        foreach (var attribute in context.Attributes)
        {
            var type = attribute.ConstructorArguments is [{ Value: ITypeSymbol named }] ? named : context.TargetSymbol as ITypeSymbol;
            if (type is null)
                continue;

            var location = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? Location.None;
            var collector = new ShapeCollector(context.SemanticModel.Compilation, location, cancellationToken);
            collector.VisitRequested(type);
            requests.Add(collector.ToRequest());
        }

        return new(ShapeRequest.ShapesOf(requests), ShapeRequest.ProblemsOf(requests));
    }
}
