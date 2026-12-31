#if NETCOREAPP
using System.Reflection;
using PublicApiGenerator;

namespace Shouldly.Tests.ConventionTests
{
    public class ApprovePublicApi
    {
        // In the net8.0 build OverloadResolutionPriorityAttribute is a polyfill, which the generator leaves out as internal.
#if !NET8_0
        [Fact]
        public void ShouldlyApi()
        {
            var publicApi = GenerateApi(typeof(Should).Assembly);
            publicApi.ShouldMatchApproved(b => b.WithFileExtension("cs"));
        }
#endif

        [Fact]
        public void DiffEngineApi()
        {
            var publicApi = GenerateApi(typeof(DiffEngineDiffViewer).Assembly);
            publicApi.ShouldMatchApproved(b => b.WithFileExtension("cs"));
        }

        private static string GenerateApi(Assembly assembly)
        {
            var options = new ApiGeneratorOptions
            {
                IncludeAssemblyAttributes = false,
                IncludeTypes = [.. assembly.GetTypes().Where(x => !x.IsDefined(typeof(ObsoleteAttribute)))]
            };
            return assembly.GeneratePublicApi(options);
        }
    }
}
#endif