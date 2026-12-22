#if NETFRAMEWORK
namespace Shouldly.Tests.ConventionTests;

/// <summary>
/// .NET Framework projects use Shouldly's netstandard2.0 build. One that pins System.Memory 4.5.5, as dotnet/msbuild
/// does, fails to compile with CS1705 if that build references a higher assembly version (#1459).
/// </summary>
public class SystemMemoryIsHeld
{
    [Fact]
    public void ReferencesNothingNewerThanPackage455()
    {
        var systemMemory = typeof(Should).Assembly
            .GetReferencedAssemblies()
            .Single(_ => _.Name == "System.Memory");

        // The assembly version in the 4.5.5 package
        systemMemory.Version.ShouldBeLessThanOrEqualTo(new Version(4, 0, 1, 2));
    }
}
#endif
