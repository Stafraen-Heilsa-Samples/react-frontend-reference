using System.Runtime.CompilerServices;
using FluentAssertions;

namespace Directorate.Health.TemplateUI.Tests.UnitTests;

/// <summary>
/// Where this repository is on disk, for tests that read or build its source rather than its assemblies.
/// </summary>
/// <remarks>
/// Found from this file's compile-time path (<see cref="CallerFilePathAttribute"/>), so it does not depend on
/// where the test output lands (<c>dotnet test --output &lt;dir&gt;</c> still works).
/// </remarks>
public static class RepositoryPaths
{
    private static readonly Lazy<DirectoryInfo> LazyRoot = new(() => FindRoot(), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Gets the directory holding the solution file, the repository root.
    /// </summary>
    public static DirectoryInfo Root => LazyRoot.Value;

    private static DirectoryInfo FindRoot([CallerFilePath] string thisFile = "")
    {
        var directory = new FileInfo(thisFile).Directory;

        while (directory is not null && directory.GetFiles("*.sln").Length == 0)
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull($"'{thisFile}' must live inside the repository that holds the solution file");

        return directory!;
    }
}
