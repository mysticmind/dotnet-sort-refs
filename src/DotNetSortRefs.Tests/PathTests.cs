namespace DotNetSortRefs.Tests;

public class PathTests
{
    private const string Unsorted = """
        <PackageReference Include="Beta" Version="1.0.0" />
        <PackageReference Include="Alpha" Version="1.0.0" />
        """;

    [Fact]
    public void Missing_path_is_an_error()
    {
        var runner = new ToolRunner();

        var exitCode = runner.Run(ToolRunner.PathOf("does-not-exist"));

        Assert.Equal(1, exitCode);
        Assert.Contains("Directory or file does not exist.", runner.Reporter.Errors);
    }

    [Fact]
    public void Directory_without_project_files_is_an_error()
    {
        var runner = new ToolRunner();
        runner.AddFile("notes.txt", "hello");

        var exitCode = runner.Run(ToolRunner.Root);

        Assert.Equal(1, exitCode);
        Assert.Equal(["No .csproj, .fsproj or .props files found."], runner.Reporter.Errors);
    }

    [Fact]
    public void Bin_and_obj_folders_are_skipped_when_searching_a_directory()
    {
        var runner = new ToolRunner();
        var project = runner.AddFile("App/App.csproj", Projects.Sdk(Unsorted));
        var generated = new[]
        {
            "App/obj/App.csproj.nuget.g.props",
            "App/bin/Debug/Packed.props",
            "App/OBJ/Upper.props",
        }.ToDictionary(f => runner.AddFile(f, Projects.Props(Unsorted)), runner.Read);

        Assert.Equal(0, runner.Run(ToolRunner.Root));

        Assert.Contains($"» {project}", runner.Reporter.Outputs);
        foreach (var (path, content) in generated)
            Assert.Equal(content, runner.Read(path));
    }

    [Fact]
    public void Folders_that_only_start_with_bin_or_obj_are_searched()
    {
        var runner = new ToolRunner();
        var project = runner.AddFile("binder/objects/App.csproj", Projects.Sdk(Unsorted));

        Assert.Equal(1, runner.Run("--inspect", ToolRunner.Root));
        Assert.Contains($"» {project} X", runner.Reporter.Errors);
    }

    [Fact]
    public void A_file_inside_obj_is_processed_when_passed_explicitly()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/obj/Custom.props", Projects.Props(Unsorted));

        Assert.Equal(1, runner.Run("--inspect", path));
    }

    [Fact]
    public void Invalid_project_file_reports_the_error_message()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", "<Project><ItemGroup></Project>");

        var exitCode = runner.Run(path);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: ", runner.Reporter.Errors[0]);
        Assert.Contains("ItemGroup", runner.Reporter.Errors[0]);
    }

    [Fact]
    public void Directory_is_searched_recursively_for_csproj_fsproj_and_props_files()
    {
        var runner = new ToolRunner();
        var files = new[] { "a/A.csproj", "a/b/B.fsproj", "Directory.Build.props" }
            .Select(f => runner.AddFile(f, Projects.Sdk(Unsorted)))
            .ToList();
        var ignored = runner.AddFile("c/C.vbproj", Projects.Sdk(Unsorted));

        Assert.Equal(1, runner.Run("--inspect", ToolRunner.Root));

        foreach (var file in files)
            Assert.Contains($"» {file} X", runner.Reporter.Errors);
        Assert.DoesNotContain(runner.Reporter.Errors.Concat(runner.Reporter.Outputs), m => m.Contains(ignored));
    }

    [Fact]
    public void Uses_current_directory_when_no_path_is_given()
    {
        var current = ToolRunner.PathOf("work");
        var runner = new ToolRunner(currentDirectory: current);
        var inside = runner.AddFile("work/App.csproj", Projects.Sdk(Unsorted));
        var outside = runner.AddFile("other/Other.csproj", Projects.Sdk(Unsorted));
        var outsideContent = runner.Read(outside);

        Assert.Equal(0, runner.Run());

        Assert.Contains($"» {inside}", runner.Reporter.Outputs);
        Assert.Equal(outsideContent, runner.Read(outside));
    }

    [Fact]
    public void Unknown_option_shows_help_and_fails()
    {
        var runner = new ToolRunner();

        var exitCode = runner.Run("--no-such-option");

        Assert.Equal(1, exitCode);
        Assert.Contains("Usage:", runner.Console.OutWriter.ToString());
    }
}
