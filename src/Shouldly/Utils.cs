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
            // installed its own, and that is deliberately left in place, as it would be without Shouldly.
            // Only a delegate that is not async can do this: an async method undoes any change it made to
            // the context before returning its task.
            if (SynchronizationContext.Current == synchronizationContext)
                SynchronizationContext.SetSynchronizationContext(originalSynchronizationContext);
        });
    }
}