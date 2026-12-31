using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Shouldly.Analyzers.Tests;

/// <summary>
/// Compiles code against Shouldly and runs a rule over it. <c>{|SHLDLY1001:code|}</c> marks what it should report;
/// anything it reports elsewhere fails the test, as does code that doesn't compile.
/// </summary>
internal static class Verify<TAnalyzer>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    /// <summary>
    /// Runs the rule over statements in an async test.
    /// </summary>
    public static Task Statements(string statements) => Code(Snippet.Around(statements));

    public static Task Code(string code) => Run<EmptyCodeFixProvider>(code, code, codeActionIndex: 0);

    public static Task Fix<TCodeFix>(string statements, string fixedStatements, int codeActionIndex = 0)
        where TCodeFix : CodeFixProvider, new() =>
        FixCode<TCodeFix>(Snippet.Around(statements), Snippet.Around(fixedStatements), codeActionIndex);

    public static Task FixCode<TCodeFix>(string code, string fixedCode, int codeActionIndex = 0, LanguageVersion language = LanguageVersion.CSharp13)
        where TCodeFix : CodeFixProvider, new() =>
        Run<TCodeFix>(code, fixedCode, codeActionIndex, language: language);

    public static Task FixAllInOnePass<TCodeFix>(string code, string fixedCode, int codeActionIndex, string? batchFixedCode = null, string lineEnding = "\n")
        where TCodeFix : CodeFixProvider, new() =>
        Run<TCodeFix>(code, fixedCode, codeActionIndex, batchFixedCode ?? fixedCode, lineEnding);

    /// <summary>
    /// Applies the only fix there is. Fails if more than one is offered.
    /// </summary>
    public static async Task OnlyFix<TCodeFix>(string code, string fixedCode)
        where TCodeFix : CodeFixProvider, new() =>
        (await Run<TCodeFix>(code, fixedCode, codeActionIndex: 0)).ShouldBe(1);

    /// <summary>
    /// Applies the last fix there is. Fails if there are more after it.
    /// </summary>
    public static Task LastFix<TCodeFix>(string statements, string fixedStatements, int codeActionIndex)
        where TCodeFix : CodeFixProvider, new() =>
        LastFixCode<TCodeFix>(Snippet.Around(statements), Snippet.Around(fixedStatements), codeActionIndex);

    public static async Task LastFixCode<TCodeFix>(string code, string fixedCode, int codeActionIndex, LanguageVersion language = LanguageVersion.CSharp13)
        where TCodeFix : CodeFixProvider, new() =>
        (await Run<TCodeFix>(code, fixedCode, codeActionIndex, language: language)).ShouldBe(codeActionIndex + 1);

    /// <summary>
    /// Returns the most fixes that were offered at once.
    /// </summary>
    private static async Task<int> Run<TCodeFix>(
        string code,
        string fixedCode,
        int codeActionIndex,
        string? batchFixedCode = null,
        string lineEnding = "\n",
        LanguageVersion language = LanguageVersion.CSharp13)
        where TCodeFix : CodeFixProvider, new()
    {
        var test = new Test<TCodeFix>
        {
            // This file has CRLF line endings when it is checked out on Windows, and so do the strings in it.
            TestCode = code.ReplaceLineEndings(lineEnding),
            FixedCode = fixedCode.ReplaceLineEndings(lineEnding),
            CodeActionIndex = codeActionIndex,
            // The references this test project runs with, rather than a set to download.
            ReferenceAssemblies = new("net11.0"),
        };

        if (batchFixedCode is not null)
        {
            // An individual code action can leave a diagnostic that the batch action fixes.
            test.FixedState.MarkupHandling = MarkupMode.Allow;
            test.BatchFixedCode = batchFixedCode.ReplaceLineEndings(lineEnding);
            test.NumberOfFixAllIterations = 1;
        }

        test.TestState.AdditionalReferences.AddRange(References);
        test.SolutionTransforms.Add((solution, project) => solution
            .WithProjectParseOptions(project, new CSharpParseOptions(language))
            .WithProjectCompilationOptions(project, new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true,
                nullableContextOptions: language >= LanguageVersion.CSharp8 ? NullableContextOptions.Enable : NullableContextOptions.Disable)));

        await test.RunAsync(TestContext.Current.CancellationToken);
        return test.FixesOffered;
    }

    private sealed class Test<TCodeFix> : CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
        where TCodeFix : CodeFixProvider, new()
    {
        public int FixesOffered { get; private set; }

        protected override ImmutableArray<CodeAction> FilterCodeActions(ImmutableArray<CodeAction> codeActions)
        {
            FixesOffered = Math.Max(FixesOffered, codeActions.Length);
            return base.FilterCodeActions(codeActions);
        }
    }

    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name is "netstandard.dll" or "mscorlib.dll" or "Shouldly.dll"))
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToArray();
}

internal static class Snippet
{
    public static string Around(string statements) =>
        $$"""
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;
        using Shouldly;

        public class Tests
        {
            public async Task Test(Person? person, Person known, Service service, List<string> names, int? number)
            {
                await Task.Yield();
                {{statements.ReplaceLineEndings("\n").Replace("\n", "\n        ")}}
            }
        }

        public class Person
        {
            public string Name { get; set; } = "";
            public int Age { get; set; }
            public Person? Partner { get; set; }
            public Person?[] Children { get; set; } = [];
            public Func<Task> Work { get; set; } = () => Task.CompletedTask;
        }

        public struct Box
        {
            public Person? Content { get; set; }
        }

        public class Service
        {
            public Task? Running { get; set; }
            public Action Handler { get; set; } = () => { };
            public Task<Person?> FindAsync() => Task.FromResult<Person?>(null);
            public Task SaveAsync() => Task.CompletedTask;
            public Task? TryStart() => null;
            public ValueTask SaveFastAsync() => default;
            public ValueTask<int> CountAsync() => default;
            public IAsyncEnumerable<int> StreamAsync() => throw new NotImplementedException();
            public Action BuildHandler() => Handler;
        }

        #nullable disable
        public static class Legacy
        {
            public static Person Person;
        }
        """.ReplaceLineEndings("\n");
}
