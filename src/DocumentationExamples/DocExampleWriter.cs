using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public static class DocExampleWriter
{
    private static readonly Regex windowsPathRegex = new(@"\w:.+?\\src\\DocumentationExamples", RegexOptions.Compiled);
    private static readonly Regex unixPathRegex = new(@"/[^""\r\n]+?/src/DocumentationExamples", RegexOptions.Compiled);
    private static readonly Regex scrubbedPathRegex = new(@"C:\\PathToCode\\shouldly\\src\\DocumentationExamples[^""\s]*", RegexOptions.Compiled);
    private static readonly Regex unixCopyCommandRegex = new(@"^cp (?=""C:\\PathToCode)", RegexOptions.Compiled | RegexOptions.Multiline);

    // The approved files are generated with Windows paths and commands; rewrite unix
    // equivalents to that form so the tests pass on any OS and checkout location.
    private static readonly Func<string, string> scrubber = v =>
    {
        v = windowsPathRegex.Replace(v, @"C:\PathToCode\shouldly\src\DocumentationExamples");
        v = unixPathRegex.Replace(v, @"C:\PathToCode\shouldly\src\DocumentationExamples");
        v = scrubbedPathRegex.Replace(v, m => m.Value.Replace('/', '\\'));
        v = unixCopyCommandRegex.Replace(v, "copy /Y ");
        return v;
    };

    private static readonly ConcurrentDictionary<string, List<MethodDeclarationSyntax>> FileMethodsLookup = new();

    public static void Document(Action shouldMethod, ITestOutputHelper testOutputHelper, Action<ShouldMatchConfigurationBuilder>? additionConfig = null,
        [CallerMemberName] string testMethodName = "",
        [CallerFilePath] string sourceFilePath = "") =>
        Write(Should.Throw<Exception>(shouldMethod).Message, testOutputHelper, additionConfig, testMethodName, sourceFilePath);

    public static async Task DocumentAsync(Func<Task> shouldMethod, ITestOutputHelper testOutputHelper, Action<ShouldMatchConfigurationBuilder>? additionConfig = null,
        [CallerMemberName] string testMethodName = "",
        [CallerFilePath] string sourceFilePath = "")
    {
        var exception = await Should.ThrowAsync<Exception>(shouldMethod);
        Write(exception.Message, testOutputHelper, additionConfig, testMethodName, sourceFilePath);
    }

    private static void Write(string exceptionText, ITestOutputHelper testOutputHelper, Action<ShouldMatchConfigurationBuilder>? additionConfig,
        string testMethodName,
        string sourceFilePath)
    {
        var testMethod = FileMethodsLookup.GetOrAdd(sourceFilePath, fn =>
        {
            var callerFile = File.ReadAllText(fn);
            var syntaxTree = CSharpSyntaxTree.ParseText(callerFile);
            return [.. syntaxTree.GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()];
        }).Single(m => m.Identifier.ValueText == testMethodName);

        var documentCall = testMethod.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .First();

        var shouldMethodCallSyntax = documentCall.ArgumentList.Arguments[0];
        var blockSyntax = shouldMethodCallSyntax.DescendantNodes()
            .OfType<BlockSyntax>()
            .First();
        var enumerable = blockSyntax
            .Statements
            .Select(s => s.WithoutLeadingTrivia().ToFullString());
        var body = string.Join(string.Empty, enumerable).Trim();

        testOutputHelper.WriteLine("Docs body:");
        testOutputHelper.WriteLine("");
        testOutputHelper.WriteLine(body);
        testOutputHelper.WriteLine("");
        testOutputHelper.WriteLine("");
        testOutputHelper.WriteLine("Exception text:");
        testOutputHelper.WriteLine("");
        testOutputHelper.WriteLine(exceptionText);

        try
        {
            body.ShouldMatchApproved(configurationBuilder =>
            {
                configurationBuilder
                    .WithDiscriminator("codeSample")
                    .SubFolder("CodeExamples")
                    .WithScrubber(scrubber).WithFileExtension(".cs");

                additionConfig?.Invoke(configurationBuilder);
            }, testMethodName: testMethodName, sourceFilePath: sourceFilePath);
        }
        finally
        {
            exceptionText = $@"```
{exceptionText}
```
";
            exceptionText.ShouldMatchApproved(configurationBuilder =>
            {
                configurationBuilder
                    .WithDiscriminator("exceptionText")
                    .SubFolder("CodeExamples")
                    .WithScrubber(scrubber);

                additionConfig?.Invoke(configurationBuilder);
            }, testMethodName: testMethodName, sourceFilePath: sourceFilePath);
        }
    }
}