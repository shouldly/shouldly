using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shouldly.Tests.ConventionTests;

namespace Shouldly.Tests.Spans;

/// <summary>
/// The span counterparts of the enumerable assertions take the lowest overload-resolution priority so that from C# 14,
/// where an array or a string converts to a span as an extension-method receiver, it still binds to the
/// <c>IEnumerable&lt;T&gt;</c> overloads. Below C# 13 the priority is ignored, so there the span overloads must not make
/// those calls ambiguous either. Which overload an array binds to can't always be seen at run time, so this compiles
/// calls on every kind of receiver with Roslyn at each language version and reads what they bound to: a span receiver
/// binds to the overload for its own span type, and anything else to the <c>IEnumerable&lt;T&gt;</c> one.
/// </summary>
public class SpanOverloadResolution
{
    public static TheoryData<LanguageVersion> LanguageVersions =>
        [LanguageVersion.CSharp12, LanguageVersion.CSharp13, LanguageVersion.CSharp14, LanguageVersion.Latest];

    // One call per statement.
    const string Calls = """
        using System;
        using System.Collections.Generic;
        using Shouldly;

        static class Calls
        {
            static void Bind(
                int[] array,
                List<int> list,
                IEnumerable<int> sequence,
                string text,
                string[] strings,
                object[] objects,
                double[] doubles,
                float[] floats,
                Span<int> span,
                ReadOnlySpan<int> readOnlySpan,
                Span<string> stringSpan,
                ReadOnlySpan<string> readOnlyStringSpan,
                Span<double> doubleSpan,
                ReadOnlySpan<float> readOnlyFloatSpan,
                IEqualityComparer<int> comparer)
            {
                array.ShouldContain(1);
                list.ShouldContain(1);
                text.ShouldContain('a');
                objects.ShouldContain("a");
                span.ShouldContain(1);
                readOnlySpan.ShouldContain(1, "message");
                text.AsSpan().ShouldContain('a');

                array.ShouldNotContain(1, "message");
                text.ShouldNotContain('a');
                span.ShouldNotContain(1);
                readOnlySpan.ShouldNotContain(1);

                array.ShouldContain(1, comparer);
                sequence.ShouldNotContain(1, comparer);
                span.ShouldContain(1, comparer);
                span.ShouldNotContain(1, comparer, "message");
                readOnlySpan.ShouldContain(1, comparer);
                readOnlySpan.ShouldNotContain(1, comparer);

                array.ShouldContain(_ => _ > 1);
                text.ShouldContain(_ => _ == 'a');
                span.ShouldContain(_ => _ > 1);
                readOnlySpan.ShouldContain(_ => _ > 1, "message");

                array.ShouldContain(_ => _ > 1, 2);
                span.ShouldContain(_ => _ > 1, 2);
                readOnlySpan.ShouldContain(_ => _ > 1, 2);

                array.ShouldNotContain(_ => _ > 1);
                span.ShouldNotContain(_ => _ > 1);
                readOnlySpan.ShouldNotContain(_ => _ > 1);

                array.ShouldAllBe(_ => _ > 1);
                text.ShouldAllBe(_ => _ != ' ');
                span.ShouldAllBe(_ => _ > 1);
                readOnlySpan.ShouldAllBe(_ => _ > 1);

                array.ShouldBeEmpty();
                text.ShouldBeEmpty();
                span.ShouldBeEmpty();
                readOnlySpan.ShouldBeEmpty("message");

                array.ShouldNotBeEmpty();
                text.ShouldNotBeEmpty();
                span.ShouldNotBeEmpty();
                readOnlySpan.ShouldNotBeEmpty();

                array.ShouldHaveSingleItem();
                text.ShouldHaveSingleItem();
                span.ShouldHaveSingleItem();
                readOnlySpan.ShouldHaveSingleItem();

                doubles.ShouldContain(1.0, 0.1);
                floats.ShouldContain(1f, 0.1);
                doubleSpan.ShouldContain(1.0, 0.1);
                readOnlyFloatSpan.ShouldContain(1f, 0.1);

                array.ShouldBeSubsetOf(array);
                list.ShouldBeSubsetOf(array);
                span.ShouldBeSubsetOf(array);
                readOnlySpan.ShouldBeSubsetOf(readOnlySpan);

                array.ShouldBeSubsetOf(array, comparer);
                span.ShouldBeSubsetOf(readOnlySpan, comparer);
                readOnlySpan.ShouldBeSubsetOf(array, comparer);

                array.ShouldBeUnique();
                text.ShouldBeUnique();
                span.ShouldBeUnique();
                readOnlySpan.ShouldBeUnique();

                array.ShouldBeUnique(comparer);
                span.ShouldBeUnique(comparer);
                readOnlySpan.ShouldBeUnique(comparer, "message");

                strings.ShouldBe(strings, Case.Insensitive);
                stringSpan.ShouldBe(strings, Case.Insensitive);
                readOnlyStringSpan.ShouldBe(readOnlyStringSpan, Case.Sensitive);

                array.ShouldBeInOrder();
                text.ShouldBeInOrder();
                span.ShouldBeInOrder();
                readOnlySpan.ShouldBeInOrder();

                array.ShouldBeInOrder(SortDirection.Descending);
                span.ShouldBeInOrder(SortDirection.Descending);
                readOnlySpan.ShouldBeInOrder(SortDirection.Descending);

                array.ShouldBeInOrder(SortDirection.Descending, Comparer<int>.Default);
                span.ShouldBeInOrder(SortDirection.Descending, Comparer<int>.Default);
                readOnlySpan.ShouldBeInOrder(SortDirection.Descending, (IComparer<int>?)null);

                array.ShouldBeOfTypes(new[] { typeof(int) });
                span.ShouldBeOfTypes(new[] { typeof(int) });
                readOnlySpan.ShouldBeOfTypes(new[] { typeof(int) }, "message");
            }
        }
        """;

    [Theory]
    [MemberData(nameof(LanguageVersions))]
    public void Collections_keep_their_overloads_and_spans_bind_to_theirs(LanguageVersion languageVersion)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var tree = CSharpSyntaxTree.ParseText(Calls, new CSharpParseOptions(languageVersion), cancellationToken: cancellation);
        var compilation = CSharpCompilation.Create(
            "Calls",
            [tree],
            [
                .. ShouldlyPassesCallerArgumentExpressionsExplicitly.FrameworkReferences(),
                MetadataReference.CreateFromFile(typeof(ShouldBeEnumerableTestExtensions).Assembly.Location)
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        compilation.GetDiagnostics(cancellation)
            .Where(_ => _.Severity == DiagnosticSeverity.Error)
            .Select(_ => _.ToString())
            .ShouldBeEmpty();

        var model = compilation.GetSemanticModel(tree);
        var calls = tree.GetRoot(cancellation).DescendantNodes()
            .OfType<ExpressionStatementSyntax>()
            .Select(_ => (InvocationExpressionSyntax)_.Expression)
            .ToList();

        calls.ShouldNotBeEmpty("or the comparison below proves nothing");
        calls.Select(_ => $"{_} binds to {BoundReceiver(model, _)}")
            .ShouldBe(calls.Select(_ => $"{_} binds to {ExpectedReceiver(model, _)}"));
    }

    // The receiver parameter type of the extension method the call bound to.
    static string BoundReceiver(SemanticModel model, InvocationExpressionSyntax call)
    {
        var method = (IMethodSymbol)model.GetSymbolInfo(call).Symbol!;
        return (method.ReducedFrom ?? method).OriginalDefinition.Parameters[0].Type.Name;
    }

    // A span binds to the overload for its own span type; anything else to the IEnumerable<T> one.
    static string ExpectedReceiver(SemanticModel model, InvocationExpressionSyntax call)
    {
        var receiver = ((MemberAccessExpressionSyntax)call.Expression).Expression;
        var receiverType = model.GetTypeInfo(receiver).Type!.Name;
        return receiverType is "Span" or "ReadOnlySpan" ? receiverType : "IEnumerable";
    }
}
