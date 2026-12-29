// Append.exe program.ap a b    runs a program with arguments
// Append.exe                   opens the console, to write instructions one by one
// Append.exe --test            runs the tests
if (args is ["--test"])
{
    new Append.Test.TestAST().DoTest();
    new Append.Test.TestSource().DoTest();
    return 0;
}

// characters like the euro sign are otherwise replaced on Windows
Console.OutputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
if (Console.IsInputRedirected)
    Console.SetIn(new StreamReader(Console.OpenStandardInput(), new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false)));
else if (OperatingSystem.IsWindows())
    Console.InputEncoding = System.Text.Encoding.Unicode; // to type any character

if (args.Length == 0)
{
    new Append.InteractiveConsole().Run();
    return 0;
}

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
        Arguments = args[1..],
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
