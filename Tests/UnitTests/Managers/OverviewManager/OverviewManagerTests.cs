using Directorate.Health.TemplateUI.Managers.OverviewManager;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Managers.OverviewManager;

public class OverviewManagerTests
{
    [Fact]
    public void GetOverview_Default_ReturnsHostEnvironmentAndServerTime()
    {
        // Setup
        var expectedTime = new DateTimeOffset(2027, 1, 15, 10, 30, 0, TimeSpan.Zero);
        var mockHostEnvironment = new Mock<IHostEnvironment>();
        mockHostEnvironment.Setup(x => x.ApplicationName).Returns("TemplateWebClient");
        mockHostEnvironment.Setup(x => x.EnvironmentName).Returns("Development");
        var mockTimeProvider = new Mock<TimeProvider>();
        mockTimeProvider.Setup(x => x.GetUtcNow()).Returns(expectedTime);

        // Test
        var underTest = new TemplateUI.Managers.OverviewManager.OverviewManager(mockHostEnvironment.Object, mockTimeProvider.Object);
        var observed = underTest.GetOverview();

        // Verify
        observed.ServiceName.Should().Be("TemplateWebClient");
        observed.EnvironmentName.Should().Be("Development");
        observed.ServerTimeUtc.Should().Be(expectedTime);
    }
}
