---
status: accepted
---

# A net11.0 build, to read unions without reflection

Shouldly reads a C# 15 union as what it holds, which its `Value` property says. .NET 11 has an interface for that, `IUnion`, and the compiler implements it for every `union` declaration.

[#1524](https://github.com/shouldly/shouldly/pull/1524) had dropped the `net11.0` build, as its IL was the same as `net10.0`'s. It is back, because only a build that references .NET 11 can test for its `IUnion`.

## Why a polyfill isn't enough

A project for an older .NET declares `UnionAttribute` and `IUnion` itself, or gets them from a package. Each assembly then has its own. An `IUnion` in Shouldly would be one more that no union implements, so Shouldly recognises the attribute by name, and reads `Value` by reflection.

That works until the app is trimmed. Nothing is seen to use `Value`, so NativeAOT removes it, also on .NET 11 when the app gets Shouldly's `net10.0` build. It then took the union for an ordinary value, and `pet.ShouldNotBeOfType<Dog>()` passed for a `Dog`.

## Both ways

- **`IUnion`, in the `net11.0` build.** It needs no reflection, no generated code and nothing from the user.
- **By name, in every build**, for unions compiled for an older .NET, and hand-written ones, which needn't implement `IUnion`.
- **Generated code for the second kind.** `Shouldly.SourceGeneration` registers how to read each union it meets, with `EquivalencyShapeRegistry.AddUnion`. All assertions use it, not only `ShouldBeEquivalentTo`. It also generates the shapes of the types a union can hold.
- **Otherwise it throws.** Trimming leaves the attribute, so a union that can't be read is still known to be one. Taking it for an ordinary value would compare less than was asked, as with [an unknown shape](0003-generated-equivalency-shapes.md).

## Consequences

- `Shouldly.Tests` runs on .NET 8, 10 and 11, once for each .NET build in the package.
- `NetStandardTests` runs the union scenarios against the `netstandard2.0` build.
- `test-nativeaot.ps1` covers a `union`, a hand-written union, and one that can't be read.
- When .NET 10 is out of support, the `net10.0` build can go. Reading by name can't, as hand-written unions need it.
