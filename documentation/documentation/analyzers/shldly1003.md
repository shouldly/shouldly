# SHLDLY1003: The assertion checks the task, not its result

**Severity:** warning.

```csharp
repository.FindAsync(1).ShouldNotBeNull();
```

`FindAsync` returns a task, which is never null, so this passes even when nothing is found. The same goes for `ShouldNotBe`, `ShouldNotBeSameAs`, `ShouldNotBeOfType` and `ShouldNotBeAssignableTo`, and for a `ValueTask`.

## How to fix it

Await the task first. The parentheses matter: `await repository.FindAsync(1).ShouldNotBeNull()` still checks the task.

```csharp
(await repository.FindAsync(1)).ShouldNotBeNull();
```

## What it doesn't report

- A task in a property or field, such as `BackgroundService.ExecuteTask`, which can be null.
- A null check on what a method returns as a `Task?`, with nullable reference types enabled.
- A task in a local variable that the test also awaits, or uses in some other way.
- A comparison of two tasks, or a check that a `Task` isn't exactly a `Task`, or a type derived from it.
- Assertions that fail when they are given a task, such as `ShouldBeNull`.
