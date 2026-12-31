using Microsoft.CodeAnalysis.CSharp;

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
    [InlineData("""{|SHLDLY1001:person?.Name.ShouldBe|}("Homer");""", "if (person is not null)\n    person.Name.ShouldBe(\"Homer\");")]
    [InlineData("""{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}()?.Name.ToString();""", "if (person is not null)\n    person.Partner.ShouldNotBeNull()?.Name.ToString();")]
    [InlineData("""{|SHLDLY1001:number?.ShouldBe|}(3);""", "if (number is not null)\n    number.Value.ShouldBe(3);")]
    [InlineData("// Why\n{|SHLDLY1001:person?.Name.ShouldBe|}(\"Homer\"); // or not", "// Why\nif (person is not null)\n    person.Name.ShouldBe(\"Homer\"); // or not")]
    [InlineData("{|SHLDLY1001:person\n    ?.Name\n    .ShouldBe|}(\"Homer\");", "if (person is not null)\n    person\n        .Name\n        .ShouldBe(\"Homer\");")]
    [InlineData("foreach (var name in names)\n    {|SHLDLY1001:person?.Name.ShouldBe|}(name);", "foreach (var name in names)\n{\n    if (person is not null)\n        person.Name.ShouldBe(name);\n}")]
    [InlineData("if (names.Count > 0)\n    {|SHLDLY1001:person?.Name.ShouldBe|}(\"a\");\nelse\n    names.ShouldBeEmpty();", "if (names.Count > 0)\n{\n    if (person is not null)\n        person.Name.ShouldBe(\"a\");\n}\nelse\n    names.ShouldBeEmpty();")]
    public Task FixesByAssertingOnlyWhenTheValueIsNotNull(string statement, string expected) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement, expected, codeActionIndex: 2);

    // Anything but a variable is only read once, as the original does. A property could give another value the second
    // time, so that the assertion checks one that the original didn't.
    [Theory]
    [InlineData("""{|SHLDLY1001:known.Partner?.Name.ShouldBe|}("M");""", "if (known.Partner is { } partner)\n    partner.Name.ShouldBe(\"M\");")]
    [InlineData("""{|SHLDLY1001:person?.Partner?.Name.ShouldBe|}("M");""", "if (person?.Partner is { } partner)\n    partner.Name.ShouldBe(\"M\");")]
    [InlineData("""{|SHLDLY1001:known.Partner?.Partner?.ShouldBe|}(known);""", "if (known.Partner?.Partner is { } partner)\n    partner.ShouldBe(known);")]
    [InlineData("""{|SHLDLY1001:names.FirstOrDefault()?.Length.ShouldBe|}(1);""", "if (names.FirstOrDefault() is { } value)\n    value.Length.ShouldBe(1);")]
    [InlineData("""{|SHLDLY1001:names.FirstOrDefault()?[0].ShouldBe|}('a');""", "if (names.FirstOrDefault() is { } value)\n    value[0].ShouldBe('a');")]
    [InlineData("""{|SHLDLY1001:known.Children[0]?.Name.ShouldBe|}("Bart");""", "if (known.Children[0] is { } value)\n    value.Name.ShouldBe(\"Bart\");")]
    [InlineData("""{|SHLDLY1001:(await service.FindAsync())?.Name.ShouldBe|}("Homer");""", "if ((await service.FindAsync()) is { } value)\n    value.Name.ShouldBe(\"Homer\");")]
    [InlineData("""{|SHLDLY1001:known.Partner\n    ?.Name\n    .ShouldBe|}("M");""", "if (known.Partner is { } partner)\n    partner\n        .Name\n        .ShouldBe(\"M\");")]
    public Task FixesByAssertingOnTheValueWhenThereIsOne(string statement, string expected) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement.Replace("\\n", "\n"), expected, codeActionIndex: 2);

    // The variable of an if is in scope after it too.
    [Theory]
    [InlineData("""var partner = 1; {|SHLDLY1001:known.Partner?.Age.ShouldBe|}(partner);""", "var partner = 1; if (known.Partner is { } partner2)\n    partner2.Age.ShouldBe(partner);")]
    [InlineData("""{|SHLDLY1001:known.Partner?.Age.ShouldBe|}(1); names.ForEach(partner => partner.ShouldBe("a"));""", "if (known.Partner is { } partner2)\n    partner2.Age.ShouldBe(1); names.ForEach(partner => partner.ShouldBe(\"a\"));")]
    public Task FixGivesTheValueANameThatIsNotTaken(string statement, string expected) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement, expected, codeActionIndex: 2);

    // Nothing in the setter mentions its parameter.
    [Fact]
    public Task FixGivesTheValueANameThatIsNotAnImplicitParameters()
    {
        return Verify.FixCode<SkippedAssertionCodeFix>(
            Code("{|SHLDLY1001:Find()?.Length.ShouldBe|}(1);"),
            Code("if (Find() is { } value2)\n                value2.Length.ShouldBe(1);"),
            codeActionIndex: 2);

        static string Code(string statement) =>
            $$"""
            using Shouldly;

            public class Tests
            {
                private static string? Find() => null;

                public string Name
                {
                    set
                    {
                        {{statement}}
                    }
                }
            }
            """;
    }

    [Theory]
    [InlineData("InnerException", "innerException")]
    [InlineData("URLPath", "urlPath")]
    [InlineData("ID", "id")]
    [InlineData("Default", "defaultValue")]
    [InlineData("Await", "awaitValue")]
    [InlineData("When", "whenValue")]
    [InlineData("Value", "value")]
    [InlineData("_Hidden", "hidden")]
    public Task FixNamesTheVariableAfterTheProperty(string property, string variable)
    {
        return Verify.FixCode<SkippedAssertionCodeFix>(
            Code($$"""{|SHLDLY1001:{{property}}?.Length.ShouldBe|}(1);"""),
            Code($"if ({property} is {{ }} {variable})\n            {variable}.Length.ShouldBe(1);"),
            codeActionIndex: 2);

        string Code(string statement) =>
            $$"""
            using Shouldly;

            public class Tests
            {
                private string? {{property}} { get; }

                public async System.Threading.Tasks.Task Test()
                {
                    await System.Threading.Tasks.Task.Yield();
                    {{statement}}
                }
            }
            """;
    }

    [Theory]
    [InlineData("Box? box = null; {|SHLDLY1001:box?.Content?.Name.ShouldBe|}(\"x\");", "Box? box = null; if (box?.Content is { } content)\n    content.Name.ShouldBe(\"x\");", 2)]
    [InlineData("""{|SHLDLY1001:number?.ShouldBePositive|}();""", "if (number is not null)\n    number.Value.ShouldBePositive();", 1)]
    public Task FixesByAssertingOnlyWhenANullableStructHasAValue(string statement, string expected, int codeActionIndex) =>
        Verify.Fix<SkippedAssertionCodeFix>(statement, expected, codeActionIndex);

    // Before C# 9 there is no "is not null", and "!= null" could be the type's own operator, which ?. doesn't ask.
    [Fact]
    public Task FixesByAssertingOnlyWhenTheValueIsNotNullBeforeCSharp9() => Verify.FixCode<SkippedAssertionCodeFix>(
        OldCode("""{|SHLDLY1001:person?.Name.ShouldBe|}("a");"""),
        OldCode("if (person is object)\n            person.Name.ShouldBe(\"a\");"),
        codeActionIndex: 2,
        LanguageVersion.CSharp8);

    [Fact]
    public Task FixesByAssertingOnTheValueOfAPropertyInCSharp8() => Verify.FixCode<SkippedAssertionCodeFix>(
        OldCode("""{|SHLDLY1001:person!.Name?.Length.ShouldBe|}(1);"""),
        OldCode("if (person!.Name is { } name)\n            name.Length.ShouldBe(1);"),
        codeActionIndex: 2,
        LanguageVersion.CSharp8);

    // There is no { } pattern to declare a variable with, and a property isn't read twice.
    [Fact]
    public Task OffersNoIfForAPropertyBeforeCSharp8() => Verify.LastFixCode<SkippedAssertionCodeFix>(
        OldCode("""{|SHLDLY1001:person.Name?.Length.ShouldBe|}(1);""").Replace("Person? ", "Person ").Replace("string?", "string"),
        OldCode("""(person.Name?.Length).ShouldBe(1);""").Replace("Person? ", "Person ").Replace("string?", "string"),
        codeActionIndex: 1,
        LanguageVersion.CSharp7_3);

    private static string OldCode(string statement) =>
        $$"""
        using Shouldly;

        public class Tests
        {
            public void Test(Person? person)
            {
                {{statement}}
            }
        }

        public class Person
        {
            public string? Name { get; set; }
        }
        """;

    // The first line ending in the file is then after the one that the fix adds.
    [Fact]
    public Task FixKeepsTheLineEndingsOfAFileWithTheAssertionOnItsFirstLine() => Verify.FixCode<SkippedAssertionCodeFix>(
        "using Shouldly; public class Tests { public void Test(string? text) { {|SHLDLY1001:text?.Length.ShouldBe|}(1); } }\n",
        "using Shouldly; public class Tests { public void Test(string? text) {\n        if (text is not null)\n            text.Length.ShouldBe(1);\n    } }\n",
        codeActionIndex: 2);

    [Fact]
    public Task IfCanHoldAVariableThatOnlyALambdaInItUses() => Verify.Fix<SkippedAssertionCodeFix>(
        """{|SHLDLY1001:person?.ShouldSatisfy|}([p => { p.Name.ShouldBeOfType<string>(); var name = p.Name; name.ShouldBe("a"); }]);""",
        "if (person is not null)\n    person.ShouldSatisfy([p => { p.Name.ShouldBeOfType<string>(); var name = p.Name; name.ShouldBe(\"a\"); }]);",
        codeActionIndex: 2);

    // An if can't take the place of an expression, or hold the declaration of a variable that is used after it.
    [Theory]
    [InlineData("""Should.NotThrow(() => {|SHLDLY1001:person?.Name.ShouldBe|}("Homer"));""", """Should.NotThrow(() => (person?.Name).ShouldBe("Homer"));""")]
    [InlineData("""var name = {|SHLDLY1001:person?.Name.ShouldNotBeNull|}();""", """var name = (person?.Name).ShouldNotBeNull();""")]
    [InlineData("""{|SHLDLY1001:person?.Age.ShouldBe|}(int.TryParse("1", out var age) ? age : 0); age = 2;""", """(person?.Age).ShouldBe(int.TryParse("1", out var age) ? age : 0); age = 2;""")]
    public Task OffersNoIfWhereItWouldNotDoTheSame(string statement, string expected) =>
        Verify.LastFix<SkippedAssertionCodeFix>(statement, expected, codeActionIndex: 1);

    // One of the two isn't the line ending of the machine, which is what the formatter would write.
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public Task FixAllAssertsOnlyWhenTheValuesAreNotNull(string lineEnding) => Verify.FixAllInOnePass<SkippedAssertionCodeFix>(
        Snippet.Around("""
            {|SHLDLY1001:person?.Name.ShouldBe|}("a");
            {|SHLDLY1001:person?.Partner?.Name.ShouldBe|}("b");
            foreach (var name in names)
                {|SHLDLY1001:person
                    ?.Name.ShouldBe|}(name);
            """),
        Snippet.Around("""
            if (person is not null)
                person.Name.ShouldBe("a");
            if (person?.Partner is { } partner)
                partner.Name.ShouldBe("b");
            foreach (var name in names)
            {
                if (person is not null)
                    person
                        .Name.ShouldBe(name);
            }
            """),
        codeActionIndex: 2,
        lineEnding: lineEnding);

    // Each member has names of its own.
    [Fact]
    public Task FixAllGivesEachValueANameOfItsOwn()
    {
        return Verify.FixAllInOnePass<SkippedAssertionCodeFix>(
            Code("""
                {|SHLDLY1001:person.Partner?.Name.ShouldBe|}("a");
                        {|SHLDLY1001:person.Partner?.Age.ShouldBe|}(1);
                """),
            Code("""
                if (person.Partner is { } partner)
                            partner.Name.ShouldBe("a");
                        if (person.Partner is { } partner2)
                            partner2.Age.ShouldBe(1);
                """),
            codeActionIndex: 2);

        static string Code(string statements) =>
            $$"""
            using Shouldly;

            public class Tests
            {
                public void First(Person person)
                {
                    {{statements}}
                }

                public void Second(Person person)
                {
                    {{statements}}
                }
            }

            public record Person(string Name, int Age, Person? Partner);
            """;
    }

    [Fact]
    public Task FixAllAssertsOnlyWhenThereAreValuesInASharedChain() => Verify.FixAllInOnePass<SkippedAssertionCodeFix>(
        Snippet.Around("""{|SHLDLY1001:{|SHLDLY1001:person?.Partner.ShouldNotBeNull|}().Partner?.Name.ShouldBe|}("x");"""),
        Snippet.Around("""
            if (person is not null)
            {
                if (person.Partner.ShouldNotBeNull().Partner is { } partner)
                    partner.Name.ShouldBe("x");
            }
            """),
        codeActionIndex: 2);

    [Theory]
    [InlineData("""Should.NotThrow(() => {|SHLDLY1001:number?.ShouldBePositive|}());""", """Should.NotThrow(() => number.ShouldNotBeNull().ShouldBePositive());""")]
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
            WithOtherAssertion("""Should.NotThrow(() => {|SHLDLY1001:number?.ShouldBePositive|}());"""),
            WithOtherAssertion("""Should.NotThrow(() => number.ShouldNotBeNull().ShouldBePositive());"""));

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
