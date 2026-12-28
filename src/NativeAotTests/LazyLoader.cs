// Stands in for EF Core's own, which Shouldly recognizes by this name.
namespace Microsoft.EntityFrameworkCore.Infrastructure;

internal interface ILazyLoader;

internal sealed class LazyLoader : ILazyLoader;
