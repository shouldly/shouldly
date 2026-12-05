using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;
using Shouldly.Tests.ConventionTests;

namespace Shouldly.Tests.ShouldContain.Span;

/// <summary>
/// The span <c>ShouldContain</c> and <c>ShouldNotContain</c> overloads take the lowest overload-resolution priority so
/// that from C# 14, where an array or a string converts to a span as an extension-method receiver, it still binds to
/// the <c>IEnumerable&lt;T&gt;</c> overloads. Below C# 13 the priority is ignored, so there the span overloads must not
/// make those calls ambiguous either. Which overload an array binds to can't be seen at run time, where both give the
/// same answer, so this compiles the calls with Roslyn at each language version and reads what they bound to.
/// </summary>
public class SpanShouldContainOverloadResolution
{
    public static TheoryData<LanguageVersion> LanguageVersions =>
        [LanguageVersion.CSharp12, LanguageVersion.CSharp13, LanguageVersion.CSharp14, LanguageVersion.Latest];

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
                object[] objects,
                Span<int> span,
                ReadOnlySpan<int> readOnlySpan,
                IEqualityComparer<int> comparer)
            {
                array.ShouldContain(1);
                array.ShouldNotContain(1, "message");
                array.ShouldContain(1, comparer);
                list.ShouldContain(1);
                sequence.ShouldNotContain(1, comparer);
                text.ShouldContain('a');
                text.ShouldNotContain('a');
                objects.ShouldContain("a");
                span.ShouldContain(1);
                span.ShouldNotContain(1, comparer, "message");
                readOnlySpan.ShouldContain(1, "message");
                readOnlySpan.ShouldNotContain(1, comparer);
                text.AsSpan().ShouldContain('a');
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
        tree.GetRoot(cancellation).DescendantNodes()
            .Select(_ => model.GetOperation(_, cancellation))
            .OfType<IInvocationOperation>()
            .Where(_ => _.TargetMethod.Name is "ShouldContain" or "ShouldNotContain")
            .Select(_ => $"{_.Syntax} binds to {Receiver(_.TargetMethod)}")
            .ShouldBe(
            [
                "array.ShouldContain(1) binds to IEnumerable",
                "array.ShouldNotContain(1, \"message\") binds to IEnumerable",
                "array.ShouldContain(1, comparer) binds to IEnumerable",
                "list.ShouldContain(1) binds to IEnumerable",
                "sequence.ShouldNotContain(1, comparer) binds to IEnumerable",
                "text.ShouldContain('a') binds to IEnumerable",
                "text.ShouldNotContain('a') binds to IEnumerable",
                "objects.ShouldContain(\"a\") binds to IEnumerable",
                "span.ShouldContain(1) binds to Span",
                "span.ShouldNotContain(1, comparer, \"message\") binds to Span",
                "readOnlySpan.ShouldContain(1, \"message\") binds to ReadOnlySpan",
                "readOnlySpan.ShouldNotContain(1, comparer) binds to ReadOnlySpan",
                "text.AsSpan().ShouldContain('a') binds to ReadOnlySpan"
            ]);
    }

    // The type of the extension method's receiver parameter, whether Roslyn hands over the method reduced or not.
    static string Receiver(IMethodSymbol method) =>
        (method.ReducedFrom ?? method).OriginalDefinition.Parameters[0].Type.Name;
}
