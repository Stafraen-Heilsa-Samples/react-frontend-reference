using System.Xml.Linq;
using Directorate.Health.Library.UnitTestFramework;
using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;

public class ProjectNamingTests
{
    [Fact]
    public void Projects_MustHave_NamespaceStartingWithDirectorate()
    {
        var projects = SolutionExtensions.GetProjects();
        foreach (var project in projects)
        {
            var rootNamespaceElement = project.ProjectXml.Root.Elements("PropertyGroup").Elements("RootNamespace").FirstOrDefault();
            rootNamespaceElement.Should().NotBeNull($"all projects must have root namespace defined, check .csproj file for project '{project.Name}'");
            rootNamespaceElement.Value.Should().StartWithEquivalentOf("Directorate.Health.");
        }
    }
}
