# ShouldMatchApproved

Based on the [ApprovalTest.Net](https://github.com/approvals/ApprovalTests.Net), Shouldly has `ShouldMatchApproved()` to do approval based testing. The main goal of Shouldly's approval testing is for it to be simple, intuitive and give great error messages.

To configure failed approvals to display a comparison of the approved and failed files, install the [Shouldly.DiffEngine](https://www.nuget.org/packages/Shouldly.DiffEngine/) NuGet package and configure it as follows:

```
// In your test setup
ShouldMatchConfiguration.ShouldMatchApprovedDefaults.ConfigureDiffEngine();
```


## Approved File does not exist

When you first run a `ShouldMatchApproved` test, you will be presented with a diff viewer and a failing test.

<!-- snippet: ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.codeSample.approved.cs -->
<a id='snippet-ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.codeSample.approved.cs'></a>
```cs
var simpsonsQuote = "Hi Super Nintendo Chalmers";
simpsonsQuote.ShouldMatchApproved();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.exceptionText.approved.txt -->
```
To approve the changes run this command:
copy /Y "C:\PathToCode\shouldly\src\DocumentationExamples\ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.received.txt" "C:\PathToCode\shouldly\src\DocumentationExamples\ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.approved.txt"
----------------------------

Approval file C:\PathToCode\shouldly\src\DocumentationExamples\ShouldMatchApprovedExamples.ApprovedFileDoesNotExist.approved.txt
    does not exist
```
<!-- endInclude -->

**Screenshot**

![Initial diff.png](ShouldMatchApprovedInitial.png)


## Approved File does not match received

After you have approved the text, when it changes you get a different experience.

<!-- snippet: ShouldMatchApprovedExamples.ApprovedFileIsDifferent.codeSample.approved.cs -->
<a id='snippet-ShouldMatchApprovedExamples.ApprovedFileIsDifferent.codeSample.approved.cs'></a>
```cs
var simpsonsQuote = "Me fail english? That's unpossible";
simpsonsQuote.ShouldMatchApproved();
```
<sup><a href='/src/DocumentationExamples/CodeExamples/ShouldMatchApprovedExamples.ApprovedFileIsDifferent.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-ShouldMatchApprovedExamples.ApprovedFileIsDifferent.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: ShouldMatchApprovedExamples.ApprovedFileIsDifferent.exceptionText.approved.txt -->
```
To approve the changes run this command:
copy /Y "C:\PathToCode\shouldly\src\DocumentationExamples\ShouldMatchApprovedExamples.ApprovedFileIsDifferent.received.txt" "C:\PathToCode\shouldly\src\DocumentationExamples\ShouldMatchApprovedExamples.ApprovedFileIsDifferent.approved.txt"
----------------------------

simpsonsQuote
    should match approved with options: Ignoring line endings
"Hi Super Nintendo Chalmers"
    but was
"Me fail english? That's unpossible"
    difference
Expected: "Hi Super Nintendo Chalmers"
Actual:   "Me fail english? That's unpossible"
```
<!-- endInclude -->

**Screenshot**

![Changed diff.png](ShouldMatchApprovedChanged.png)


## Options and customisation

While the defaults should work fine, often you need to customise things easily. ApprovalTests is highly configurable but the configuration is not always discoverable. Shouldly wants to make configuration simple and discoverable. This section covers the local customisations availble for a single ShouldMatchApproved call.


### Defaults

The first thing to note is that by default **Shouldly ignores line endings**. This saves painful failures on the build server when git checks out the approved files with `\n` rather than `\r\n` which the received file has. You can opt out of this behaviour for a single call, or globally. For global defaults see the Configuration section.


### Usage

```
toVerify.ShouldMatchApproved(configurationBuilder => configurationBuilder.OPTION())
```

Where OPTION can be one of the following methods.


### DoNotIgnoreLineEndings

Tells shouldly to use a line ending sensitive comparison.

```
toVerify.ShouldMatchApproved(c => c.DoNotIgnoreLineEndings())
```


### WithStringCompareOptions

Sets the string comparison options

```
var options = StringCompareShould.IgnoreCase | StringCompareShould.IgnoreLineEndings;
toVerify.ShouldMatchApproved(c => c.WithStringCompareOptions(options))
```


### WithDiscriminator

By default the approved and received files are named `{SourceFileName}.{MethodName}.approved.txt`, `WithDiscriminator` allows you to discriminate multiple files, useful for data driven tests which can have multiple executions of a single method. For example

```
[Fact]
public void Simpsons()
{
  toVerify.ShouldMatchApproved(c => c.WithDiscriminator("Bart"));
}
```

Will result in an approved file with the name `SimpsonsTests.Simpsons.Bart.approved.txt` (for a test in `SimpsonsTests.cs`)


### Diff

Opens the diff viewer if the files do not match. Requires the [Shouldly.DiffEngine](https://www.nuget.org/packages/Shouldly.DiffEngine/) package to be installed.

```csharp
toVerify.ShouldMatchApproved(c => c.Diff())
```


### NoDiff

Prevents the diff viewer from opening up. Doing this you can use Shouldly's error messages to verify the changes then run the command in the exception message to approve the changes.

```
toVerify.ShouldMatchApproved(c => c.NoDiff())
```


### WithFileExtension

Override the file extension of the approved/received files. The default is .txt.

```
toVerify.ShouldMatchApproved(c => c.WithFileExtension(".cs"))
```


### SubFolder

Put the approved/received files into a sub-directory

```
toVerify.ShouldMatchApproved(c => c.SubFolder("Approvals"))
```


### Wrapping ShouldMatchApproved in a helper

`ShouldMatchApproved` captures the calling test method at compile time via `[CallerMemberName]` and `[CallerFilePath]`, and uses them to name and place the approval files: a test named `MyTest` in `MyTests.cs` produces `MyTests.MyTest.received.txt` next to the source file.

When you wrap `ShouldMatchApproved` in a utility method, capture the same caller info on your helper and pass it through — otherwise the files are named after the helper:

```
[Fact]
public void MyTest()
{
    SomeUtilityMethod("Foo");
}

void SomeUtilityMethod(string toApprove,
    [CallerMemberName] string testMethodName = "",
    [CallerFilePath] string sourceFilePath = "")
{
    toApprove.ShouldMatchApproved(testMethodName: testMethodName, sourceFilePath: sourceFilePath);
}

// -> MyTests.MyTest.received.txt - without the pass-through the file would be called MyTests.SomeUtilityMethod.received.txt
```

Helpers nested more than one level deep forward the same two parameters at each level. This replaces the `UseCallerLocation()` and `LocateTestMethodUsingAttribute<T>()` options from Shouldly 4, which pointed the old stack-walking mechanism at the right frame — see the [4 to 5 upgrade guide](../upgrade/4to5.md) for details.


### WithScrubber

Scrubbers allow you to remove dynamic content, such as the current date

```
toVerify.ShouldMatchApproved(c => c.WithScrubber(s => Regex.Replace(s, "\d{1,2}/\d{1,2}/\d{2,4}", "<date>"))
```

Will turn `Today is 01/01/2016` into `Today is <date>` in the received file.


## Configuration


### Changing default options

All of the instance based configuration can be changed globally through `ShouldMatchConfiguration.ShouldMatchApprovedDefaults`. For example to make the default behaviour be line ending sensitive you can just run this before any tests execute `ShouldMatchConfiguration.ShouldMatchApprovedDefaults.DoNotIgnoreLineEndings()`


### Diff tools

Shouldly.DiffEngine uses [DiffEngine](https://github.com/VerifyTests/DiffEngine) for launching diff tools. Use the following to enable the diff viewer when not disabled within DiffEngine:

```
// In your test setup
ShouldMatchConfiguration.ShouldMatchApprovedDefaults.ConfigureDiffEngine();
```


### Approving many files at once

Each failure gives the command that approves its own file. When one change affects many approval files, [DiffEngineTray](https://github.com/VerifyTests/DiffEngine/blob/main/docs/tray.md) can approve them together. Install it and start it before running the tests:

```bash
dotnet tool install -g DiffEngineTray
diffenginetray
```

With `ConfigureDiffEngine()` set up as above, DiffEngine lists each failed `ShouldMatchApproved` in the tray, whether its approved file is missing or different. "Accept all" approves everything listed. Run the tests again to see them pass, and review the changed `.approved` files in source control before you commit them.


## Images and other binary content

`ShouldMatchApproved` compares text, and Shouldly has no assertion for images. When the bytes should be identical, compare them:

```cs
actualBytes.ShouldBe(File.ReadAllBytes("expected.png"));
```

The same picture can be encoded as different bytes. To compare how two images look, use [Verify](https://github.com/VerifyTests/Verify) with one of its image extensions, such as [Verify.ImageSharp.Compare](https://github.com/VerifyTests/Verify.ImageSharp.Compare) or [Verify.ImageMagick](https://github.com/VerifyTests/Verify.ImageMagick).
