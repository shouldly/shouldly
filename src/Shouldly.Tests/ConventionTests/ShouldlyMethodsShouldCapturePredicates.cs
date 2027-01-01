using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using TestStack.ConventionTests;
using TestStack.ConventionTests.ConventionData;

namespace Shouldly.Tests.ConventionTests;

/// <summary>
/// Verifies that a public Shouldly method that takes an <see cref="Expression{TDelegate}"/> also captures its source
/// text with <see cref="CallerArgumentExpressionAttribute"/>. Without it the message can only show the expression
/// tree, where constants are inlined, enum values are numbers and static members have lost their type.
/// </summary>
public class ShouldlyMethodsShouldCapturePredicates : IConvention<Types>
{
    public void Execute(Types data, IConventionResultContext result)
    {
        var failingParameters =
            from type in data
            from method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            from parameter in method.GetParameters()
            where typeof(LambdaExpression).IsAssignableFrom(parameter.ParameterType)
            where !method.GetParameters().Any(p => CapturedParameter(p) == parameter.Name)
            orderby type.Name, method.Name
            select $"{type.Name}.{method.FormatMethod()} doesn't capture {parameter.Name}";

        result.Is(
            "The following expression parameters have no [CallerArgumentExpression] parameter that captures them",
            failingParameters);
    }

    // By FullName, as in ShouldlyMethodsShouldHaveActualExpressionParameter.
    private static string? CapturedParameter(ParameterInfo parameter) =>
        parameter.GetCustomAttributesData()
            .Where(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.CallerArgumentExpressionAttribute")
            .Select(a => (string?)a.ConstructorArguments[0].Value)
            .FirstOrDefault();

    public string ConventionReason => "A failure message should show a condition as it was written.";
}
