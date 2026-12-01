using Directorate.Health.Library.UnitTestFramework;
using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;

public class FileStructureTests
{
    [Fact]
    public void Projects_MustNever_ResideDirectlyInSolutionRoot()
    {
        var projects = SolutionExtensions.GetProjects();
        var solutionDirectory = SolutionExtensions.GetSolutionDirectory();

        foreach (var project in projects)
        {
            project.FullPath.Should().StartWith(solutionDirectory.FullName);

            // Find out the folder depth of the projects
            var strippedProjectPath = project.FullPath.Substring(solutionDirectory.FullName.Length).Trim().TrimStart(Path.DirectorySeparatorChar);
            var split = strippedProjectPath.Split(Path.DirectorySeparatorChar, StringSplitOptions.TrimEntries);
            var directoryNames = split.Where(x => !x.Contains(".csproj")); // Skip the entry with the project file

            // There should be at least two folders
            directoryNames.Should().HaveCountGreaterOrEqualTo(2, "no project files must reside in the solution root folder, ensure correct folder placement for projects");
        }

    }
}
