namespace Shouldly.Tests.DynamicShould;

/// <summary>
/// Covers DynamicObject subclasses that implement <see cref="IDynamicMetaObjectProvider"/>
/// without implementing <see cref="IDictionary{TKey,TValue}"/>. Before the fix HaveProperty
/// would unconditionally cast to <c>IDictionary&lt;string, object&gt;</c> and throw
/// InvalidCastException; now it asks the meta-object for its member names instead.
/// </summary>
public class HavePropertyDynamicObjectScenario
{
    private class CustomDynamic : DynamicObject
    {
        private readonly HashSet<string> _members;

        public CustomDynamic(params string[] members) => _members = [..members];

        public override IEnumerable<string> GetDynamicMemberNames() => _members;
    }

    [Fact]
    public void ShouldPass_when_DynamicObject_subclass_has_member()
    {
        dynamic testDynamicObject = new CustomDynamic("Foo", "Bar");
        Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Foo");
    }

    [Fact]
    public void ShouldFail_when_DynamicObject_subclass_lacks_member()
    {
        dynamic testDynamicObject = new CustomDynamic("Bar");
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Foo"));
        ex.Message.ShouldContain("Foo");
    }

    /// <summary>
    /// A DynamicObject subclass that only overrides TryGetMember — the most common
    /// pattern. It does not override GetDynamicMemberNames, so the meta-object
    /// reports no member names even though the member is dynamically accessible.
    /// </summary>
    private class TryGetMemberOnlyDynamic : DynamicObject
    {
        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            if (binder.Name == "Answer")
            {
                result = 42;
                return true;
            }

            result = null;
            return false;
        }
    }

    [Fact]
    public void ShouldPass_when_DynamicObject_only_overrides_TryGetMember()
    {
        dynamic testDynamicObject = new TryGetMemberOnlyDynamic();
        Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Answer");
    }

    [Fact]
    public void ShouldFail_when_TryGetMember_only_DynamicObject_lacks_member()
    {
        dynamic testDynamicObject = new TryGetMemberOnlyDynamic();
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Foo"));
        ex.Message.ShouldContain("Foo");
    }
}
