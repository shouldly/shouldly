using System.CodeDom.Compiler;

namespace Shouldly.Equivalency.SourceGeneration.Writing;

/// <summary>Writes indented lines, ending each the same way whatever the machine it runs on.</summary>
internal sealed class CodeWriter : IndentedTextWriter
{
    public CodeWriter() : base(new StringWriter()) => NewLine = "\n";

    public void BlankLine() => WriteLineNoTabs("");

    /// <summary>Writes a piece of code of more than one line.</summary>
    public void WriteLines(string code)
    {
        foreach (var line in code.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.Length == 0)
                BlankLine();
            else
                WriteLine(line);
        }
    }

    public void StartBlock()
    {
        WriteLine("{");
        Indent++;
    }

    public void EndBlock()
    {
        Indent--;
        WriteLine("}");
    }

    public override string ToString() => InnerWriter.ToString();
}
