// Append.exe program.ap    runs a program
// Append.exe               runs the tests
if (args.Length == 0)
{
    new Append.Test.TestAST().DoTest();
    new Append.Test.TestSource().DoTest();
    return 0;
}

// characters like the euro sign are otherwise replaced on Windows
Console.OutputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

string source;
try
{
    source = File.ReadAllText(args[0]);
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}

try
{
    var application = new Append.VMApplication
    {
        ProgramFolder = Path.GetDirectoryName(Path.GetFullPath(args[0])),
        OnWarning = warning => Console.Error.WriteLine($"{args[0]}: warning: {warning.Describe(source)}")
    };
    var error = application.FindError(application.RunSource(source));
    if (error != null)
    {
        Console.Error.WriteLine($"{args[0]}: {error}");
        return 1;
    }
    return 0;
}
catch (Append.AppendException e)
{
    Console.Error.WriteLine($"{args[0]}: {e.Describe(source)}");
    return 1;
}
