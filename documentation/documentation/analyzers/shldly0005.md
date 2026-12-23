# SHLDLY0005: The returned work is never awaited or run

**Severity:** warning.

```csharp
Should.NotThrow(() => cache.SaveAsync(item)); // SaveAsync returns a ValueTask
```

`Should.NotThrow` waits for a `Task`, but not for a `ValueTask`. It treats one like any other return value, and passes as soon as it has it, whatever happens to the work afterwards. In the same way, `Should.CompleteIn` only times how long it takes to return the `ValueTask`.

The rule also reports an `IAsyncEnumerable<T>`, which does nothing until it is enumerated, and a delegate that is returned instead of called: `Should.NotThrow(() => handler)`.

## How to fix it

Pass an async lambda, which returns a `Task`:

```csharp
Should.NotThrow(async () => await cache.SaveAsync(item));

// Or, in an async test:
await Should.NotThrowAsync(async () => await cache.SaveAsync(item));
```

For a delegate, pass the delegate itself:

```csharp
Should.NotThrow(handler);
```

## What it doesn't report

- `Should.Throw`, which fails if the exception isn't thrown straight away.
- `NotThrow` when you use what it returns, as in `await Should.NotThrow(() => cache.SaveAsync(item))`.
