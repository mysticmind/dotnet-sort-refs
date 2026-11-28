namespace DotNetSortRefs.Tests;

/// <summary>Builds project file content for tests. Each argument becomes one ItemGroup.</summary>
internal static class Projects
{
    public static string Sdk(params string[] itemGroups) => Build("<Project Sdk=\"Microsoft.NET.Sdk\">", itemGroups);

    public static string Props(params string[] itemGroups) => Build("<Project>", itemGroups);

    private static string Build(string projectElement, string[] itemGroups)
    {
        var groups = itemGroups.Select(group =>
        {
            var items = group.Split('\n').Select(line => "    " + line.TrimEnd('\r'));
            return "  <ItemGroup>\n" + string.Join("\n", items) + "\n  </ItemGroup>";
        });
        return projectElement + "\n" + string.Join("\n", groups) + "\n</Project>";
    }
}
