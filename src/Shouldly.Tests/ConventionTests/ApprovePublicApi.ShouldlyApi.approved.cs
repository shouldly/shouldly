namespace Shouldly
{
    public class ActualShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ActualShouldlyMessage(object? actual, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public enum Case
    {
        Sensitive = 0,
        Insensitive = 1,
    }
    public enum DiffStyle
    {
        Unicode = 0,
        Ascii = 1,
    }
    [Shouldly.ShouldlyMethods]
    public static class DynamicShould
    {
        [System.Diagnostics.CodeAnalysis.RequiresDynamicCode("DynamicShould.HaveProperty binds a dynamic get-member operation when the instance" +
            " is a dynamic object whose meta-object reports no member names.")]
        [System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("DynamicShould.HaveProperty reflects over the runtime type\'s public properties whe" +
            "n the instance is a plain CLR object. The trimmer cannot statically determine wh" +
            "ich properties are read.")]
        public static void HaveProperty(System.Func<object?> dynamicTestObject, string propertyName, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dynamicTestObject")] string? actualExpression = null) { }
        public static TException Throw<TException>(System.Action actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
    }
    public class EquivalencyOptions
    {
        public EquivalencyOptions() { }
        public bool IgnoreOrder { get; set; }
        public System.Collections.Generic.ICollection<string> MembersToIgnore { get; }
        public Shouldly.EquivalencyOptions UseEquality<T>(System.Collections.Generic.IEqualityComparer<T> comparer) { }
        public Shouldly.EquivalencyOptions UseEquality<T>(System.Func<T, T, bool> equal) { }
        public Shouldly.EquivalencyOptions UseOwnEquality(System.Func<System.Type, bool> predicate) { }
        public Shouldly.EquivalencyOptions UseOwnEquality(System.Type type) { }
        public Shouldly.EquivalencyOptions UseOwnEquality<T>() { }
    }
    public enum EscapeStyle
    {
        CStyle = 0,
        ControlPictures = 1,
        Descriptive = 2,
    }
    public class ExpectedActualShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ExpectedActualShouldlyMessage(object? expected, object? actual, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public class ExpectedActualToleranceShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ExpectedActualToleranceShouldlyMessage(object? expected, object? actual, object tolerance, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public class ExpectedActualWithCaseSensitivityShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ExpectedActualWithCaseSensitivityShouldlyMessage(object? expected, object? actual, Shouldly.Case? caseSensitivity, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public class ExpectedEquivalenceShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ExpectedEquivalenceShouldlyMessage(object? expected, object? actual, System.Collections.Generic.IEnumerable<string> path, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public class ExpectedShouldlyMessage : Shouldly.ShouldlyMessage
    {
        public ExpectedShouldlyMessage(object? expected, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public delegate string FilenameGenerator(Shouldly.TestMethodInfo testMethodInfo, string? discriminator, string fileType, string fileExtension);
    [System.AttributeUsage(System.AttributeTargets.Assembly | System.AttributeTargets.Class | System.AttributeTargets.Struct, AllowMultiple=true, Inherited=false)]
    public sealed class GenerateEquivalencyShapeAttribute : System.Attribute
    {
        public GenerateEquivalencyShapeAttribute() { }
        public GenerateEquivalencyShapeAttribute(System.Type type) { }
        public System.Type? Type { get; }
    }
    [Shouldly.ShouldlyMethods]
    public static class GuidShouldBeTestExtensions
    {
        public static void ShouldBeEmpty(this System.Guid actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeEmpty(this System.Guid actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    public interface IDiffViewer
    {
        void Launch(string receivedFile, string approvedFile);
    }
    [Shouldly.ShouldlyMethods]
    public static class ObjectGraphTestExtensions
    {
        public static void ShouldBeEquivalentTo([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this object? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] object? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeEquivalentTo([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this object? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] object? expected, Shouldly.EquivalencyOptions options, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class Should
    {
        public static void CompleteIn(System.Action action, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void CompleteIn(System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void CompleteIn(System.Threading.Tasks.Task actual, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static T CompleteIn<T>(System.Func<System.Threading.Tasks.Task<T>> actual, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static T CompleteIn<T>(System.Func<T> function, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("function")] string? actualExpression = null) { }
        public static T CompleteIn<T>(System.Threading.Tasks.Task<T> actual, System.TimeSpan timeout, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void NotThrow(System.Action action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void NotThrow(System.Func<System.Threading.Tasks.Task> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static void NotThrow(System.Threading.Tasks.Task action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void NotThrow(System.Func<System.Threading.Tasks.Task> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static void NotThrow(System.Threading.Tasks.Task action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void NotThrow<TException>(System.Action action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static void NotThrow<TException>(System.Func<System.Threading.Tasks.Task> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static T NotThrow<T>(System.Func<System.Threading.Tasks.Task<T>> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static T NotThrow<T>(System.Func<T> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static T NotThrow<T>(System.Threading.Tasks.Task<T> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void NotThrow<TException>(System.Func<System.Threading.Tasks.Task> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static T NotThrow<T>(System.Func<System.Threading.Tasks.Task<T>> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static T NotThrow<T>(System.Threading.Tasks.Task<T> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static System.Threading.Tasks.Task NotThrowAsync(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task NotThrowAsync(System.Threading.Tasks.Task task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
        public static System.Threading.Tasks.Task NotThrowAsync<TException>(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static System.Threading.Tasks.Task<T> NotThrowAsync<T>(System.Func<System.Threading.Tasks.Task<T>> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void Satisfy(System.Action[] conditions, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("conditions")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Func<object?> actual, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Action actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Func<System.Threading.Tasks.Task> actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Func<object?> actual, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception Throw(System.Threading.Tasks.Task actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception Throw(System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception Throw(System.Threading.Tasks.Task actual, System.TimeSpan timeoutAfter, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static TException Throw<TException>(System.Action actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException Throw<TException>(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException Throw<TException>(System.Func<object?> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static TException Throw<TException>(System.Threading.Tasks.Task actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException Throw<TException>(System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static TException Throw<TException>(System.Threading.Tasks.Task actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static System.Threading.Tasks.Task<System.Exception> ThrowAsync(System.Func<System.Threading.Tasks.Task> actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task<System.Exception> ThrowAsync(System.Threading.Tasks.Task task, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
        public static System.Threading.Tasks.Task<TException> ThrowAsync<TException>(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task<TException> ThrowAsync<TException>(System.Threading.Tasks.Task task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ThrowExactly<TException>(System.Action actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ThrowExactly<TException>(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ThrowExactly<TException>(System.Func<object?> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ThrowExactly<TException>(System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static System.Threading.Tasks.Task<TException> ThrowExactlyAsync<TException>(System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
    }
    [System.Serializable]
    public class ShouldAssertException : System.Exception
    {
        public ShouldAssertException(string? message) { }
        public ShouldAssertException(string? message, System.Exception? innerException) { }
        public override string StackTrace { get; }
        public static Shouldly.ShouldlyFailure For(object? actual, string? customMessage, string? actualExpression, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = "") { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeBooleanExtensions
    {
        public static void ShouldBeFalse([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(true)] this bool actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeFalse([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(true)] this bool? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeTrue([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] this bool actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeTrue([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] this bool? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeCompletedSuccessfullyExtensions
    {
        public static void ShouldBeCompletedSuccessfully(this System.Threading.Tasks.Task task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
        public static T ShouldBeCompletedSuccessfully<T>(this System.Threading.Tasks.Task<T> task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeDecoratedWithExtensions
    {
        public static void ShouldBeDecoratedWith<T>(this System.Type actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.Attribute { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeDictionaryTestExtensions
    {
        public static void ShouldContainKey<TKey, TValue>(this System.Collections.Generic.IDictionary<TKey, TValue> dictionary, TKey key, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldContainKey<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> dictionary, TKey key, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldContainKeyAndValue<TKey, TValue>(this System.Collections.Generic.IDictionary<TKey, TValue> dictionary, TKey key, TValue val, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldContainKeyAndValue<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> dictionary, TKey key, TValue val, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldNotContainKey<TKey, TValue>(this System.Collections.Generic.IDictionary<TKey, TValue> dictionary, TKey key, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldNotContainKey<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> dictionary, TKey key, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldNotContainValueForKey<TKey, TValue>(this System.Collections.Generic.IDictionary<TKey, TValue> dictionary, TKey key, TValue val, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
        public static void ShouldNotContainValueForKey<TKey, TValue>(this System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<TKey, TValue>> dictionary, TKey key, TValue val, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("dictionary")] string? actualExpression = null)
            where TKey :  notnull { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeEnumerableTestExtensions
    {
        public static void ShouldAllBe<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldAllBe<T>(this System.ReadOnlySpan<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldAllBe<T>(this System.Span<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<string> actual, System.Collections.Generic.IEnumerable<string> expected, Shouldly.Case caseSensitivity, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBe(this System.ReadOnlySpan<string> actual, System.ReadOnlySpan<string> expected, Shouldly.Case caseSensitivity, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBe(this System.Span<string> actual, System.ReadOnlySpan<string> expected, Shouldly.Case caseSensitivity, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<string> actual, System.Collections.Generic.IEnumerable<string> expected, Shouldly.Case caseSensitivity, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeEmpty<T>([System.Diagnostics.CodeAnalysis.NotNull] this System.Collections.Generic.IEnumerable<T>? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeEmpty<T>(this System.ReadOnlySpan<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeEmpty<T>(this System.Span<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeInOrder<T>(this System.Collections.Generic.IEnumerable<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.ReadOnlySpan<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.Span<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeInOrder<T>(this System.Collections.Generic.IEnumerable<T> actual, Shouldly.SortDirection expectedSortDirection, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.ReadOnlySpan<T> actual, Shouldly.SortDirection expectedSortDirection, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.Span<T> actual, Shouldly.SortDirection expectedSortDirection, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeInOrder<T>(this System.Collections.Generic.IEnumerable<T> actual, Shouldly.SortDirection expectedSortDirection, System.Collections.Generic.IComparer<T>? customComparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.ReadOnlySpan<T> actual, Shouldly.SortDirection expectedSortDirection, System.Collections.Generic.IComparer<T>? customComparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeInOrder<T>(this System.Span<T> actual, Shouldly.SortDirection expectedSortDirection, System.Collections.Generic.IComparer<T>? customComparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNullOrEmpty<T>(this System.Collections.Generic.IEnumerable<T>? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeOfTypes<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Type[] expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeOfTypes<T>(this System.ReadOnlySpan<T> actual, System.Type[] expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeOfTypes<T>(this System.Span<T> actual, System.Type[] expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeSubsetOf<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Collections.Generic.IEnumerable<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeSubsetOf<T>(this System.ReadOnlySpan<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeSubsetOf<T>(this System.Span<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeSubsetOf<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Collections.Generic.IEnumerable<T> expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeSubsetOf<T>(this System.ReadOnlySpan<T> actual, System.ReadOnlySpan<T> expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeSubsetOf<T>(this System.Span<T> actual, System.ReadOnlySpan<T> expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeUnique<T>(this System.Collections.Generic.IEnumerable<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeUnique<T>(this System.ReadOnlySpan<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeUnique<T>(this System.Span<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeUnique<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeUnique<T>(this System.ReadOnlySpan<T> actual, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBeUnique<T>(this System.Span<T> actual, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain(this System.Collections.Generic.IEnumerable<double> actual, double expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain(this System.Collections.Generic.IEnumerable<float> actual, float expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain(this System.ReadOnlySpan<double> actual, double expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain(this System.ReadOnlySpan<float> actual, float expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain(this System.Span<double> actual, double expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain(this System.Span<float> actual, float expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain<T>(this System.Collections.Generic.IEnumerable<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.ReadOnlySpan<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.Span<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        public static void ShouldContain<T>(this System.Collections.Generic.IEnumerable<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.ReadOnlySpan<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.ReadOnlySpan<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.Span<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.Span<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, int expectedCount, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.ReadOnlySpan<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, int expectedCount, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldContain<T>(this System.Span<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, int expectedCount, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        public static void ShouldHaveCount<T>([System.Diagnostics.CodeAnalysis.NotNull] this System.Collections.Generic.IEnumerable<T>? actual, int expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static T ShouldHaveSingleItem<T>([System.Diagnostics.CodeAnalysis.NotNull] this System.Collections.Generic.IEnumerable<T>? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static T ShouldHaveSingleItem<T>(this System.ReadOnlySpan<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static T ShouldHaveSingleItem<T>(this System.Span<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeEmpty<T>([System.Diagnostics.CodeAnalysis.NotNull] this System.Collections.Generic.IEnumerable<T>? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotBeEmpty<T>(this System.ReadOnlySpan<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotBeEmpty<T>(this System.Span<T> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeNullOrEmpty<T>([System.Diagnostics.CodeAnalysis.NotNull] this System.Collections.Generic.IEnumerable<T>? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotContain<T>(this System.Collections.Generic.IEnumerable<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.ReadOnlySpan<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.Span<T> actual, T expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotContain<T>(this System.Collections.Generic.IEnumerable<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        public static void ShouldNotContain<T>(this System.Collections.Generic.IEnumerable<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.ReadOnlySpan<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.ReadOnlySpan<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.Span<T> actual, System.Linq.Expressions.Expression<System.Func<T, bool>> elementPredicate, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerArgumentExpression("elementPredicate")] string? predicateExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotContain<T>(this System.Span<T> actual, T expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeIntegerTestExtensions
    {
        public static void ShouldBe(this nuint actual, nuint expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this System.UIntPtr? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] System.UIntPtr? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this byte actual, byte expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this byte? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] byte? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this sbyte actual, sbyte expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this sbyte? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] sbyte? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this short actual, short expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this short? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] short? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this uint actual, uint expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this uint? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] uint? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this ulong actual, ulong expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this ulong? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] ulong? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this ushort actual, ushort expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this ushort? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] ushort? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this nuint actual, nuint expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this System.UIntPtr? actual, System.UIntPtr? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this byte actual, byte expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this byte? actual, byte? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this sbyte actual, sbyte expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this sbyte? actual, sbyte? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this short actual, short expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this short? actual, short? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this uint actual, uint expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this uint? actual, uint? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this ulong actual, ulong expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this ulong? actual, ulong? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this ushort actual, ushort expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this ushort? actual, ushort? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeNullExtensions
    {
        public static void ShouldBeNull<T>(this T? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T :  class { }
        public static void ShouldBeNull<T>(this T? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T :  struct { }
        public static T ShouldNotBeNull<T>([System.Diagnostics.CodeAnalysis.NotNull] this T? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T :  class { }
        public static T ShouldNotBeNull<T>([System.Diagnostics.CodeAnalysis.NotNull] this T? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T :  struct { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeStringTestExtensions
    {
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this string? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] string? expected, Shouldly.StringCompareShould options, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this string? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] string? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this string? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] string? expected, string? customMessage, Shouldly.StringCompareShould options, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNullOrEmpty(this string? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNullOrWhiteSpace(this string? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContain(this string actual, string expected, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContainAll(this string actual, string[] expectedValues, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContainAny(this string actual, string[] expectedValues, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldContainWithoutWhitespace(this string actual, object? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldEndWith([System.Diagnostics.CodeAnalysis.NotNull] this string? actual, string expected, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldMatch(this string actual, [System.Diagnostics.CodeAnalysis.StringSyntax("Regex")] string regexPattern, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this string? actual, string? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this string? actual, string? expected, Shouldly.StringCompareShould options, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeNullOrEmpty([System.Diagnostics.CodeAnalysis.NotNull] this string? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeNullOrWhiteSpace([System.Diagnostics.CodeAnalysis.NotNull] this string? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotContain(this string actual, string expected, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotContainAll(this string actual, string[] expectedValues, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotContainAny(this string actual, string[] expectedValues, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotEndWith(this string? actual, string expected, Shouldly.Case caseSensitivity, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotEndWith(this string? actual, string expected, string? customMessage = null, Shouldly.Case caseSensitivity = 0, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotMatch(this string actual, [System.Diagnostics.CodeAnalysis.StringSyntax("Regex")] string regexPattern, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotStartWith(this string? actual, string expected, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldStartWith([System.Diagnostics.CodeAnalysis.NotNull] this string? actual, string expected, Shouldly.Case caseSensitivity = 0, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldBeTestExtensions
    {
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<decimal> actual, System.Collections.Generic.IEnumerable<decimal> expected, decimal tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<double> actual, System.Collections.Generic.IEnumerable<double> expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<float> actual, System.Collections.Generic.IEnumerable<float> expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.DateTime actual, System.DateTime expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.DateTimeOffset actual, System.DateTimeOffset expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.TimeSpan actual, System.TimeSpan expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this decimal actual, decimal expected, decimal tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this double actual, double expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this float actual, float expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<decimal> actual, System.Collections.Generic.IEnumerable<decimal> expected, decimal tolerance, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<double> actual, System.Collections.Generic.IEnumerable<double> expected, double tolerance, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe(this System.Collections.Generic.IEnumerable<float> actual, System.Collections.Generic.IEnumerable<float> expected, double tolerance, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static void ShouldBe<T>([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this System.Collections.Generic.IEnumerable<T>? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] System.Collections.Generic.IEnumerable<T>? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>(this System.Memory<T> actual, System.Memory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>(this System.Memory<T> actual, System.ReadOnlyMemory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>(this System.ReadOnlyMemory<T> actual, System.ReadOnlyMemory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBe<T>(this System.ReadOnlySpan<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldBe<T>(this System.Span<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this T? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static void ShouldBe<T>([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this System.Collections.Generic.IEnumerable<T>? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] System.Collections.Generic.IEnumerable<T>? expected, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this T? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] T? expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBe<T>([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this System.Collections.Generic.IEnumerable<T>? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] System.Collections.Generic.IEnumerable<T>? expected, System.Collections.Generic.IEqualityComparer<T> comparer, bool ignoreOrder = false, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeAssignableTo(this object? actual, System.Type expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")]
        public static T? ShouldBeAssignableTo<T>(this object? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeGreaterThan<T>(this T? actual, T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T>? { }
        public static void ShouldBeGreaterThan<T>(this T? actual, T? expected, System.Collections.Generic.IComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeGreaterThanOrEqualTo<T>(this T? actual, T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T>? { }
        public static void ShouldBeGreaterThanOrEqualTo<T>(this T? actual, T? expected, System.Collections.Generic.IComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeInRange<T>([System.Diagnostics.CodeAnalysis.DisallowNull] this T actual, T? from, T? to, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T> { }
        public static void ShouldBeLessThan<T>(this T? actual, T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T>? { }
        public static void ShouldBeLessThan<T>(this T? actual, T? expected, System.Collections.Generic.IComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeLessThanOrEqualTo<T>(this T? actual, T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T>? { }
        public static void ShouldBeLessThanOrEqualTo<T>(this T? actual, T? expected, System.Collections.Generic.IComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this decimal actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this double actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this float actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this int actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this long actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeNegative(this short actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeOfType([System.Diagnostics.CodeAnalysis.NotNull] this object? actual, System.Type expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static T ShouldBeOfType<T>([System.Diagnostics.CodeAnalysis.NotNull] this object? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeOneOf<T>(this T? actual, T[] expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeOneOf<T>(this T? actual, T[] expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this decimal actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this double actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this float actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this int actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this long actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBePositive(this short actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldBeSameAs([System.Diagnostics.CodeAnalysis.NotNullIfNotNull("expected")] this object? actual, [System.Diagnostics.CodeAnalysis.NotNullIfNotNull("actual")] object? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this System.DateTime actual, System.DateTime expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this System.DateTimeOffset actual, System.DateTimeOffset expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this System.TimeSpan actual, System.TimeSpan expected, System.TimeSpan tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this decimal actual, decimal expected, decimal tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this double actual, double expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe(this float actual, float expected, double tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static void ShouldNotBe<T>(this System.Collections.Generic.IEnumerable<T>? actual, System.Collections.Generic.IEnumerable<T>? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this System.Memory<T> actual, System.Memory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this System.Memory<T> actual, System.ReadOnlyMemory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this System.ReadOnlyMemory<T> actual, System.ReadOnlyMemory<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotBe<T>(this System.ReadOnlySpan<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(-1)]
        public static void ShouldNotBe<T>(this System.Span<T> actual, System.ReadOnlySpan<T> expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this T? actual, T? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Runtime.CompilerServices.OverloadResolutionPriority(1)]
        public static void ShouldNotBe<T>(this System.Collections.Generic.IEnumerable<T>? actual, System.Collections.Generic.IEnumerable<T>? expected, bool ignoreOrder, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this T? actual, T? expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBe<T>(this System.Collections.Generic.IEnumerable<T>? actual, System.Collections.Generic.IEnumerable<T>? expected, System.Collections.Generic.IEqualityComparer<T> comparer, bool ignoreOrder = false, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeAssignableTo(this object? actual, System.Type expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeAssignableTo<T>(this object? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeInRange<T>([System.Diagnostics.CodeAnalysis.DisallowNull] this T actual, T? from, T? to, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where T : System.IComparable<T> { }
        public static void ShouldNotBeOfType(this object? actual, System.Type expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeOfType<T>(this object? actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeOneOf<T>(this T? actual, T[] expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeOneOf<T>(this T? actual, T[] expected, System.Collections.Generic.IEqualityComparer<T> comparer, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotBeSameAs(this object? actual, object? expected, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    public class ShouldCompleteInException : Shouldly.ShouldAssertException
    {
        public ShouldCompleteInException(string? message, Shouldly.ShouldlyTimeoutException? inner) { }
    }
    public class ShouldMatchApprovedException : Shouldly.ShouldAssertException
    {
        public ShouldMatchApprovedException(string? message, string? receivedFile, string? approvedFile, bool viewerNotPresent) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldMatchApprovedTestExtensions
    {
        public static void ShouldMatchApproved(this string actual, System.Action<Shouldly.ShouldMatchConfigurationBuilder>? configureOptions = null, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null, [System.Runtime.CompilerServices.CallerMemberName] string testMethodName = "", [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "") { }
    }
    public class ShouldMatchConfiguration
    {
        public ShouldMatchConfiguration() { }
        public ShouldMatchConfiguration(Shouldly.ShouldMatchConfiguration initialConfig) { }
        public string? ApprovalFileSubFolder { get; set; }
        public Shouldly.IDiffViewer? DiffViewer { get; set; }
        public string FileExtension { get; set; }
        public string? FilenameDiscriminator { get; set; }
        public Shouldly.FilenameGenerator FilenameGenerator { get; set; }
        public bool PreventDiff { get; set; }
        public System.Func<string, string>? Scrubber { get; set; }
        public Shouldly.StringCompareShould StringCompareOptions { get; set; }
        public static Shouldly.ShouldMatchConfigurationBuilder ShouldMatchApprovedDefaults { get; }
    }
    public class ShouldMatchConfigurationBuilder
    {
        public ShouldMatchConfigurationBuilder(Shouldly.ShouldMatchConfiguration initialConfig) { }
        public Shouldly.ShouldMatchConfiguration Build() { }
        public Shouldly.ShouldMatchConfigurationBuilder Configure(System.Action<Shouldly.ShouldMatchConfiguration> configure) { }
        public Shouldly.ShouldMatchConfigurationBuilder DoNotIgnoreLineEndings() { }
        [System.Obsolete(@"ShouldMatchApproved no longer walks the stack; it captures the test method via [CallerMemberName]/[CallerFilePath]. Have your helper method capture the same caller info parameters and pass them through to ShouldMatchApproved's testMethodName/sourceFilePath parameters.", true)]
        public Shouldly.ShouldMatchConfigurationBuilder LocateTestMethodUsingAttribute<T>()
            where T : System.Attribute { }
        public Shouldly.ShouldMatchConfigurationBuilder NoDiff() { }
        public Shouldly.ShouldMatchConfigurationBuilder SubFolder(string subfolder) { }
        [System.Obsolete(@"ShouldMatchApproved no longer walks the stack; it captures the test method via [CallerMemberName]/[CallerFilePath]. Have your helper method capture the same caller info parameters and pass them through to ShouldMatchApproved's testMethodName/sourceFilePath parameters.", true)]
        public Shouldly.ShouldMatchConfigurationBuilder UseCallerLocation() { }
        public Shouldly.ShouldMatchConfigurationBuilder WithDiscriminator(string fileDiscriminator) { }
        public Shouldly.ShouldMatchConfigurationBuilder WithFileExtension(string fileExtension) { }
        public Shouldly.ShouldMatchConfigurationBuilder WithFilenameGenerator(Shouldly.FilenameGenerator filenameGenerator) { }
        public Shouldly.ShouldMatchConfigurationBuilder WithScrubber(System.Func<string, string> scrubber) { }
        public Shouldly.ShouldMatchConfigurationBuilder WithStringCompareOptions(Shouldly.StringCompareShould stringCompareOptions) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldNotThrowTaskAsyncExtensions
    {
        public static System.Threading.Tasks.Task ShouldNotThrowAsync(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task ShouldNotThrowAsync(this System.Threading.Tasks.Task task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
        public static System.Threading.Tasks.Task ShouldNotThrowAsync<TException>(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static System.Threading.Tasks.Task<T> ShouldNotThrowAsync<T>(this System.Func<System.Threading.Tasks.Task<T>> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldSatisfyAllConditionsTestExtensions
    {
        public static void ShouldSatisfy<T>(this T actual, System.Action<T>[] conditions, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete("Use ShouldSatisfy instead. This overload cannot capture the asserted expression v" +
            "ia CallerArgumentExpression, so the failure message may show the value rather th" +
            "an the expression.")]
        public static void ShouldSatisfyAllConditions(this object? actual, params System.Action[] conditions) { }
        [System.Obsolete("Use ShouldSatisfy instead. This overload cannot capture the asserted expression v" +
            "ia CallerArgumentExpression, so the failure message may show the value rather th" +
            "an the expression.")]
        public static void ShouldSatisfyAllConditions(this object? actual, string? customMessage, params System.Action[] conditions) { }
        [System.Obsolete("Use ShouldSatisfy instead. This overload cannot capture the asserted expression v" +
            "ia CallerArgumentExpression, so the failure message may show the value rather th" +
            "an the expression.")]
        public static void ShouldSatisfyAllConditions<T>(this T actual, params System.Action<T>[] conditions) { }
        [System.Obsolete("Use ShouldSatisfy instead. This overload cannot capture the asserted expression v" +
            "ia CallerArgumentExpression, so the failure message may show the value rather th" +
            "an the expression.")]
        public static void ShouldSatisfyAllConditions<T>(this T actual, string? customMessage, params System.Action<T>[] conditions) { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldThrowAsyncExtensions
    {
        public static System.Threading.Tasks.Task<System.Exception> ShouldThrowAsync(this System.Func<System.Threading.Tasks.Task> actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task<System.Exception> ShouldThrowAsync(this System.Threading.Tasks.Task task, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null) { }
        public static System.Threading.Tasks.Task<TException> ShouldThrowAsync<TException>(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Threading.Tasks.Task<TException> ShouldThrowAsync<TException>(this System.Threading.Tasks.Task task, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("task")] string? actualExpression = null)
            where TException : System.Exception { }
        public static System.Threading.Tasks.Task<TException> ShouldThrowExactlyAsync<TException>(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldThrowExtensions
    {
        public static void ShouldNotThrow(this System.Action action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void ShouldNotThrow<TException>(this System.Action action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static T ShouldNotThrow<T>(this System.Func<T> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Action actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Func<object?> actual, System.Type exceptionType, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static TException ShouldThrow<TException>(this System.Action actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrow<TException>(this System.Func<object?> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrowExactly<TException>(this System.Action actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrowExactly<TException>(this System.Func<object?> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
    }
    [Shouldly.ShouldlyMethods]
    public static class ShouldThrowTaskExtensions
    {
        public static void ShouldNotThrow(this System.Func<System.Threading.Tasks.Task> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static void ShouldNotThrow(this System.Threading.Tasks.Task action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void ShouldNotThrow(this System.Func<System.Threading.Tasks.Task> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static void ShouldNotThrow(this System.Threading.Tasks.Task action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void ShouldNotThrow<TException>(this System.Func<System.Threading.Tasks.Task> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static T ShouldNotThrow<T>(this System.Func<System.Threading.Tasks.Task<T>> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static T ShouldNotThrow<T>(this System.Threading.Tasks.Task<T> action, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static void ShouldNotThrow<TException>(this System.Func<System.Threading.Tasks.Task> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null)
            where TException : System.Exception { }
        public static T ShouldNotThrow<T>(this System.Func<System.Threading.Tasks.Task<T>> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static T ShouldNotThrow<T>(this System.Threading.Tasks.Task<T> action, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("action")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Func<System.Threading.Tasks.Task> actual, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception ShouldThrow(this System.Threading.Tasks.Task actual, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception ShouldThrow(this System.Threading.Tasks.Task actual, System.TimeSpan timeoutAfter, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception ShouldThrow(this System.Threading.Tasks.Task actual, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static System.Exception ShouldThrow(this System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static System.Exception ShouldThrow(this System.Threading.Tasks.Task actual, System.TimeSpan timeoutAfter, string? customMessage, System.Type exceptionType, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static TException ShouldThrow<TException>(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static TException ShouldThrow<TException>(this System.Threading.Tasks.Task actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrow<TException>(this System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        [System.Obsolete(@"Pass a Func<Task> instead of a Task instance, e.g. Should.Throw<T>(DoWorkAsync) or Should.Throw<T>(() => task). A Task argument is evaluated before Shouldly runs, so an exception thrown synchronously (argument validation, for example) escapes the assertion instead of being caught by it.", true)]
        public static TException ShouldThrow<TException>(this System.Threading.Tasks.Task actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrowExactly<TException>(this System.Func<System.Threading.Tasks.Task> actual, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
        public static TException ShouldThrowExactly<TException>(this System.Func<System.Threading.Tasks.Task> actual, System.TimeSpan timeoutAfter, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null)
            where TException : System.Exception { }
    }
    public static class ShouldlyConfiguration
    {
        public static double DefaultFloatingPointTolerance;
        public static System.TimeSpan DefaultTaskTimeout;
        public static Shouldly.DiffStyle DiffStyle { get; set; }
        public static Shouldly.EscapeStyle EscapeStyle { get; set; }
        public static int MaxEnumerableItemsInMessages { get; set; }
        public static int MaxEquivalencyDifferencesInMessages { get; set; }
        public static int MaxStringLengthInMessages { get; set; }
        public static System.IDisposable AllowStackWalking() { }
        public static System.IDisposable AssertCallerArgumentExpressionIsUsed() { }
        public static System.IDisposable DisableSourceInErrors() { }
        public static bool IsSourceDisabledInErrors() { }
        public static void UseEquality<T>(System.Collections.Generic.IEqualityComparer<T> comparer) { }
        public static void UseEquality<T>(System.Func<T, T, bool> equal) { }
        public static void UseOwnEquality(System.Func<System.Type, bool> predicate) { }
        public static void UseOwnEquality(System.Type type) { }
        public static void UseOwnEquality<T>() { }
    }
    public static class ShouldlyCoreExtensions
    {
        public static void AssertAwesomely<T>(this T actual, System.Func<T, bool> specifiedConstraint, object? originalActual, object? originalExpected, string? customMessage = null, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public static void AssertAwesomely<T>(this T actual, System.Func<T, bool> specifiedConstraint, object? originalActual, object? originalExpected, Shouldly.Case caseSensitivity, string? customMessage = null, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public static void AssertAwesomely<T>(this T actual, System.Func<T, bool> specifiedConstraint, object? originalActual, object? originalExpected, object tolerance, string? customMessage = null, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public static void AssertAwesomelyIgnoringOrder<T>(this T actual, System.Func<T, bool> specifiedConstraint, object? originalActual, object? originalExpected, string? customMessage = null, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public static void AssertAwesomelyWithCaseSensitivity<T>(this T actual, System.Func<T, bool> specifiedConstraint, object? originalActual, object? originalExpected, Shouldly.Case caseSensitivity, string? customMessage = null, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public sealed class ShouldlyFailure : Shouldly.ShouldAssertException
    {
        public override string Message { get; }
        public Shouldly.ShouldlyFailure ActualInWords(string? description) { }
        public Shouldly.ShouldlyFailure Context(string label, string? text) { }
        public Shouldly.ShouldlyFailure Expected(object? expected) { }
        public Shouldly.ShouldlyFailure ExpectedInWords(string? description) { }
        public Shouldly.ShouldlyFailure Phrase(string? phrase) { }
        public Shouldly.ShouldlyFailure WithoutActual() { }
    }
    public abstract class ShouldlyMessage
    {
        protected ShouldlyMessage() { }
        public override string ToString() { }
    }
    [System.AttributeUsage(System.AttributeTargets.Class, Inherited=false)]
    public class ShouldlyMethodsAttribute : System.Attribute
    {
        public ShouldlyMethodsAttribute() { }
    }
    public class ShouldlyThrowMessage : Shouldly.ShouldlyMessage
    {
        public ShouldlyThrowMessage(object? expected, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public ShouldlyThrowMessage(object? expected, object? actual, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
        public ShouldlyThrowMessage(object? expected, string exceptionMessage, string? customMessage, [System.Runtime.CompilerServices.CallerMemberName] string shouldlyMethod = null, string? actualExpression = null) { }
    }
    public class ShouldlyTimeoutException : System.TimeoutException
    {
        public ShouldlyTimeoutException() { }
        public ShouldlyTimeoutException(string? message, Shouldly.ShouldlyTimeoutException? inner) { }
        public override string StackTrace { get; }
    }
    public enum SortDirection
    {
        Ascending = 0,
        Descending = 1,
    }
    [System.Flags]
    public enum StringCompareShould
    {
        IgnoreCase = 1,
        IgnoreLineEndings = 2,
    }
    public class TestMethodInfo
    {
        public TestMethodInfo(string? methodName, string? sourceFilePath) { }
        [System.Obsolete("Derived from the source file name since Shouldly 5. Use SourceFileName instead.")]
        public string? DeclaringTypeName { get; }
        public string? MethodName { get; }
        public string? SourceFileDirectory { get; }
        public string? SourceFileName { get; }
    }
}
namespace Shouldly.Equivalency
{
    public sealed class EquivalencyShapeMember
    {
        public EquivalencyShapeMember(System.Reflection.FieldInfo field, bool isCompared = true) { }
        public EquivalencyShapeMember(System.Reflection.PropertyInfo property, bool isCompared = true) { }
        public EquivalencyShapeMember(string name, System.Type declaredType, System.Func<object, object?> getValue, bool isCompared = true) { }
    }
    public static class EquivalencyShapeRegistry
    {
        public static void AddComplex(System.Type type, Shouldly.Equivalency.EquivalencyShapeTraits traits, params Shouldly.Equivalency.EquivalencyShapeMember[] members) { }
        public static void AddDictionary(System.Type type, Shouldly.Equivalency.EquivalencyShapeTraits traits, System.Type? keyType, System.Type? valueType, System.Func<object, System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object?, object?>>>? getEntries, params Shouldly.Equivalency.EquivalencyShapeMember[] members) { }
        public static void AddLeaf(System.Type type) { }
        public static void AddSequence(System.Type type, Shouldly.Equivalency.EquivalencyShapeTraits traits, System.Type? elementType, params Shouldly.Equivalency.EquivalencyShapeMember[] members) { }
        public static void AddSet(System.Type type, Shouldly.Equivalency.EquivalencyShapeTraits traits, System.Type? elementType, params Shouldly.Equivalency.EquivalencyShapeMember[] members) { }
        public static void AddUnion(System.Type type, Shouldly.Equivalency.EquivalencyShapeMember value) { }
        public static System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object?, object?>> ReadEntries<TKey, TValue>(object dictionary) { }
    }
    [System.Flags]
    public enum EquivalencyShapeTraits
    {
        None = 0,
        DefinesEquality = 1,
        IsRecord = 2,
        KeepsAnOrder = 4,
    }
}
namespace Shouldly.ShouldlyExtensionMethods
{
    [Shouldly.ShouldlyMethods]
    public static class ShouldHaveEnumExtensions
    {
        public static void ShouldHaveFlag(this System.Enum actual, System.Enum expectedFlag, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
        public static void ShouldNotHaveFlag(this System.Enum actual, System.Enum expectedFlag, string? customMessage = null, [System.Runtime.CompilerServices.CallerArgumentExpression("actual")] string? actualExpression = null) { }
    }
}