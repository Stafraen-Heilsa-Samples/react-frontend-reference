using System.Security.Claims;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Clients.TemplateWebClient.Middleware;

public class ApiUnauthorizedMiddlewareTests
{
    [Theory]
    [InlineData("/api", true)]
    [InlineData("/api/overview", true)]
    [InlineData("/API/OVERVIEW", true)]
    [InlineData("/apifoo", false)]
    [InlineData("/", false)]
    [InlineData("/accessdenied", false)]
    public void ShouldChallengeAsUnauthorized_Anonymous_MatchesOnlyTheApiSegment(string path, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        ApiUnauthorizedMiddleware.ShouldChallengeAsUnauthorized(context).Should().Be(expected);
    }

    [Fact]
    public void ShouldChallengeAsUnauthorized_AuthenticatedPrincipal_IsFalse()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/overview";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "Test"));

        ApiUnauthorizedMiddleware.ShouldChallengeAsUnauthorized(context).Should().BeFalse();
    }

    [Fact]
    public async Task InvokeAsync_AnonymousApiRequest_Returns401WithoutCallingNextAsync()
    {
        var nextCalled = false;
        var middleware = new ApiUnauthorizedMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/overview";

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        nextCalled.Should().BeFalse();
    }
}
