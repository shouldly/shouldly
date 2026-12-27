using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Shouldly.Equivalency.SourceGeneration.Model;
using Shouldly.Equivalency.SourceGeneration.Reading;
using Shouldly.Equivalency.SourceGeneration.Writing;

namespace Shouldly.Equivalency.SourceGeneration;

/// <summary>
/// Generates the shapes <c>ShouldBeEquivalentTo</c> compares by, for the types its calls mention and those marked with
/// <c>[GenerateEquivalencyShape]</c>, and registers them when the assembly is loaded.
/// </summary>
/// <remarks>
/// It works in three parts. Reading turns the compiler's symbols into the records in Model, which hold no symbols and
/// are equal when they say the same, so that the compiler can skip what an edit doesn't change. Writing turns those
/// records into C#, and knows nothing of the compilation. This class only connects the two.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class EquivalencyShapeGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var calls = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => RequestReader.MayBeCall(node),
                static (syntax, cancellationToken) => RequestReader.ReadCall(syntax, cancellationToken))
            .Where(static request => request is not null)
            .Select(static (request, _) => request!)
            .WithTrackingName(TrackingNames.Calls);

        var attributes = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                RequestReader.AttributeName,
                static (_, _) => true,
                static (syntax, cancellationToken) => RequestReader.ReadAttributes(syntax, cancellationToken))
            .WithTrackingName(TrackingNames.Attributes);

        // Without these the generated code wouldn't compile. A project for .NET Framework has no module initializers
        // and nothing to trim, and goes on using reflection.
        var canRegister = context.CompilationProvider.Select(static (compilation, _) =>
            compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp9 } &&
            compilation.GetTypeByMetadataName("Shouldly.Equivalency.EquivalencyShapeRegistry") is not null &&
            compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.ModuleInitializerAttribute") is not null);

        var requests = calls.Collect().Combine(attributes.Collect()).Combine(canRegister)
            .Select(static (source, _) => source.Right ? source.Left.Left.AddRange(source.Left.Right) : ImmutableArray<ShapeRequest>.Empty);

        // Apart, so that an edit that only moves a problem to another line doesn't write the shapes again.
        var shapes = requests.Select(static (requests, _) => ShapeRequest.ShapesOf(requests)).WithTrackingName(TrackingNames.Shapes);
        var problems = requests.Select(static (requests, _) => ShapeRequest.ProblemsOf(requests)).WithTrackingName(TrackingNames.Problems);

        context.RegisterSourceOutput(shapes, static (output, shapes) =>
        {
            if (shapes.Count > 0)
                output.AddSource("EquivalencyShapes.g.cs", SourceText.From(ShapeWriter.Write(shapes), Encoding.UTF8));
        });

        // This runs on every edit, which costs next to nothing.
        context.RegisterSourceOutput(problems.Combine(context.CompilationProvider), static (output, source) =>
        {
            foreach (var problem in source.Left)
                output.ReportDiagnostic(problem.ToDiagnostic(source.Right));
        });
    }
}
