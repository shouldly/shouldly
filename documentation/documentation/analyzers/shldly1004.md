# SHLDLY1004: The returned work is never awaited or run

**Severity:** warning.

```csharp
Should.NotThrow(() => cache.SaveAsync(item)); // SaveAsync returns a ValueTask
```

`Should.NotThrow` waits for a `Task`, but not for a `ValueTask`. It treats one like any other return value, and passes as soon as it has it, whatever happens to the work afterwards. In the same way, `Should.CompleteIn` only times how long it takes to return the `ValueTask`.

The same goes for anything else that can be awaited, such as a library's own task type, or what `ConfigureAwait` returns: `Should.NotThrow(() => client.SaveAsync().ConfigureAwait(false))`.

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
- Work that a lambda starts in a block and doesn't return, as in `() => { cache.SaveAsync(item); }`. It is still never awaited, so return it from an async lambda in the same way.
- An object that can be enumerated asynchronously but is more than that, such as an Entity Framework `DbSet<T>`. Only a delegate whose return type is `IAsyncEnumerable<T>` itself is reported.
- A type that is only awaitable through a `GetAwaiter` extension method.
- `NotThrow` when you use what it returns, as in `await Should.NotThrow(() => cache.SaveAsync(item))`.
