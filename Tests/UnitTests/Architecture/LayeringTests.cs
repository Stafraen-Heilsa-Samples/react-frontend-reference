using Directorate.Health.Library.UnitTestFramework;
using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;


public class LayeringTests
{
    // Layering rules, Þróunarhandbók 6. útg., kafli 9.5.6 and Viðaukar 16.2
    [Fact]
    public void Managers_MustNever_ReferenceEndpoints()
    {
        NoProjects.In("/Managers/").MayReference("/Endpoints/");
    }

    [Fact]
    public void Managers_MustNever_ReferenceClients()
    {
        NoProjects.In("/Managers/").MayReference("/Clients/");
    }

    [Fact]
    public void Endpoints_MustNever_ReferenceClients()
    {
        NoProjects.In("/Endpoints/").MayReference("/Clients/");
    }

    [Fact]
    public void Core_MustNever_ReferenceOuterLayers()
    {
        NoProjects.In("/Core/").MayReference("/Managers/");
        NoProjects.In("/Core/").MayReference("/Endpoints/");
        NoProjects.In("/Core/").MayReference("/Clients/");
    }

    [Fact]
    public void Clients_MustNever_BeReferencedByOtherLayers()
    {
        OnlyProjects.In("/Clients/").MayReference("/Clients/");
    }

    internal class NoProjects
    {
        private string projectsInFolder;

        private NoProjects(string projectsInFolder)
        {
            this.projectsInFolder = projectsInFolder?.Replace('/', Path.DirectorySeparatorChar);
        }

        public static NoProjects In(string folder)
        {
            return new NoProjects(folder);
        }

        public void MayReference(string pathSegment)
        {
            pathSegment = pathSegment?.Replace('/', Path.DirectorySeparatorChar);
            var projects = SolutionExtensions.GetProjects(projectsInFolder);
            projects.Should().NotBeEmpty();

            // Check if any of the projects contain project links
            foreach (var project in projects)
            {
                var projectReferences = project.GetProjectReferences();
                foreach (var projectReference in projectReferences)
                {
                    projectReference.Include.Should().NotContain(pathSegment, $"projects under \"{projectsInFolder}\" must not reference projects in \"{pathSegment}\" directly, please fix this in  \"{project.FullPath}\"");
                }
            }
        }
    }

    internal class OnlyProjects
    {
        private string projectsInFolder;

        private OnlyProjects(string projectsInFolder)
        {
            this.projectsInFolder = projectsInFolder?.Replace('/', Path.DirectorySeparatorChar);
        }

        public static OnlyProjects In(string folder)
        {
            return new OnlyProjects(folder);
        }

        public void MayReference(string pathSegment)
        {
            pathSegment = pathSegment?.Replace('/', Path.DirectorySeparatorChar);
            var projects = SolutionExtensions.GetProjects();
            projects.Should().NotBeEmpty();

            // Check if any projects not under the allowed path reference the projects in question
            foreach (var project in projects)
            {
                // Exclude projects that are allowed to reference, projects within the pathsegment and the test
                // projects (which host the client in process to test the real pipeline) from the check
                if (project.FullPath.Contains(projectsInFolder) || project.FullPath.Contains(pathSegment) ||
                    project.FullPath.Contains($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}"))
                {
                    continue;
                }

                var projectReferences = project.GetProjectReferences();
                foreach (var projectReference in projectReferences)
                {
                    projectReference.Include.Should().NotContain(pathSegment, $"projects under \"{projectsInFolder}\" must not reference projects in \"{pathSegment}\" directly, please fix this in  \"{project.FullPath}\"");
                }
            }
        }
}
}
