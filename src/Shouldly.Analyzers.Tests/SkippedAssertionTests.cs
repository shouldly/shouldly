namespace Shouldly.Analyzers.Tests;

using Verify = Verify<SkippedAssertionAnalyzer>;

public class SkippedAssertionTests
{
    [Theory]
    [InlineData("""{|SHLDLY1001:person?.Name.ShouldBe|}("Homer");""")]
    [InlineData("""{|SHLDLY1001:person?.ShouldNotBeNull|}();""")]
    [InlineData("""{|SHLDLY1001:person?.Age.ShouldBeGreaterThan|}(3);""")]
    [InlineData("""{|SHLDLY1001:person?.Partner?.Name.ShouldBe|}("Marge");""")]
    [InlineData("""{|SHLDLY1001:known.Partner?.Name.ShouldBe|}("Marge");""")]
    [InlineData("""{|SHLDLY1001:known?.Partner?.Name.ShouldBe|}("Marge");""")]
    [InlineData("""{|SHLDLY1001:person?.Children[0]!.Name.ShouldBe|}("Bart");""")]
    [InlineData("""{|SHLDLY1001:names.FirstOrDefault()?[0].ShouldBe|}('a');""")]
    [InlineData("""{|SHLDLY1001:person?.Name.ToUpper().ShouldBe|}("HOMER");""")]
    [InlineData("""{|SHLDLY1001:number?.ShouldBe|}(3);""")]
    [InlineData("""var name = {|SHLDLY1001:person?.Name.ShouldNotBeNull|}();""")]
    [InlineData("""var name = {|SHLDLY1001:person?.Name.ShouldNotBeNull|}() ?? "";""")]
    [InlineData("""Should.NotThrow(() => {|SHLDLY1001:person?.Name.ShouldBe|}("Homer"));""")]
    [InlineData("""known.ShouldSatisfy([p => {|SHLDLY1001:p.Partner?.Name.ShouldBe|}("Marge")]);""")]
    public Task ReportsAnAssertionThatNullSkips(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("""person.ShouldNotBeNull().Name.ShouldBe("Homer");""")]
    [InlineData("""(person?.Name).ShouldBe("Homer");""")]
    [InlineData("""known.Name.ShouldBe(person?.Name);""")]
    [InlineData("""person.ShouldNotBeNull()?.Name.ToString();""")]
    [InlineData("""person?.Children.ToList().ForEach(child => child.ShouldNotBeNull());""")]
    [InlineData("""var age = person?.Age.ShouldBeOfType<int>() ?? throw new Exception();""")]
    [InlineData("""var name = (person?.Partner.ShouldNotBeNull().Name) ?? throw new Exception();""")]
    public Task IgnoresAnAssertionThatAlwaysRuns(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("""person?.Partner.ShouldBeNull();""")]
    [InlineData("""person?.Name.ShouldBeNullOrEmpty();""")]
    [InlineData("""person?.Name.ShouldBeNullOrWhiteSpace();""")]
    [InlineData("""person?.Partner.ShouldBe(null);""")]
    public Task IgnoresAnAssertionThatPassesForNull(string statement) => Verify.Statements(statement);

    [Theory]
    [InlineData("""known?.Name.ShouldBe("Homer");""")]
    [InlineData("""person.ShouldNotBeNull(); person?.Name.ShouldBe("Homer");""")]
    [InlineData("""number.ShouldNotBeNull(); number?.ShouldBe(3);""")]
    [InlineData("""if (person != null) person?.Name.ShouldBe("Homer");""")]
    public Task IgnoresAValueKnownNotToBeNull(string statement) => Verify.Statements(statement);

    [Fact]
    public Task ReportsAValueFromCodeWithoutNullableAnnotations() =>
        Verify.Statements("""{|SHLDLY1001:Legacy.Person?.Name.ShouldBe|}("Homer");""");

    [Fact]
    public Task ReportsAChainOfAssertionsOnce() =>
        Verify.Statements("""{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}().Name.ShouldBe("Marge");""");

    [Fact]
    public Task ReportsTheAssertionAfterOneThatAllowsNull() =>
        Verify.Statements("""person?.Partner.ShouldBeNull(); {|SHLDLY1001:person?.Name.ShouldBe|}("Homer");""");

    [Theory]
    [InlineData("""{|SHLDLY1001:person?.Name.ShouldBe|}("Homer");""", """person.ShouldNotBeNull().Name.ShouldBe("Homer");""")]
    [InlineData("""{|SHLDLY1001:person?.ShouldNotBeNull|}();""", """person.ShouldNotBeNull();""")]
    [InlineData("""{|SHLDLY1001:person?.Partner?.Name.ShouldBe|}("M");""", """person.ShouldNotBeNull().Partner.ShouldNotBeNull().Name.ShouldBe("M");""")]
    [InlineData("""{|SHLDLY1001:known?.Partner?.Name.ShouldBe|}("M");""", """known.Partner.ShouldNotBeNull().Name.ShouldBe("M");""")]
    [InlineData("""{|SHLDLY1001:names.FirstOrDefault()?[0].ShouldBe|}('a');""", """names.FirstOrDefault().ShouldNotBeNull()[0].ShouldBe('a');""")]
    [InlineData("""{|SHLDLY1001:number?.ShouldBePositive|}();""", """number.ShouldNotBeNull().ShouldBePositive();""")]
    [InlineData("""{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}()?.Name.ToString();""", """person.ShouldNotBeNull().Partner.ShouldNotBeNull()?.Name.ToString();""")]
    [InlineData("{|SHLDLY1001:person\n    ?.Name\n    .ShouldBe|}(\"Homer\");", "person.ShouldNotBeNull()\n    .Name\n    .ShouldBe(\"Homer\");")]
    public Task FixesByAssertingThatTheValueIsNotNull(string statement, string expected) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement, expected);

    [Theory]
    [InlineData("""{|SHLDLY1001:person?.Name.ShouldBe|}("Homer");""", """(person?.Name).ShouldBe("Homer");""")]
    [InlineData("""{|SHLDLY1001:person?.Partner?.Name.ShouldBe|}("M");""", """(person?.Partner?.Name).ShouldBe("M");""")]
    [InlineData("""{|SHLDLY1001:person?.Age.ShouldBe|}(3);""", """(person?.Age).ShouldBe(3);""")]
    [InlineData("""{|SHLDLY1001:number?.ShouldBe|}(3);""", """number.ShouldBe(3);""")]
    [InlineData("""{|SHLDLY1001:person?.Partner?.ShouldBe|}(known);""", """(person?.Partner).ShouldBe(known);""")]
    [InlineData("""{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}()?.Name.ToString();""", """(person?.Partner).ShouldNotBeNull()?.Name.ToString();""")]
    [InlineData("{|SHLDLY1001:person\n    ?.Name\n    .ShouldBe|}(\"Homer\");", "(person\n    ?.Name)\n    .ShouldBe(\"Homer\");")]
    public Task FixesByRunningTheAssertionForNullToo(string statement, string expected) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement, expected, codeActionIndex: 1);

    [Theory]
    [InlineData("""{|SHLDLY1001:number?.ShouldBePositive|}();""", """number.ShouldNotBeNull().ShouldBePositive();""")]
    [InlineData("""{|SHLDLY1001:person?.ShouldNotBeNull|}();""", """person.ShouldNotBeNull();""")]
    public Task OffersOneFixWhenTheOtherIsTheSameOrDoesNotCompile(string statement, string expected) =>
        Verify.OnlyFix<SkippedAssertionCodeFix>(Snippet.Around(statement), Snippet.Around(expected));

    [Fact]
    public Task FixKeepsUnwrappingANullableStructThatIsKnownToHaveAValue() => Verify.Fix<SkippedAssertionCodeFix>(
        """Box? box = new Box(); box.ShouldNotBeNull(); {|SHLDLY1001:box?.Content?.Name.ShouldBe|}("x");""",
        """Box? box = new Box(); box.ShouldNotBeNull(); box.ShouldNotBeNull().Content.ShouldNotBeNull().Name.ShouldBe("x");""");

    [Fact]
    public Task OffersNoFixThatBindsToAnotherLibrarysAssertion()
    {
        return Verify.OnlyFix<SkippedAssertionCodeFix>(
            WithOtherAssertion("""{|SHLDLY1001:number?.ShouldBePositive|}();"""),
            WithOtherAssertion("""number.ShouldNotBeNull().ShouldBePositive();"""));

        static string WithOtherAssertion(string statement) => Snippet.Around(statement) +
            """

            public static class OtherAssertions
            {
                public static void ShouldBePositive(this int? actual) { }
            }
            """;
    }

    [Fact]
    public void FixAllPreservesScopes() =>
        new SkippedAssertionCodeFix().GetFixAllProvider().GetSupportedFixAllScopes().ShouldBe(
            Microsoft.CodeAnalysis.CodeFixes.WellKnownFixAllProviders.BatchFixer.GetSupportedFixAllScopes());

    [Theory]
    [InlineData(0, """Choose(() => known.Partner.ShouldNotBeNull().Name.ShouldBe("Marge")).ShouldNotBeNull().Name.ShouldBe("Homer");""")]
    [InlineData(1, """(Choose(() => (known.Partner?.Name).ShouldBe("Marge"))?.Name).ShouldBe("Homer");""")]
    public Task FixAllRewritesAnAssertionInsideTheReceiver(int codeActionIndex, string expected)
    {
        const string choose = "Person? Choose(Action callback) { callback(); return null; }";
        const string statement = """{|SHLDLY1001:Choose(() => {|SHLDLY1001:known.Partner?.Name.ShouldBe|}("Marge"))?.Name.ShouldBe|}("Homer");""";
        return Verify.FixAllInOnePass<SkippedAssertionCodeFix>(
            Snippet.Around(choose + "\n" + statement), Snippet.Around(choose + "\n" + expected), codeActionIndex);
    }

    private static readonly string[] AdjacentPairMethods = ["First", "Second", "Third", "Fourth"];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public Task FixAllRewritesAdjacentAssertionPairsInOnePass(int codeActionIndex)
    {
        const string before = """
            {|SHLDLY1001:response.Assertion.Subject?.NameId.ShouldBe|}("a");
            {|SHLDLY1001:response.Assertion.Subject?.NameIdFormat.ShouldBe|}("b");
            """;
        const string assertNotNull = """
            response.Assertion.Subject.ShouldNotBeNull().NameId.ShouldBe("a");
            response.Assertion.Subject.ShouldNotBeNull().NameIdFormat.ShouldBe("b");
            """;
        const string alwaysAssert = """
            (response.Assertion.Subject?.NameId).ShouldBe("a");
            (response.Assertion.Subject?.NameIdFormat).ShouldBe("b");
            """;

        // The first null assertion changes the flow state of the repeated subject during an iterative fix.
        var iterative = codeActionIndex == 0
            ? """
                response.Assertion.Subject.ShouldNotBeNull().NameId.ShouldBe("a");
                response.Assertion.Subject?.NameIdFormat.ShouldBe("b");
                """
            : alwaysAssert;
        var batch = codeActionIndex == 0 ? assertNotNull : alwaysAssert;
        return Verify.FixAllInOnePass<SkippedAssertionCodeFix>(Around(before), Around(iterative), codeActionIndex, Around(batch));

        static string Around(string statements)
        {
            var methods = AdjacentPairMethods.Select(name => $$"""
                public async Task {{name}}(Response response)
                {
                    await Task.Yield();
                    {{statements.ReplaceLineEndings("\n").Replace("\n", "\n    ")}}
                }
                """);
            return $$"""
                using System.Threading.Tasks;
                using Shouldly;

                public class Tests
                {
                    {{string.Join("\n\n", methods).Replace("\n", "\n    ")}}
                }

                public record Response(Assertion Assertion);
                public record Assertion(Subject? Subject);
                public record Subject(string NameId, string NameIdFormat);

                """;
        }
    }

    [Theory]
    [InlineData(0, false, """person.ShouldNotBeNull().Partner.ShouldNotBeNull().Partner.ShouldNotBeNull().Name.ShouldBe("x");""")]
    [InlineData(1, false, """((person?.Partner).ShouldNotBeNull().Partner?.Name).ShouldBe("x");""")]
    [InlineData(0, true, """person.ShouldNotBeNull().Partner.ShouldNotBeNull().Partner.ShouldNotBeNull().Partner.ShouldNotBeNull().Partner.ShouldNotBeNull().Name.ShouldBe("x");""")]
    [InlineData(1, true, """(((person?.Partner).ShouldNotBeNull().Partner?.Partner).ShouldNotBeNull().Partner?.Name).ShouldBe("x");""")]
    public Task FixAllRewritesAssertionsThatShareAConditionalChain(int codeActionIndex, bool threeAssertions, string expected)
    {
        var statement = threeAssertions
            ? """{|SHLDLY1001:{|SHLDLY1001:{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}().Partner?.Partner.ShouldNotBeNull|}().Partner?.Name.ShouldBe|}("x");"""
            : """{|SHLDLY1001:{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}().Partner?.Name.ShouldBe|}("x");""";

        return Verify.FixAllInOnePass<SkippedAssertionCodeFix>(Snippet.Around(statement), Snippet.Around(expected), codeActionIndex);
    }

    [Fact]
    public Task FixAllUsesTheAlwaysAssertReplacementWhenItBecomesEquivalent()
    {
        const string statement = """{|SHLDLY1001:{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}().Partner?.ShouldNotBeNull|}();""";
        const string expected = """(person?.Partner).ShouldNotBeNull().Partner.ShouldNotBeNull();""";

        // After the first edit, the remaining assertion only offers the default fix individually.
        const string iterative = """{|SHLDLY1001:(person?.Partner).ShouldNotBeNull().Partner?.ShouldNotBeNull|}();""";
        return Verify.FixAllInOnePass<SkippedAssertionCodeFix>(
            Snippet.Around(statement), Snippet.Around(iterative), codeActionIndex: 1, batchFixedCode: Snippet.Around(expected));
    }
}
