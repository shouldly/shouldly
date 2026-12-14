using System.Linq.Expressions;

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

    /// <summary>
    /// A dynamic provider that is not a DynamicObject: it reports no member names
    /// and resolves members only through BindGetMember, so HaveProperty must take
    /// the call-site probe path.
    /// </summary>
    private class CustomProvider : IDynamicMetaObjectProvider
    {
        public DynamicMetaObject GetMetaObject(Expression parameter) =>
            new CustomProviderMetaObject(parameter, this);

        private class CustomProviderMetaObject : DynamicMetaObject
        {
            public CustomProviderMetaObject(Expression expression, CustomProvider value)
                : base(expression, BindingRestrictions.Empty, value)
            {
            }

            public override IEnumerable<string> GetDynamicMemberNames() => [];

            public override DynamicMetaObject BindGetMember(GetMemberBinder binder)
            {
                if (binder.Name == "Answer")
                {
                    return new DynamicMetaObject(
                        Expression.Convert(Expression.Constant(42), typeof(object)),
                        BindingRestrictions.GetTypeRestriction(Expression, typeof(CustomProvider)));
                }

                return binder.FallbackGetMember(this);
            }
        }
    }

    [Fact]
    public void ShouldPass_when_custom_provider_resolves_member_via_BindGetMember()
    {
        dynamic testDynamicObject = new CustomProvider();
        int answer = testDynamicObject.Answer;
        answer.ShouldBe(42);
        Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Answer");
    }

    [Fact]
    public void ShouldFail_when_custom_provider_lacks_member()
    {
        dynamic testDynamicObject = new CustomProvider();
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Foo"));
        ex.Message.ShouldContain("Foo");
    }

    /// <summary>
    /// An indexer is reported by reflection as a property named "Item", but dynamic
    /// member access cannot read it by that name, so HaveProperty must not pass.
    /// </summary>
    private class IndexerDynamic : DynamicObject
    {
        public int this[int index] => index;

        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            result = null;
            return false;
        }
    }

    [Fact]
    public void ShouldFail_for_indexer_named_Item()
    {
        dynamic testDynamicObject = new IndexerDynamic();
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Item"));
        ex.Message.ShouldContain("Item");
    }

    [Fact]
    public void ShouldFail_for_null_property_name()
    {
        dynamic testDynamicObject = new TryGetMemberOnlyDynamic();
        Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, null!));
    }

    private class WriteOnlyDynamic : DynamicObject
    {
        public int Answer
        {
            set { }
        }

        public override bool TryGetMember(GetMemberBinder binder, out object? result)
        {
            result = null;
            return false;
        }
    }

    [Fact]
    public void ShouldFail_for_write_only_property()
    {
        dynamic testDynamicObject = new WriteOnlyDynamic();
        var ex = Should.Throw<ShouldAssertException>(() =>
            Shouldly.DynamicShould.HaveProperty(() => testDynamicObject, "Answer"));
        ex.Message.ShouldContain("Answer");
    }
}
