<img src="https://raw.githubusercontent.com/mysticmind/dotnet-sort-refs/master/assets/icon.png" alt="dotnet-sort-refs icon: a list of package references with an A to Z arrow" width="96">

# dotnet-sort-refs
[![CI](https://github.com/mysticmind/dotnet-sort-refs/actions/workflows/ci.yaml/badge.svg?branch=master)](https://github.com/mysticmind/dotnet-sort-refs/actions/workflows/ci.yaml) [![NuGet Version](https://badgen.net/nuget/v/dotnet-sort-refs)](https://www.nuget.org/packages/dotnet-sort-refs/)

A .NET global tool to alphabetically sort package references in your .csproj, .fsproj and .props files, including `Directory.Packages.props` for central package management.

If you have benefitted from this library and has saved you a bunch of time, please feel free to buy me a coffee!<br>
<a href="https://github.com/sponsors/mysticmind" target="_blank"><img height="30" style="border:0px;height:36px;" src="https://img.shields.io/static/v1?label=GitHub Sponsor&message=%E2%9D%A4&logo=GitHub" border="0" alt="GitHub Sponsor" /></a> <!--<a href="https://ko-fi.com/babuannamalai" target="_blank"><img height="36" style="border:0px;height:36px;" src="https://cdn.ko-fi.com/cdn/kofi4.png?v=3" border="0" alt="Buy Me a Coffee at ko-fi.com" /></a> <a href="https://www.buymeacoffee.com/babuannamalai" target="_blank"><img src="https://cdn.buymeacoffee.com/buttons/default-orange.png" alt="Buy Me A Coffee" height="36" width="174"></a>-->

## Why use this tool?
References and package references in a project file are the most updated parts. Sorting the references helps with the following:
- Easier merges on source control (git). Without sorting the package references in the project file, you may end up with more merge conflicts to fix. 
- It will be easier to go through the list of package references if you manually edit the file or view changes using a diff tool.

## Installation
```bash
dotnet tool install --global dotnet-sort-refs
```

Version 2.3.0 and later requires .NET 8 or newer. It also runs on any newer runtime you have installed, including future major versions.

If you only have an older runtime (.NET Core 3.1 or .NET 5, 6 or 7), install version 2.2.0, the last release that supports them:
```bash
dotnet tool install --global dotnet-sort-refs --version 2.2.0
```

## Usage
```text
Usage: dotnet sort-refs [options] <Path>

Arguments:
  Path          The path to a .csproj, .fsproj or .props file, or a directory.
                If a directory is specified, all .csproj, .fsproj and .props
                files within the folder tree will be processed, skipping bin and
                obj folders. If none is specified, the current directory is
                used.

Options:
  --version     Show version information.
  -?|-h|--help  Show help information.
  -i|--inspect  Specifies whether to inspect and return a non-zero exit code if
                one or more projects have non-sorted package references.
```

Note: `dotnet sort-refs` and `dotnet-sort-refs` are valid usages to run the tool.

## Development
Build and run the tests from the repository root:
```bash
dotnet build src/DotNetSortRefs.sln
dotnet test --project src/DotNetSortRefs.Tests/DotNetSortRefs.Tests.csproj
```

Building every target needs the .NET 11 SDK. The tests target .NET 10 and run against an in-memory file system, so they never touch real project files.
