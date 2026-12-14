using System.Dynamic;
using System.Runtime.CompilerServices;
using JetBrains.Annotations;
using Microsoft.CSharp.RuntimeBinder;
using Shouldly.Internals.Failures;

namespace Shouldly;

/// <summary>
/// Provides assertion methods for dynamic objects.
/// </summary>
/// <remarks>
/// Members take their target via a <see cref="Func{TResult}"/> lambda
/// (e.g. <c>DynamicShould.HaveProperty(() =&gt; myDynamic, "Foo")</c>) so that the call site
/// remains statically dispatched and
/// <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/> captures
/// the user's expression. Passing a dynamic-typed value directly would trigger runtime dynamic
/// dispatch, which doesn't honour <c>CallerArgumentExpression</c>.
/// </remarks>
[ShouldlyMethods]
public static partial class DynamicShould
{
    /// <summary>
    /// Verifies that the provided action throws an exception of type TException
    /// </summary>
    public static TException Throw<TException>([InstantHandle] Action actual, string? customMessage = null,
        [CallerArgumentExpression(nameof(actual))] string? actualExpression = null)
        where TException : Exception =>
        Should.Throw<TException>(actual, customMessage, actualExpression);

    /// <summary>
    /// Verifies that the dynamic object has the specified property. The dynamic value must be
    /// wrapped in a lambda (<c>() =&gt; myDynamic</c>) so the call site stays statically
    /// dispatched and the caller expression can be captured. For dynamic objects whose
    /// meta-object reports no member names, the member is probed by reading it, so a
    /// member getter with side effects will run; an exception thrown by the member
    /// read propagates instead of being reported as a missing property.
    /// </summary>
    [RequiresUnreferencedCode("DynamicShould.HaveProperty reflects over the runtime type's public properties when the instance is a plain CLR object. The trimmer cannot statically determine which properties are read.")]
#if NET7_0_OR_GREATER
    [RequiresDynamicCode("DynamicShould.HaveProperty binds a dynamic get-member operation when the instance is a dynamic object whose meta-object reports no member names.")]
#endif
    public static void HaveProperty(
        [InstantHandle] Func<object?> dynamicTestObject,
        string propertyName,
        string? customMessage = null,
        [CallerArgumentExpression(nameof(dynamicTestObject))] string? actualExpression = null)
    {
        var instance = dynamicTestObject();
        var receiverExpression = actualExpression.NormalizeDelegateExpression();

        if (!HasProperty(instance, propertyName))
        {
            throw Fail.HaveProperty.With(propertyName).For(null, customMessage, receiverExpression);
        }
    }

    [RequiresUnreferencedCode("Reflects over the runtime type's public properties when the instance is a plain CLR object.")]
#if NET7_0_OR_GREATER
    [RequiresDynamicCode("Binds a dynamic get-member operation when the instance is a dynamic object whose meta-object reports no member names.")]
#endif
    private static bool HasProperty(object? instance, string propertyName)
    {
        // A null name can never match a member. Report it as absent (assertion
        // failure) instead of letting the dynamic binder throw ArgumentNullException
        // from inside the assertion.
        if (propertyName is null)
            return false;
        // ExpandoObject (and other property-bag dynamics) — fastest direct check.
        if (instance is IDictionary<string, object> bag)
            return bag.ContainsKey(propertyName);

        // Other IDynamicMetaObjectProvider implementations (e.g. user subclasses of DynamicObject)
        // — ask the meta-object for its dynamic member names rather than assuming IDictionary.
        if (instance is IDynamicMetaObjectProvider provider)
        {
            var metaObject = provider.GetMetaObject(Expression.Constant(provider));
            if (metaObject.GetDynamicMemberNames().Contains(propertyName))
                return true;

            // A dynamic provider can also expose plain CLR properties (e.g. a
            // DynamicObject subclass with `public int Answer => 42`). C# dynamic
            // access resolves those without ever calling TryGetMember, so check
            // them before probing — the probe alone would report them absent.
            if (HasClrProperty(provider, propertyName))
                return true;

            // GetDynamicMemberNames is optional: many DynamicObject subclasses only override
            // TryGetMember and report no member names, so probe by binding a get-member
            // operation instead of trusting the (possibly empty) name list.
            return TryGetDynamicMember(provider, propertyName);
        }

        // Plain CLR object — fall through to reflected properties.
        return HasClrProperty(instance, propertyName);
    }

    [RequiresUnreferencedCode("Reflects over the runtime type's public properties.")]
    private static bool HasClrProperty(object? instance, string propertyName)
    {
        // Only readable, non-indexer properties count: dynamic member access cannot
        // read an indexer ("Item") or a setter-only property by name, so reporting
        // them as present would be a false pass.
        var properties = instance?.GetType().GetProperties() ?? [];
        return properties
            .Where(x => x.GetIndexParameters().Length == 0 && x.GetMethod != null)
            .Select(x => x.Name)
            .Contains(propertyName);
    }

    [RequiresUnreferencedCode("Binds a dynamic get-member operation against the runtime type.")]
#if NET7_0_OR_GREATER
    [RequiresDynamicCode("Binds a dynamic get-member operation against the runtime type.")]
#endif
    private static bool TryGetDynamicMember(object instance, string propertyName)
    {
        // DynamicObject subclasses report a missing member by returning false from
        // TryGetMember, while a failing member read throws. Calling TryGetMember
        // directly keeps that distinction: a RuntimeBinderException raised inside
        // the member implementation propagates instead of looking like "absent".
        if (instance is DynamicObject dynamicObject)
            return dynamicObject.TryGetMember(new ProbeGetMemberBinder(propertyName), out _);

        // Other IDynamicMetaObjectProvider implementations cannot be probed without
        // binding, so fall back to a C# get-member call site. Two limits of this
        // path: the binder context is this assembly, so members only accessible
        // from the caller's assembly probe as absent; and a RuntimeBinderException
        // (missing member, ambiguity, or one thrown by the member implementation)
        // cannot be distinguished from "absent" — plain dynamic access surfaces
        // all of these the same way.
        var site = CallSite<Func<CallSite, object, object>>.Create(
            Microsoft.CSharp.RuntimeBinder.Binder.GetMember(
                CSharpBinderFlags.None,
                propertyName,
                typeof(DynamicShould),
                [CSharpArgumentInfo.Create(CSharpArgumentInfoFlags.None, null)]));
        try
        {
            site.Target(site, instance);
            return true;
        }
        catch (RuntimeBinderException)
        {
            return false;
        }
    }

    private sealed class ProbeGetMemberBinder : GetMemberBinder
    {
#if NET7_0_OR_GREATER
        [RequiresDynamicCode("GetMemberBinder may require dynamic code generation.")]
#endif
        public ProbeGetMemberBinder(string name) : base(name, ignoreCase: false)
        {
        }

        public override DynamicMetaObject FallbackGetMember(DynamicMetaObject target, DynamicMetaObject? errorSuggestion) =>
            errorSuggestion ?? throw new RuntimeBinderException($"'{target.LimitType.Name}' does not contain a definition for '{Name}'");
    }
}
