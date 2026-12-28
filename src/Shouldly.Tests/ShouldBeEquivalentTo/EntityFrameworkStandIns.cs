// Shouldly recognizes EF Core's lazy loader by its full name, so that it needn't depend on EF Core. This stands in for
// the real one, and has the same name.
namespace Microsoft.EntityFrameworkCore.Infrastructure;

public interface ILazyLoader;

public sealed class LazyLoader : ILazyLoader;
