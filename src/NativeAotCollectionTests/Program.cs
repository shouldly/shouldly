using Shouldly;

var failures = 0;

Collections.Test(Passes, Fails);

Console.WriteLine(failures == 0 ? "Every check passed." : $"{failures} failed.");
return failures;

void Passes(string what, Action assertion)
{
    try
    {
        assertion();
        Report(what, null);
    }
    catch (Exception exception)
    {
        Report(what, $"threw {exception}");
    }
}

void Fails(string what, string message, Action assertion)
{
    try
    {
        assertion();
        Report(what, "threw nothing");
    }
    catch (ShouldAssertException exception) when (exception.Message.Contains(message))
    {
        Report(what, null);
    }
    catch (Exception exception)
    {
        Report(what, $"threw {exception}");
    }
}

void Report(string what, string? failure)
{
    Console.WriteLine(failure is null ? $"ok      {what}" : $"FAILED  {what}: {failure}");
    if (failure is not null)
        failures++;
}
