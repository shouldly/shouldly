using Microsoft.CodeAnalysis;

namespace Shouldly.Analyzers;

/// <summary>
/// The types the rules ask about, as the project being analyzed sees them.
/// </summary>
internal sealed class KnownSymbols
{
    private readonly INamedTypeSymbol _should;
    private readonly INamedTypeSymbol? _task;
    private readonly INamedTypeSymbol? _valueTask;
    private readonly INamedTypeSymbol? _valueTaskOfT;
    private readonly INamedTypeSymbol? _asyncEnumerable;
    private readonly INamedTypeSymbol? _notifyCompletion;

    private KnownSymbols(INamedTypeSymbol should, Compilation compilation)
    {
        _should = should;
        _task = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
        _valueTask = compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask");
        _valueTaskOfT = compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1");
        _asyncEnumerable = compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerable`1");
        _notifyCompletion = compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.INotifyCompletion");
    }

    /// <summary>
    /// The symbols, or null when the project doesn't reference Shouldly.
    /// </summary>
    public static KnownSymbols? Find(Compilation compilation) =>
        compilation.GetTypeByMetadataName("Shouldly.Should") is { } should ? new(should, compilation) : null;

    /// <summary>
    /// Whether a method is one of Shouldly's own assertions: a method of <c>Should</c>, or a <c>Should*</c> extension.
    /// </summary>
    public bool IsAssertion(IMethodSymbol method) =>
        SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, _should.ContainingAssembly)
        && (method.IsExtensionMethod
            ? method.Name.StartsWith("Should", StringComparison.Ordinal)
            : SymbolEqualityComparer.Default.Equals(method.ContainingType, _should));

    public bool IsTask(ITypeSymbol? type)
    {
        for (; type != null; type = type.BaseType)
        {
            if (Is(type, _task))
                return true;
        }

        return false;
    }

    public bool IsValueTask(ITypeSymbol? type) => Is(type, _valueTask) || Is(type, _valueTaskOfT);

    public bool IsAsyncEnumerable(ITypeSymbol? type) => Is(type, _asyncEnumerable);

    /// <summary>
    /// Whether a type is what <c>GetAwaiter</c> returns for something that can be awaited. The compiler asks for
    /// <c>IsCompleted</c> and <c>GetResult</c> too, but nothing implements this interface without being an awaiter.
    /// </summary>
    public bool IsAwaiter(ITypeSymbol type) => type.AllInterfaces.Any(implemented => Is(implemented, _notifyCompletion));

    private static bool Is(ITypeSymbol? type, INamedTypeSymbol? known) =>
        known != null && SymbolEqualityComparer.Default.Equals(type?.OriginalDefinition, known);
}
