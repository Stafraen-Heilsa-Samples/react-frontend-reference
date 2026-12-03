using System.Security.Claims;
using Directorate.Health.TemplateUI.Clients.TemplateWebClient.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Clients.TemplateWebClient.Middleware;

public class ApiAntiforgeryMiddlewareTests
{
    [Theory]
    [InlineData("POST", "/api/session/signout", true)]
    [InlineData("PUT", "/api/anything", true)]
    [InlineData("PATCH", "/API/ANYTHING", true)]
    [InlineData("DELETE", "/api", true)]
    [InlineData("GET", "/api/overview", false)]
    [InlineData("HEAD", "/api/overview", false)]
    [InlineData("OPTIONS", "/api/overview", false)]
    [InlineData("TRACE", "/api/overview", false)]
    [InlineData("POST", "/apifoo", false)]
    [InlineData("POST", "/accessdenied", false)]
    public void RequiresValidation_MethodAndPath_OnlyUnsafeMethodsUnderApi(string method, string path, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;

        ApiAntiforgeryMiddleware.RequiresValidation(context).Should().Be(expected);
    }

    [Theory]
    [InlineData("GET", "/api/session", true, true)]
    [InlineData("GET", "/API/SESSION", true, true)]
    [InlineData("GET", "/api/session", false, false)]
    [InlineData("POST", "/api/session", true, false)]
    [InlineData("GET", "/api/overview", true, false)]
    [InlineData("GET", "/", true, false)]
    public void ShouldIssueToken_OnlyAuthenticatedGetSession(string method, string path, bool authenticated, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        if (authenticated)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "Test"));
        }

        ApiAntiforgeryMiddleware.ShouldIssueToken(context).Should().Be(expected);
    }
}
