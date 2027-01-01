---
status: accepted
---

# Generated equivalency shapes, from the calls themselves

`ShouldBeEquivalentTo` learns about types from a shape provider. The one in the box uses reflection, which finds no members on a type that trimming or NativeAOT has stripped. `Shouldly.SourceGeneration` generates the shapes instead. The [roadmap](https://github.com/shouldly/shouldly/issues/1265) planned such a package on top of PolyType, with an attribute for each compared type.

## Inspired by PolyType, with a generator of our own

This design is heavily inspired by [PolyType](https://github.com/eiriktsarpalis/PolyType), Eirik Tsarpalis's excellent library for generic programming in .NET. Describing a type as a shape, which either reflection or a source generator can provide, is an approach we learned from it, along with much of the vocabulary.

What kept us from building on it directly is what tests compare: often anonymous types and private nested types. PolyType's reflection provider handles both, but reflection is what this package is there to avoid. Its source generator (tried with 1.4.1 and 2.0.0-rc.4) handles neither: it reports a private type as PT0005, and has to be given a type by name, which an anonymous type doesn't have. Its shapes also don't say what Shouldly needs to know beyond members: whether a type defines its own equality, is a record, or keeps an order.

So the generator is Shouldly's own, and works from the `ShouldBeEquivalentTo` calls. No attribute is needed for a type it can see there.

- **Anonymous types** are written out as an example with the same properties, which the compiler gives the same type.
- **Private types**, and the few members C# code can't read (a private getter, one marked `[Obsolete]` as an error), are where the generated code still uses reflection. They are looked up with `Type.GetType` and a constant name, and read with the `PropertyInfo`. The trimmer understands that and keeps them. `UnsafeAccessorType`, the obvious alternative, doesn't support value types: under NativeAOT, reading a private struct with it returned garbage rather than failing.

## Reading, model, writing

The generator is split in three, so that each part can be tested alone:

- `Reading` is the only code that looks at the compiler's symbols. It says what there is to generate as the records in `Model`.
- `Model` holds no symbols, syntax or locations, and its records are equal when they say the same. That is what lets the compiler skip the steps an edit doesn't affect. `IncrementalTests` checks both.
- `Writing` turns the model into C#, and depends on nothing else, so `ShapeWriterTests` needs no compilation.

What generated code can't do is left out of the model where possible. A member it reads names a `TypeReference.Writable`, so a cast to a private type can't be expressed.

## The rules exist twice

What `ReflectionShapeProvider` says of a `Type`, the generator's `TypeTraits` says of a symbol. That is the cost of this design, and it is held in check by tests rather than by sharing code:

- `ShapeParityTests` compares every generated shape with what reflection says of the same type.
- The `ShouldBeEquivalentTo` scenarios in Shouldly.Tests run a second time in Shouldly.SourceGeneration.Tests, with reflection off, against the same approved messages.

A change to `ReflectionShapeProvider` needs the same change in `TypeTraits`.

Neither runs trimmed. `test-nativeaot.ps1` publishes a small app with NativeAOT, against the packages that were just built, and CI runs it on each operating system.

## Unknown types throw

A generated provider can't know every type. It throws for one it doesn't know, and never compares a value by the type it is declared as, which could have fewer members. .NET's collections are the exception: a LINQ iterator or a collection expression is no more than its items, so it needs no shape. Nor does an object compared with itself, such as a mock, whose type is made at run time.

A proxy made at run time, such as EF Core's for lazy loading, can't have a generated shape, and with either provider is compared as the class it derives from. That can compare less than the value has, which `ProxiedType` limits: the class must be a compiled one that isn't abstract, so that types made at run time to hold data are still compared as what they are.

The error names every type the comparison got to that needs an attribute, not only the first, as each would otherwise take another run to find. So once a shape is missing, and the app isn't trimmed, the comparison goes on by reflection. That only finds the other types: the assertion throws whatever the outcome. A type that another of the attributes covers is left out.

With reflection on, a type without a generated shape falls back to it. The package turns reflection off for a project with `PublishAot` or `PublishTrimmed`, in ordinary runs too, so that a missing shape is found before publishing.

## A package of its own

Unlike the [analyzers](0002-analyzers-in-the-main-package.md), which are for people who don't know they need them, this is for people who have asked for trimming, and it adds code to their assembly. The error they get without it names the package.

It is named for what it does rather than for equivalency, the one feature it covers so far, so that generated code for another part of Shouldly could go in it too. What is particular to equivalency, such as the attribute and the feature switch, says so in its own name.

The generated code calls `EquivalencyShapeRegistry` in Shouldly, which is public but hidden from IntelliSense. Code already compiled into other assemblies calls it, so its members can be added to but not changed.
