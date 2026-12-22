namespace Shouldly;

static class Utils
{
    public static IDisposable WithSynchronizationContext(SynchronizationContext? synchronizationContext)
    {
        var originalSynchronizationContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(synchronizationContext);

        return On.Dispose(() =>
        {
            // Restore only while the context is still the one set above. If it is not, the code under test
            // installed a different one, and that is deliberately left in place. Code that sets the same
            // context again (null, for every current caller) cannot be told apart from code that left it
            // alone, so the original is restored then too. Only a delegate that is not async can do either:
            // an async method undoes any change it made to the context before returning its task.
            if (SynchronizationContext.Current == synchronizationContext)
                SynchronizationContext.SetSynchronizationContext(originalSynchronizationContext);
        });
    }
}