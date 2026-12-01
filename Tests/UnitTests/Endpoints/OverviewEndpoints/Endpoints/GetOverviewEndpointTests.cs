using Directorate.Health.TemplateUI.Core.Contracts.Overview;
using Directorate.Health.TemplateUI.Endpoints.OverviewEndpoints.Endpoints;
using Directorate.Health.TemplateUI.Managers.OverviewManager.Interfaces;
using FastEndpoints;
using FluentAssertions;
using Moq;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Endpoints.OverviewEndpoints.Endpoints;

public class GetOverviewEndpointTests
{
    [Fact]
    public async Task HandleAsync_Default_ReturnsOverviewFromManager()
    {
        // Setup
        var expected = new OverviewResponse
        {
            ServiceName = "TemplateWebClient",
            EnvironmentName = "Development",
            ServerTimeUtc = new DateTimeOffset(2027, 1, 15, 10, 30, 0, TimeSpan.Zero),
        };
        var mockOverviewManager = new Mock<IOverviewManager>();
        mockOverviewManager.Setup(x => x.GetOverview()).Returns(expected);

        // Test
        var underTest = Factory.Create<GetOverviewEndpoint>(mockOverviewManager.Object);
        await underTest.HandleAsync(CancellationToken.None);

        // Verify
        underTest.Response.Should().BeSameAs(expected);
        mockOverviewManager.Verify(x => x.GetOverview(), Times.Once);
        mockOverviewManager.VerifyNoOtherCalls();
    }

    [Fact]
    public void Configure_Default_MapsGetOverviewRoute()
    {
        // Test
        var underTest = Factory.Create<GetOverviewEndpoint>(new Mock<IOverviewManager>().Object);

        // Verify
        underTest.Definition.Routes.Should().Contain(GetOverviewEndpoint.Route);
        underTest.Definition.Verbs.Should().Contain("GET");
    }
}
