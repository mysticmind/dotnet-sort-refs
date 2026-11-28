using System.Xml.Linq;

namespace DotNetSortRefs.Tests;

public class SortTests
{
    private static List<List<string>> IncludesByItemGroup(string content) =>
        XDocument.Parse(content).Root!.Elements("ItemGroup")
            .Select(g => g.Elements().Select(e => (string)e.Attribute("Include")!).ToList())
            .ToList();

    [Fact]
    public void Sorts_package_references_alphabetically_ignoring_case()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="zeta" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            <PackageReference Include="beta" Version="1.0.0" />
            """));

        var exitCode = runner.Run(path);

        Assert.Equal(0, exitCode);
        Assert.Equal([["Alpha", "beta", "zeta"]], IncludesByItemGroup(runner.Read(path)));
    }

    [Fact]
    public void Sorts_references_and_package_versions()
    {
        var runner = new ToolRunner();
        var csproj = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <Reference Include="System.Xml" />
            <Reference Include="System.Data" />
            """));
        var props = runner.AddFile("Directory.Packages.props", Projects.Props("""
            <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
            <PackageVersion Include="Dapper" Version="2.1.35" />
            """));

        Assert.Equal(0, runner.Run(ToolRunner.Root));

        Assert.Equal([["System.Data", "System.Xml"]], IncludesByItemGroup(runner.Read(csproj)));
        Assert.Equal([["Dapper", "Newtonsoft.Json"]], IncludesByItemGroup(runner.Read(props)));
    }

    [Fact]
    public void Sorts_within_each_item_group_without_moving_items_between_groups()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk(
            """
            <PackageReference Include="Zeta" Version="1.0.0" />
            <PackageReference Include="Xunit" Version="1.0.0" />
            """,
            """
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            """));

        runner.Run(path);

        Assert.Equal([["Xunit", "Zeta"], ["Alpha", "Beta"]], IncludesByItemGroup(runner.Read(path)));
    }

    [Fact]
    public void Keeps_attributes_and_child_elements_of_each_reference()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="Zeta">
              <Version>2.0.0</Version>
              <PrivateAssets>all</PrivateAssets>
            </PackageReference>
            <PackageReference Include="Alpha" Version="1.0.0" Condition="'$(Configuration)' == 'Debug'" />
            """));

        runner.Run(path);

        var items = XDocument.Parse(runner.Read(path)).Root!.Element("ItemGroup")!.Elements().ToList();
        Assert.Equal("Alpha", (string)items[0].Attribute("Include")!);
        Assert.Equal("1.0.0", (string)items[0].Attribute("Version")!);
        Assert.Equal("'$(Configuration)' == 'Debug'", (string)items[0].Attribute("Condition")!);
        Assert.Equal("Zeta", (string)items[1].Attribute("Include")!);
        Assert.Equal("2.0.0", (string)items[1].Element("Version")!);
        Assert.Equal("all", (string)items[1].Element("PrivateAssets")!);
    }

    [Fact]
    public void Leaves_other_item_groups_and_properties_untouched()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Zeta.cs" />
                <Compile Include="Alpha.cs" />
              </ItemGroup>
              <ItemGroup>
                <PackageReference Include="Beta" Version="1.0.0" />
                <PackageReference Include="Alpha" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """);

        runner.Run(path);

        var doc = XDocument.Parse(runner.Read(path));
        Assert.Equal("net10.0", (string)doc.Root!.Element("PropertyGroup")!.Element("TargetFramework")!);
        Assert.Equal([["Zeta.cs", "Alpha.cs"], ["Alpha", "Beta"]], IncludesByItemGroup(runner.Read(path)));
    }

    [Fact]
    public void Already_sorted_projects_are_not_rewritten()
    {
        var runner = new ToolRunner();
        // Unusual formatting that a rewrite would normalise.
        var content = "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Alpha\" /><PackageReference Include=\"Beta\" /></ItemGroup></Project>";
        var path = runner.AddFile("App/App.csproj", content);

        Assert.Equal(0, runner.Run(path));
        Assert.Equal(content, runner.Read(path));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Preserves_trailing_newline(string newline)
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            """) + newline);

        runner.Run(path);

        Assert.EndsWith("</Project>" + newline, runner.Read(path));
    }

    [Fact]
    public void Does_not_add_a_trailing_newline_when_there_was_none()
    {
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="Beta" Version="1.0.0" />
            <PackageReference Include="Alpha" Version="1.0.0" />
            """));

        runner.Run(path);

        Assert.EndsWith("</Project>", runner.Read(path));
    }

    [Fact]
    public void Sorted_output_passes_inspection()
    {
        // Names chosen to catch differences between how sorting and inspection compare strings.
        var runner = new ToolRunner();
        var path = runner.AddFile("App/App.csproj", Projects.Sdk("""
            <PackageReference Include="xunit.runner.visualstudio" Version="1.0.0" />
            <PackageReference Include="Microsoft.Extensions.Logging" Version="1.0.0" />
            <PackageReference Include="xunit" Version="1.0.0" />
            <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="1.0.0" />
            <PackageReference Include="Microsoft-Foo" Version="1.0.0" />
            <PackageReference Include="Microsoft.Extensions" Version="1.0.0" />
            <PackageReference Include="Xunit.Analyzers" Version="1.0.0" />
            <PackageReference Include="Microsoft_Bar" Version="1.0.0" />
            """));

        Assert.Equal(0, runner.Run(path));

        var inspect = new ToolRunner();
        var inspected = inspect.AddFile("App/App.csproj", runner.Read(path));
        Assert.Equal(0, inspect.Run("--inspect", inspected));
    }
}
