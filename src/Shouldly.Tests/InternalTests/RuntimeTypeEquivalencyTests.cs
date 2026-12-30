namespace Shouldly.Tests.InternalTests;

/// <summary>
/// Types made at run time that <c>ShouldBeEquivalentTo</c> compares as what they are, rather than as the class they derive
/// from. They can't have generated shapes, so these aren't among the scenarios that also run with those.
/// </summary>
public class RuntimeTypeEquivalencyTests
{
    // As Dynamic LINQ's types derive from its abstract DynamicClass. Their properties are the data.
    [Theory]
    [InlineData(typeof(object))]
    [InlineData(typeof(AbstractBase))]
    public void ComparesTheDataOfATypeThatIsNotAProxy(Type baseType)
    {
        var type = RuntimeType.Deriving(baseType, "Row", "Name", typeof(string));

        RuntimeType.Create(type, "Name", "Homer").ShouldBeEquivalentTo(RuntimeType.Create(type, "Name", "Homer"));
        Should.Throw<ShouldAssertException>(() =>
                RuntimeType.Create(type, "Name", "Homer").ShouldBeEquivalentTo(RuntimeType.Create(type, "Name", "Marge")))
            .Message.ShouldContain("Name [System.String]");
    }

    [Fact]
    public void FindsAMemberThatAProxyAddsWhenTheExpectationAsksForIt()
    {
        var actual = RuntimeType.Create(RuntimeType.Deriving(typeof(Entity), "EntityProxy", "Added", typeof(string)), "Added", "a");

        actual.ShouldBeEquivalentTo(new { Id = 0, Added = "a" });
        Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(new { Id = 0, Added = "b" }))
            .Message.ShouldContain("Added [System.String]");
    }

    public abstract class AbstractBase;

    public class Entity
    {
        public int Id { get; set; }
    }
}
