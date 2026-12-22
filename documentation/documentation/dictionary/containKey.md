# ContainKey

## ShouldContainKey

<!-- snippet: DictionaryShouldContainKeyExamples.ShouldContainKey.codeSample.approved.cs -->
<a id='snippet-DictionaryShouldContainKeyExamples.ShouldContainKey.codeSample.approved.cs'></a>
```cs
var websters = new Dictionary<string, string> { { "Embiggen", "To empower or embolden." } };
websters.ShouldContainKey("Cromulent");
```
<sup><a href='/src/DocumentationExamples/CodeExamples/DictionaryShouldContainKeyExamples.ShouldContainKey.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-DictionaryShouldContainKeyExamples.ShouldContainKey.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: DictionaryShouldContainKeyExamples.ShouldContainKey.exceptionText.approved.txt -->
```
websters
    should contain key
"Cromulent"
    but does not
```
<!-- endInclude -->

The message doesn't list the keys the dictionary has. To see them, assert on `Keys`:

<!-- snippet: DictionaryShouldContainKeyExamples.ShouldContainKey_ShowingTheKeys.codeSample.approved.cs -->
<a id='snippet-DictionaryShouldContainKeyExamples.ShouldContainKey_ShowingTheKeys.codeSample.approved.cs'></a>
```cs
var websters = new Dictionary<string, string> { { "Embiggen", "To empower or embolden." } };
websters.Keys.ShouldContain("Cromulent");
```
<sup><a href='/src/DocumentationExamples/CodeExamples/DictionaryShouldContainKeyExamples.ShouldContainKey_ShowingTheKeys.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-DictionaryShouldContainKeyExamples.ShouldContainKey_ShowingTheKeys.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: DictionaryShouldContainKeyExamples.ShouldContainKey_ShowingTheKeys.exceptionText.approved.txt -->
```
websters.Keys
    should contain
"Cromulent"
    but was actually
["Embiggen"]
```
<!-- endInclude -->

To check the value as well as the key, use [`ShouldContainKeyAndValue`](containKeyAndValue.md).


## ShouldNotContainKey

<!-- snippet: DictionaryShouldContainKeyExamples.ShouldNotContainKey.codeSample.approved.cs -->
<a id='snippet-DictionaryShouldContainKeyExamples.ShouldNotContainKey.codeSample.approved.cs'></a>
```cs
var websters = new Dictionary<string, string> { { "Chazzwazzers", "What Australians would have called a bull frog." } };
websters.ShouldNotContainKey("Chazzwazzers");
```
<sup><a href='/src/DocumentationExamples/CodeExamples/DictionaryShouldContainKeyExamples.ShouldNotContainKey.codeSample.approved.cs#L1-L2' title='Snippet source file'>snippet source</a> | <a href='#snippet-DictionaryShouldContainKeyExamples.ShouldNotContainKey.codeSample.approved.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

**Exception**

<!-- include: DictionaryShouldContainKeyExamples.ShouldNotContainKey.exceptionText.approved.txt -->
```
websters
    should not contain key
"Chazzwazzers"
    but does
```
<!-- endInclude -->
