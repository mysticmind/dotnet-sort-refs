using System.IO.Abstractions.TestingHelpers;
using McMaster.Extensions.CommandLineUtils;

namespace DotNetSortRefs.Tests;

/// <summary>Captures everything the tool reports so tests can assert on it.</summary>
internal sealed class TestReporter : IReporter
{
    public List<string> Outputs { get; } = new();
    public List<string> Errors { get; } = new();

    public void Verbose(string message) { }
    public void Output(string message) => Outputs.Add(message);
    public void Warn(string message) => Outputs.Add(message);
    public void Error(string message) => Errors.Add(message);
}

/// <summary>An <see cref="IConsole"/> that writes to in-memory buffers instead of the real console.</summary>
internal sealed class TestConsole : IConsole
{
    public StringWriter OutWriter { get; } = new();
    public StringWriter ErrorWriter { get; } = new();

    public TextWriter Out => OutWriter;
    public TextWriter Error => ErrorWriter;
    public TextReader In => TextReader.Null;
    public bool IsInputRedirected => true;
    public bool IsOutputRedirected => true;
    public bool IsErrorRedirected => true;
    public ConsoleColor ForegroundColor { get; set; }
    public ConsoleColor BackgroundColor { get; set; }
    public event ConsoleCancelEventHandler? CancelKeyPress { add { } remove { } }
    public void ResetColor() { }
}

/// <summary>Runs the tool against an in-memory file system.</summary>
internal sealed class ToolRunner
{
    public static readonly string Root = OperatingSystem.IsWindows() ? @"C:\repo" : "/repo";

    public MockFileSystem FileSystem { get; }
    public TestReporter Reporter { get; } = new();
    public TestConsole Console { get; } = new();

    public ToolRunner(string? currentDirectory = null)
    {
        FileSystem = new MockFileSystem(new Dictionary<string, MockFileData>(), currentDirectory ?? Root);
        FileSystem.Directory.CreateDirectory(Root);
    }

    public static string PathOf(params string[] parts) => Path.Combine([Root, .. parts]);

    public string AddFile(string relativePath, string content)
    {
        var path = PathOf(relativePath.Split('/'));
        FileSystem.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        FileSystem.File.WriteAllText(path, content);
        return path;
    }

    public string Read(string path) => FileSystem.File.ReadAllText(path);

    public int Run(params string[] args) => Program.Run(args, FileSystem, Reporter, Console);
}
