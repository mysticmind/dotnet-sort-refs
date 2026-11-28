namespace DotNetSortRefs.Tests;

public class InspectTests
{
    [Fact]
    public void Sorted_project_passes_inspection()
    {
        var runner = new ToolRunner();
        var content = Projects.Sdk("""
            <PackageReference Include="Alpha" Version="1.0.0" />
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="Gamma" Version="1.0.0" />
            """);
        var path = runner.AddFile("App/App.csproj", content);

        var exitCode = runner.Run("--inspect", path);

        Assert.Equal(0, exitCode);
        Assert.Contains($"» {path} ✓", runner.Reporter.Outputs);
        Assert.Empty(runner.Reporter.Errors);
    }

    [Fact]
    public void Unsorted_project_fails_inspection_and_is_not_modified()
    {
        var runner = new ToolRunner();
        var content = Projects.Sdk("""
            <PackageReference Include="Gamma" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            """);
        var path = runner.AddFile("App/App.csproj", content);

        var exitCode = runner.Run("-i", path);

        Assert.Equal(1, exitCode);
        Assert.Contains($"» {path} X", runner.Reporter.Errors);
        Assert.Equal(content, runner.Read(path));
    }

    [Fact]
    public void Ordering_is_case_insensitive()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="alpha" Version="1.0.0" />
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="charlie" Version="1.0.0" />
            """));

        Assert.Equal(0, runner.Run("--inspect", path));
    }

    [Fact]
    public void Each_item_group_is_inspected_separately()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk(
            """
            <PackageReference Include="Xunit" Version="1.0.0" />
            <PackageReference Include="Zeta" Version="1.0.0" />
            """,
            """
            <PackageReference Include="Alpha" Version="1.0.0" />
            <PackageReference Include="Beta" Version="1.0.0" />
            """));

        Assert.Equal(0, runner.Run("--inspect", path));
    }

    [Fact]
    public void One_unsorted_item_group_fails_the_project()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk(
            """
            <PackageReference Include="Alpha" Version="1.0.0" />
            <PackageReference Include="Beta" Version="1.0.0" />
            """,
            """
            <Reference Include="System.Xml" />
            <Reference Include="System.Data" />
            """));

        Assert.Equal(1, runner.Run("--inspect", path));
    }

    [Fact]
    public void Unsorted_package_versions_in_central_package_management_fail_inspection()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("Directory.Packages.props", Projects.Props("""
            <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
            <PackageVersion Include="Dapper" Version="2.1.35" />
            """));

        Assert.Equal(1, runner.Run("--inspect", path));
    }

    [Fact]
    public void Item_groups_without_references_are_ignored()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <Compile Include="Zeta.cs" />
            <Compile Include="Alpha.cs" />
            """));

        Assert.Equal(0, runner.Run("--inspect", path));
    }

    [Fact]
    public void Directory_with_any_unsorted_project_fails_and_reports_each_project()
    {
        var runner = new ToolRunner();
        var sorted = runner.AddFile("src/A/A.csproj", Projects.Sdk("""
            <PackageReference Include="Alpha" Version="1.0.0" />
            <PackageReference Include="Beta" Version="1.0.0" />
            """));
        var unsorted = runner.AddFile("src/B/B.fsproj", Projects.Sdk("""
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            """));

        var exitCode = runner.Run("--inspect", ToolRunner.Root);

        Assert.Equal(1, exitCode);
        Assert.Contains($"» {sorted} ✓", runner.Reporter.Outputs);
        Assert.Contains($"» {unsorted} X", runner.Reporter.Errors);
    }
}
