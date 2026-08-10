using System.Text;
using SchoolMs;
using SchoolMs.Cli;
using SchoolMs.Services;

// Entry point. Everything of substance lives in App.Run so the interactive
// flow stays reachable from the tests.
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

var output = new ConsoleOutput();

try
{
    App.Run(new Term(new ConsoleLines(), output), new SchoolServices(new Registry()));
    return 0;
}
catch (InputClosedException)
{
    // Ctrl-D, or piped input running out, is an ordinary way to leave.
    output.Write("\nInput closed — goodbye.\n");
    return 0;
}
catch (AppException problem)
{
    output.Write($"\nStopped: {problem.Message}\n");
    return 1;
}
