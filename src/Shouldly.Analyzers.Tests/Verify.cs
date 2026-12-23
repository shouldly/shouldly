using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Shouldly.Analyzers.Tests;

/// <summary>
/// Compiles code against Shouldly and runs a rule over it. <c>{|SHLDLY0002:code|}</c> marks what it should report;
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

    public static Task FixCode<TCodeFix>(string code, string fixedCode, int codeActionIndex = 0)
        where TCodeFix : CodeFixProvider, new() =>
        Run<TCodeFix>(code, fixedCode, codeActionIndex);

    private static Task Run<TCodeFix>(string code, string fixedCode, int codeActionIndex)
        where TCodeFix : CodeFixProvider, new()
    {
        var test = new CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
        {
            // This file has CRLF line endings when it is checked out on Windows, and so do the strings in it.
            TestCode = code.ReplaceLineEndings("\n"),
            FixedCode = fixedCode.ReplaceLineEndings("\n"),
            CodeActionIndex = codeActionIndex,
            // The references this test project runs with, rather than a set to download.
            ReferenceAssemblies = new("net11.0"),
        };

        test.TestState.AdditionalReferences.AddRange(References);
        test.SolutionTransforms.Add((solution, project) => solution
            .WithProjectParseOptions(project, new CSharpParseOptions(LanguageVersion.CSharp13))
            .WithProjectCompilationOptions(project, new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)));

        return test.RunAsync(TestContext.Current.CancellationToken);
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

        public class Service
        {
            public Task? Running { get; set; }
            public Action Handler { get; set; } = () => { };
            public Task<Person?> FindAsync() => Task.FromResult<Person?>(null);
            public Task SaveAsync() => Task.CompletedTask;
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
