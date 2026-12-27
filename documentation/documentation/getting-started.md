# Getting Started

Here are some guides to setup a Shouldly project.


## Set up a project with the .NET CLI

In this guide, we will set up a project with Shouldly unit tests.

We won't use an IDE, we will build our project bare bones with the .NET CLI and a text editor.


## Prerequisites

 * Install the [.NET SDK](https://dotnet.microsoft.com/download), which includes the .NET CLI.
 * You need to install a text editor (VS Code, Notepad++, etc.).


## Creating the main program

The project structure will be as follows:

```text
/project-name
    project-name.slnx
    /program
        ...
    /test
        ...
```

 1. Create your root directory, name it your project name, and create `program` and `test` folders in it.
 1. Open a terminal in your root directory.
 1. Run `dotnet new sln`. *(SDKs before .NET 10 create a `.sln` file instead of `.slnx`. Either works.)*
 1. Go into program folder and run `dotnet new classlib`.
 1. Rename *Class1.cs* to *Program.cs*.
 1. Add the following code to *Program.cs*:

```csharp
using System;

public static class Program
{
    public static string TestWorks()
    {
        return "Works";
    }
}
```

Go to the root folder and run `dotnet sln add program/program.csproj`, in order to add *program* to your solution.


## Creating unit tests


In this part we will create the unit tests for the main program.

 1. Move to test folder and run `dotnet new nunit` *(you can use others unit tests frameworks but in this guide we will stick to nunit)*.
 1. Add a reference to the main program by running `dotnet add reference ../program/program.csproj`
 1. In the root folder add the tests to the solution by running `dotnet sln add test/test.csproj`.


## Adding Shouldly

Now comes the important part, when we actually add Shouldly.

 1. Go to the test folder and run `dotnet add package Shouldly --prerelease`, to add Shouldly as a NuGet Package. *(These docs describe Shouldly 5, which is in preview. Without `--prerelease` you get 4.3.0.)*
 1. Add the following code to *UnitTest1.cs*:

```csharp
using NUnit.Framework;
using Shouldly;

public class Tests
{
    [Test]
    public void Test1()
    {
        Program.TestWorks().ShouldBe("Works");
    }
}
```


## Testing

To test your project, in your root folder run `dotnet test`.

And there you go, you have a basic project with unit tests using Shouldly.


## Summary

We created a classlib project using the .NET CLI, then added unit tests and added Shouldly as a NuGet package to be able to use Shouldly in our tests.
