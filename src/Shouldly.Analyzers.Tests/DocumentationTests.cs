using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Shouldly.Analyzers.Tests;

public class DocumentationTests
{
    public static TheoryData<string, string> Rules => new(
        typeof(AssertionAnalyzer).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false } && type.IsSubclassOf(typeof(DiagnosticAnalyzer)))
            .SelectMany(type => ((DiagnosticAnalyzer)Activator.CreateInstance(type)!).SupportedDiagnostics)
            .Select(rule => (rule.Id, rule.HelpLinkUri)));

    [Theory]
    [MemberData(nameof(Rules))]
    public void EveryRuleHasThePageItLinksTo(string id, string helpLink)
    {
        var page = helpLink.Replace("https://docs.shouldly.org/", "") + ".md";

        File.Exists(Path.Combine(Documentation(), page)).ShouldBeTrue(page);
        File.ReadAllText(Path.Combine(Documentation(), page)).ShouldStartWith($"# {id}: ");
        File.ReadAllText(Path.Combine(Documentation(), "SUMMARY.md")).ShouldContain($"[{id}]({page})");
        File.ReadAllText(Path.Combine(Documentation(), "documentation/analyzers/README.md")).ShouldContain($"[{id}]({id.ToLowerInvariant()}.md)");
    }

    [Theory]
    [MemberData(nameof(Rules))]
    public void NumbersBelow1000AreLeftForBuildWarnings(string id, string helpLink)
    {
        helpLink.ShouldEndWith(id.ToLowerInvariant());
        int.Parse(id.Replace("SHLDLY", "")).ShouldBeGreaterThan(1000);
    }

    private static string Documentation([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "../../documentation"));
}
