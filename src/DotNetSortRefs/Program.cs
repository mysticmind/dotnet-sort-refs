using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using System.Xml.Xsl;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetSortRefs
{
    [Command(
        Name = "dotnet sort-refs",
        FullName = "A .NET global tool to alphabetically sort package references in .csproj, .fsproj and .props files.")]
    [VersionOptionFromMember(MemberName = nameof(GetVersion))]
    internal class Program : CommandBase
    {
        private readonly IFileSystem _fileSystem;
        private readonly IReporter _reporter;

        public Program(IFileSystem fileSystem, IReporter reporter)
        {
            _fileSystem = fileSystem;
            _reporter = reporter;
        }

        static int Main(string[] args)
        {
            var console = PhysicalConsole.Singleton;
            return Run(args, new FileSystem(), new ConsoleReporter(console), console);
        }

        internal static int Run(string[] args, IFileSystem fileSystem, IReporter reporter, IConsole console)
        {
            using var services = new ServiceCollection()
                .AddSingleton(console)
                .AddSingleton(reporter)
                .AddSingleton(fileSystem)
                .BuildServiceProvider();
            var app = new CommandLineApplication<Program>(console)
            {
                UnrecognizedArgumentHandling = UnrecognizedArgumentHandling.Throw
            };

            app.Conventions
                .UseDefaultConventions()
                .UseConstructorInjection(services);

            try
            {
                return app.Execute(args);
            }
            catch (UnrecognizedCommandParsingException)
            {
                app.ShowHelp();
                return 1;
            }
        }

        [Argument(0, Description =
            "The path to a .csproj, .fsproj or .props file, or a directory. If a directory is specified, all .csproj, .fsproj and .props files within the folder tree will be processed, skipping bin and obj folders. If none is specified, the current directory is used.")]
        private string Path { get; set; }

        [Option(CommandOptionType.NoValue, Description = "Specifies whether to inspect and return a non-zero exit code if one or more projects have non-sorted package references.",
            ShortName = "i", LongName = "inspect")]
        private bool IsInspect { get; set; } = false;

        private static string GetVersion() => typeof(Program)
            .Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        private async Task<int> OnExecute(CommandLineApplication app, IConsole console)
        {
            try
            {
                if (string.IsNullOrEmpty(Path))
                    Path = _fileSystem.Directory.GetCurrentDirectory();

                if (!(_fileSystem.File.Exists(Path) || _fileSystem.Directory.Exists(Path)))
                {
                    _reporter.Error("Directory or file does not exist.");
                    return 1;
                }

                var projFiles = new List<string>();
                var extensions = new[] { ".csproj", ".fsproj", ".props" };

                if (_fileSystem.File.Exists(Path))
                {
                    projFiles.Add(Path);
                }
                else
                {
                    projFiles = extensions
                        .SelectMany(ext => _fileSystem.Directory.GetFiles(Path, $"*{ext}", SearchOption.AllDirectories))
                        .Where(file => !IsInBuildOutput(Path, file))
                        .ToList();
                }

                if (projFiles.Count == 0)
                {
                    _reporter.Error("No .csproj, .fsproj or .props files found.");
                    return 1;
                }

                var projFilesWithNonSortedReferences = await Inspect(projFiles);

                if (IsInspect)
                {
                    _reporter.Output("Running inspection...");
                    PrintInspectionResults(projFiles, projFilesWithNonSortedReferences);
                    return projFilesWithNonSortedReferences.Count > 0 ? 1 : 0;
                }
                else
                {
                    _reporter.Output("Running sort package references...");
                    return await SortReferences(projFilesWithNonSortedReferences);
                }
            }
            catch (Exception e)
            {
                _reporter.Error($"Error: {e.Message}");
                _reporter.Error(e.StackTrace ?? string.Empty);
                return 1;
            }
        }

        private static readonly string[] BuildOutputFolders = { "bin", "obj" };

        // Generated files under bin/ and obj/ (such as *.nuget.g.props) must not be sorted.
        private bool IsInBuildOutput(string root, string file)
        {
            var relative = _fileSystem.Path.GetRelativePath(root, file);
            var folders = relative.Split(_fileSystem.Path.DirectorySeparatorChar, _fileSystem.Path.AltDirectorySeparatorChar);
            return folders
                .Take(folders.Length - 1)
                .Any(folder => BuildOutputFolders.Contains(folder, StringComparer.OrdinalIgnoreCase));
        }

        private async Task<List<string>> Inspect(IEnumerable<string> projFiles)
        {
            var projFilesWithNonSortedReferences = new List<string>();

            foreach (var proj in projFiles)
            {
                await using var sw = new StringWriter();
                var doc = XDocument.Parse(await _fileSystem.File.ReadAllTextAsync(proj));

                const string elementTypes = "PackageReference|Reference|PackageVersion";
                var itemGroups = doc.XPathSelectElements($"//ItemGroup[{elementTypes}]");

                foreach (var itemGroup in itemGroups)
                {
                    var references = itemGroup.XPathSelectElements(elementTypes)
                        .Select(x => x.Attribute("Include")?.Value.ToLowerInvariant()).ToList();

                    if (references.Count <= 1) continue;

                    var sortedReferences = references.OrderBy(x => x).ToList();

                    var result = references.SequenceEqual(sortedReferences);

                    if (!result && !projFilesWithNonSortedReferences.Contains(proj))
                    {
                        projFilesWithNonSortedReferences.Add(proj);
                    }
                }
            }

            return await Task.FromResult(projFilesWithNonSortedReferences);
        }

        private void PrintInspectionResults(IEnumerable<string> projFiles,
            ICollection<string> projFilesWithNonSortedReferences)
        {
            foreach (var proj in projFiles)
            {
                if (projFilesWithNonSortedReferences.Contains(proj))
                {
                    _reporter.Error($"» {proj} X");
                }
                else
                {
                    _reporter.Output($"» {proj} ✓");
                }
            }
        }

        private async Task<int> SortReferences(IEnumerable<string> projFiles)
        {
            var xslt = GetXslTransform();

            foreach (var proj in projFiles)
            {
                _reporter.Output($"» {proj}");

                var originalContent = await _fileSystem.File.ReadAllTextAsync(proj);
                
                string trailingNewline = null;
                if (originalContent.Length > 0)
                {
                    if (originalContent.EndsWith("\r\n"))
                        trailingNewline = "\r\n";
                    else if (originalContent.EndsWith("\n"))
                        trailingNewline = "\n";
                }

                await using var sw = new StringWriter();
                var doc = XDocument.Parse(originalContent);
                xslt.Transform(doc.CreateNavigator(), null, sw);
                
                var transformedContent = sw.ToString();
                if (trailingNewline != null && !transformedContent.EndsWith("\n"))
                {
                    transformedContent += trailingNewline;
                }
                
                await _fileSystem.File.WriteAllTextAsync(proj, transformedContent);
            }

            return await Task.FromResult(0);
        }

        private static XslCompiledTransform GetXslTransform()
        {   
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream("DotNetSortRefs.Sort.xsl");
            using var reader = XmlReader.Create(stream!);
            var xslt = new XslCompiledTransform();
            xslt.Load(reader);
            return xslt;
        }
    }
}
