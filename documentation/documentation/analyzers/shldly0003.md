# SHLDLY0003: An async assertion is not awaited

**Severity:** error. **Code fix:** yes, in a method that is already async.

```csharp
[Fact]
public void RejectsAnUnknownUser()
{
    Should.ThrowAsync<UnknownUserException>(() => service.LoadAsync("nobody"));
}
```

`ThrowAsync`, `NotThrowAsync` and the other async assertions report a failure through the task they return. If nothing awaits it, the test passes whether or not the assertion does. The compiler's own warning, CS4014, doesn't appear here, because the test isn't async.

## How to fix it

Await the assertion, and make the test return a `Task`:

```csharp
[Fact]
public async Task RejectsAnUnknownUser()
{
    await Should.ThrowAsync<UnknownUserException>(() => service.LoadAsync("nobody"));
}
```

In a condition of `ShouldSatisfy`, which can't be async, use the assertion that waits instead, such as `Should.Throw`.

## What it doesn't report

A task that is stored, returned or passed on, or one that is discarded on purpose with `_ =`.
