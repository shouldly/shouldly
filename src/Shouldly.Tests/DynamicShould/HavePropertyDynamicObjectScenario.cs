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

    /// <summary>
    /// A member read that fails inside TryGetMember must surface its own
    /// exception; it must not be reported as "property absent".
    /// </summary>
    private class ThrowingTryGetMemberDynamic : DynamicObject
    {
        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            result = null;
            throw new InvalidOperationException("member read failed");
        }
    }

    [Fact]
    public void ShouldPropagate_when_TryGetMember_throws()
    {
        dynamic testDynamicObject = new ThrowingTryGetMemberDynamic();
        var ex = Should.Throw<InvalidOperationException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Answer"));
        ex.Message.ShouldContain("member read failed");
    }

    /// <summary>
    /// A DynamicObject subclass that mixes a public CLR property with dynamic
    /// members. C# dynamic access resolves the CLR property even though
    /// TryGetMember returns false for it, so HaveProperty must find it too.
    /// </summary>
    private class ClrPropertyDynamic : DynamicObject
    {
        public int Answer => 42;

        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            if (binder.Name == "Dynamic")
            {
                result = "dynamic";
                return true;
            }

            result = null;
            return false;
        }
    }

    [Fact]
    public void ShouldPass_when_DynamicObject_has_CLR_property()
    {
        dynamic testDynamicObject = new ClrPropertyDynamic();
        int answer = testDynamicObject.Answer;
        answer.ShouldBe(42);
        Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Answer");
    }

    [Fact]
    public void ShouldPass_when_DynamicObject_has_dynamic_member_beside_CLR_property()
    {
        dynamic testDynamicObject = new ClrPropertyDynamic();
        Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Dynamic");
    }

    [Fact]
    public void ShouldFail_when_DynamicObject_with_CLR_property_lacks_member()
    {
        dynamic testDynamicObject = new ClrPropertyDynamic();
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Foo"));
        ex.Message.ShouldContain("Foo");
    }
}
