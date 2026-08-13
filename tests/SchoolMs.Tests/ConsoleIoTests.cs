using SchoolMs.Cli;

namespace SchoolMs.Tests;

/// <summary>
/// The real terminal readers, driven through <see cref="Console"/>'s own
/// redirection hooks.
/// </summary>
/// <remarks>
/// These are thin wrappers, but they are the ones that ship — asserting about
/// them from a distance would prove nothing about the code the program
/// actually runs. Marked as a collection so the redirection cannot race
/// another test writing to the console.
/// </remarks>
[Collection("Console")]
public sealed class ConsoleIoTests
{
    [Fact]
    public void ReadPipedLinesInOrderThenReportTheEnd()
    {
        var original = Console.In;
        try
        {
            Console.SetIn(new StringReader("one\ntwo\n"));
            var lines = new ConsoleLines();

            Assert.Equal("one", lines.ReadLine());
            Assert.Equal("two", lines.ReadLine());
            Assert.Null(lines.ReadLine());
        }
        finally
        {
            Console.SetIn(original);
        }
    }

    [Fact]
    public void WriteWithoutAddingALineEnding()
    {
        var original = Console.Out;
        try
        {
            var buffer = new StringWriter();
            Console.SetOut(buffer);

            new ConsoleOutput().Write("a");
            new ConsoleOutput().Write("b\n");

            Assert.Equal("ab\n", buffer.ToString());
        }
        finally
        {
            Console.SetOut(original);
        }
    }

    [Fact]
    public void DriveAPromptThroughTheRealConsoleTypes()
    {
        var (originalIn, originalOut) = (Console.In, Console.Out);
        try
        {
            Console.SetIn(new StringReader("Ada Obi\n"));
            var buffer = new StringWriter();
            Console.SetOut(buffer);

            var term = new Term(new ConsoleLines(), new ConsoleOutput());

            Assert.Equal("Ada Obi", term.AskText("full name"));
            Assert.Equal("full name           > ", buffer.ToString());
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
        }
    }
}

[CollectionDefinition("Console", DisableParallelization = true)]
public sealed class ConsoleCollection;
