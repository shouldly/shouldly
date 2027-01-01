using System.Buffers;
using System.Numerics;
using System.Text;
using Shouldly.Equivalency;
using Shouldly.Internals;

namespace Shouldly.Tests.InternalTests;

/// <summary>
/// Holds the shared <see cref="TypeInspection"/> and <see cref="TypeDisplayName"/> helpers to account so
/// <see cref="ReflectionShapeProvider"/>, <see cref="EquivalencyComparison"/>, and
/// <see cref="Internals.Failures.ExplanationWording"/> agree on every type trait and name.
/// </summary>
public class TypeInspectionTests
{
    [Theory]
    [InlineData(typeof(RecordClass), true)]
    [InlineData(typeof(DerivedRecordClass), true)]
    [InlineData(typeof(RecordStruct), true)]
    [InlineData(typeof(ReadOnlyRecordStruct), true)]
    [InlineData(typeof(CustomEqualsRecordClass), false)]
    [InlineData(typeof(CustomEqualsRecordStruct), false)]
    [InlineData(typeof(PlainStruct), false)]
    [InlineData(typeof(EquatableStruct), false)]
    [InlineData(typeof(PlainClass), false)]
    [InlineData(typeof(int), false)]
    [InlineData(typeof(GenericEqualsOverloadClass), false)]
    [InlineData(typeof(GenericEqualsOverloadStruct), false)]
    [InlineData(typeof(GenericEqualsOverloadRecord), true)]
    [InlineData(typeof(EquatableToTwoInterfaces), false)]
    public void IsRecordIdentifiesCompilerSynthesizedRecordEquality(Type type, bool expected)
    {
        TypeInspection.IsRecord(type).ShouldBe(expected);
        ReflectionShapeProvider.Instance.GetShape(type).IsRecord.ShouldBe(expected);
    }

    [Theory]
    [InlineData(typeof(EquatableStruct), true)]
    [InlineData(typeof(EqualsOverrideStruct), true)]
    [InlineData(typeof(EquatableClass), true)]
    [InlineData(typeof(RecordClass), true)]
    [InlineData(typeof(RecordStruct), true)]
    [InlineData(typeof(PlainStruct), false)]
    [InlineData(typeof(PlainClass), false)]
    [InlineData(typeof(ValueTuple<int, int>), false)]
    [InlineData(typeof(Tuple<int, int>), false)]
    [InlineData(typeof(KeyValuePair<string, int>), false)]
    [InlineData(typeof(Memory<int>), false)]
    [InlineData(typeof(ReadOnlyMemory<int>), false)]
    [InlineData(typeof(ReadOnlySequence<int>), false)]
    [InlineData(typeof(GenericEqualsOverloadClass), true)]
    [InlineData(typeof(GenericEqualsOverloadStruct), true)]
    [InlineData(typeof(GenericEqualsOverloadRecord), true)]
    [InlineData(typeof(GenericEqualsOfObjectWithOverride), true)]
    [InlineData(typeof(GenericEqualsOfObjectWithoutOverride), false)]
    [InlineData(typeof(EquatableToTwoInterfaces), true)]
    public void DefinesEqualityMatchesBetweenTypeInspectionAndShapeProvider(Type type, bool expected)
    {
        TypeInspection.DefinesEquality(type).ShouldBe(expected);
        ReflectionShapeProvider.Instance.GetShape(type).DefinesEquality.ShouldBe(expected);
    }

    [Fact]
    public void TypeDisplayNameFormatsAnonymousNullableArraysAndNestedGenericsConsistently()
    {
        var anonymous = new { A = 1, B = "x" }.GetType();

        TypeInspection.IsAnonymous(anonymous).ShouldBeTrue();
        TypeDisplayName.Full(anonymous).ShouldBe("<anonymous type>");
        TypeDisplayName.Short(anonymous).ShouldBe("<anonymous type>");

        TypeDisplayName.Full(typeof(int?)).ShouldBe("System.Int32?");
        TypeDisplayName.Short(typeof(int?)).ShouldBe("Int32?");

        TypeDisplayName.Full(typeof(int[,])).ShouldBe("System.Int32[,]");
        TypeDisplayName.Short(typeof(int[,])).ShouldBe("Int32[,]");

        TypeDisplayName.Full(typeof(List<int?>)).ShouldBe("System.Collections.Generic.List<System.Int32?>");
        TypeDisplayName.Short(typeof(List<int?>)).ShouldBe("List<Int32?>");

        TypeDisplayName.Full(typeof(OuterGeneric<int>.Inner)).ShouldBe(
            "Shouldly.Tests.InternalTests.TypeInspectionTests+OuterGeneric+Inner<System.Int32>");
        TypeDisplayName.Short(typeof(OuterGeneric<int>.Inner)).ShouldBe("Inner<Int32>");

        TypeDisplayName.OpenGeneric(typeof(List<int>)).ShouldBe("List<>");
        TypeDisplayName.OpenGeneric(typeof(Dictionary<string, int>)).ShouldBe("Dictionary<,>");
        TypeDisplayName.OpenGeneric(typeof(OuterGeneric<int>)).ShouldBe("TypeInspectionTests.OuterGeneric<>");
        TypeDisplayName.OpenGeneric(typeof(OuterGeneric<int>.Inner)).ShouldBe("TypeInspectionTests.OuterGeneric<>.Inner");
    }

    [Fact]
    public void TypeDisplayNameWritesATypeAsCSharpDoes()
    {
        TypeDisplayName.CSharp(typeof(List<int?>)).ShouldBe("System.Collections.Generic.List<System.Int32?>");
        TypeDisplayName.CSharp(typeof(int[][,])).ShouldBe("System.Int32[][,]");
        TypeDisplayName.CSharp(typeof(OuterGeneric<int>.Inner)).ShouldBe(
            "Shouldly.Tests.InternalTests.TypeInspectionTests.OuterGeneric<System.Int32>.Inner");
        TypeDisplayName.CSharp(typeof(Dictionary<string, long>.KeyCollection)).ShouldBe(
            "System.Collections.Generic.Dictionary<System.String, System.Int64>.KeyCollection");
        TypeDisplayName.CSharp(typeof(@event)).ShouldBe("Shouldly.Tests.InternalTests.TypeInspectionTests.@event");
    }

    [Theory]
    [MemberData(nameof(BuiltInAndFrameworkLeafTypes))]
    public void PreviouslyHardcodedBclAndDelegateTypesAreClassifiedAsLeaves(Type type)
    {
        ReflectionShapeProvider.Instance.GetShape(type).Kind.ShouldBe(EquivalencyNodeKind.Leaf);
    }

    [Theory]
    [InlineData(typeof(EquatableStruct))]
    [InlineData(typeof(EqualsOverrideStruct))]
    [InlineData(typeof(CustomEqualsRecordStruct))]
    [InlineData(typeof(RecordStruct))]
    [InlineData(typeof(PlainStruct))]
    [InlineData(typeof(EquatableClass))]
    [InlineData(typeof(CustomEqualsRecordClass))]
    [InlineData(typeof(RecordClass))]
    [InlineData(typeof(PlainClass))]
    public void UserTypesWithPublicMembersAreComparedByThemWhateverTheirEquality(Type type)
    {
        ReflectionShapeProvider.Instance.GetShape(type).Kind.ShouldBe(EquivalencyNodeKind.Complex);
    }

    public static TheoryData<Type> BuiltInAndFrameworkLeafTypes =>
    [
        typeof(decimal),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
        typeof(Uri),
        typeof(Version),
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(Half),
        typeof(Int128),
        typeof(UInt128),
        typeof(Rune),
        typeof(BigInteger),
        typeof(string).GetType(), // RuntimeType (MemberInfo)
        typeof(string).GetMethod(nameof(string.Trim), Type.EmptyTypes)!.GetType(), // RuntimeMethodInfo (MemberInfo)
        typeof(Action),
        typeof(CustomTransform),
    ];

    private delegate int CustomTransform(int x);

    private record RecordClass(int A, string B);

    private record DerivedRecordClass(int A, string B, int C) : RecordClass(A, B);

    private record struct RecordStruct(int A, string B);

    private readonly record struct ReadOnlyRecordStruct(int A, string B);

    private sealed record CustomEqualsRecordClass(int A, string B)
    {
        public bool Equals(CustomEqualsRecordClass? other) => other is not null && A == other.A;

        public override int GetHashCode() => A;
    }

    private readonly record struct CustomEqualsRecordStruct(int A, string B)
    {
        public bool Equals(CustomEqualsRecordStruct other) => A == other.A;

        public override int GetHashCode() => A;
    }

    private struct PlainStruct
    {
        public int A { get; set; }
    }

#pragma warning disable CA1067
    private readonly struct EquatableStruct(int a) : IEquatable<EquatableStruct>
    {
        public int A { get; } = a;

        public bool Equals(EquatableStruct other) => A == other.A;
    }
#pragma warning restore CA1067

    private readonly struct EqualsOverrideStruct(int a)
    {
        public int A { get; } = a;

        public override bool Equals(object? obj) => obj is EqualsOverrideStruct other && A == other.A;

        public override int GetHashCode() => A;
    }

    private sealed class @event;

    private sealed class PlainClass
    {
        public int A { get; set; }
    }

    private sealed class EquatableClass(int a) : IEquatable<EquatableClass>
    {
        public int A { get; } = a;

        public bool Equals(EquatableClass? other) => other is not null && A == other.A;

        public override bool Equals(object? obj) => obj is EquatableClass other && Equals(other);

        public override int GetHashCode() => A;
    }

    // Types whose Equals overloads Type.GetMethod can't choose between, and throws AmbiguousMatchException for (#1536).
    private sealed class GenericEqualsOverloadClass(int a) : IEquatable<GenericEqualsOverloadClass>
    {
        public int A { get; } = a;

        public bool Equals(GenericEqualsOverloadClass? other) => other is not null && A == other.A;

        public bool Equals<TComparer>(GenericEqualsOverloadClass? other)
            where TComparer : IEqualityComparer<GenericEqualsOverloadClass>, new() => new TComparer().Equals(this, other!);

        public override bool Equals(object? obj) => Equals(obj as GenericEqualsOverloadClass);

        public override int GetHashCode() => A;
    }

#pragma warning disable CA1067
    private readonly struct GenericEqualsOverloadStruct(int a) : IEquatable<GenericEqualsOverloadStruct>
    {
        public int A { get; } = a;

        public bool Equals(GenericEqualsOverloadStruct other) => A == other.A;

        public bool Equals<TComparer>(GenericEqualsOverloadStruct other)
            where TComparer : IEqualityComparer<GenericEqualsOverloadStruct>, new() => new TComparer().Equals(this, other!);
    }

    private interface IFirst;

    private interface ISecond;

    private sealed class EquatableToTwoInterfaces : IFirst, ISecond, IEquatable<IFirst>, IEquatable<ISecond>
    {
        public int A { get; set; }

        public bool Equals(IFirst? other) => true;

        public bool Equals(ISecond? other) => true;
    }
#pragma warning restore CA1067

    private sealed record GenericEqualsOverloadRecord(int A)
    {
        public bool Equals<TComparer>(GenericEqualsOverloadRecord? other)
            where TComparer : IEqualityComparer<GenericEqualsOverloadRecord>, new() => new TComparer().Equals(this, other!);
    }

    private sealed class GenericEqualsOfObjectWithOverride
    {
        public int A { get; set; }

        public bool Equals<TComparer>(object? obj)
            where TComparer : IEqualityComparer<object>, new() => new TComparer().Equals(this, obj!);

        public override bool Equals(object? obj) => obj is GenericEqualsOfObjectWithOverride other && A == other.A;

        public override int GetHashCode() => A;
    }

    private sealed class GenericEqualsOfObjectWithoutOverride
    {
        public int A { get; set; }

        public bool Equals<TComparer>(object? obj)
            where TComparer : IEqualityComparer<object>, new() => new TComparer().Equals(this, obj!);
    }

    private sealed class OuterGeneric<T>
    {
        public sealed class Inner
        {
            public T? Value { get; set; }
        }
    }
}
