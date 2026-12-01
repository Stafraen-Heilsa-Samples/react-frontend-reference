using System.Security.Claims;
using Directorate.Health.TemplateUI.Core.Configuration.Authorization;
using Directorate.Health.TemplateUI.Core.Providers.Providers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Core.Providers;

public class AuthenticatedUserProviderTests
{
    [Fact]
    public void Properties_AuthenticatedUser_ReadClaims()
    {
        // Setup
        var underTest = new AuthenticatedUserProvider(AccessorFor(new ClaimsIdentity(
                                                                                     [
                                                                                         new Claim("nationalId", "0101302989"),
                                                                                         new Claim("name", "Prófun Prófunarson"),
                                                                                         new Claim(PermissionClaims.OverviewRead, "True"),
                                                                                         new Claim("Something-Else", "True"),
                                                                                     ],
                                                                                     authenticationType: "Test")));

        // Verify
        underTest.NationalId.Should().Be("0101302989");
        underTest.FullName.Should().Be("Prófun Prófunarson");
        underTest.GetPermissions().Should().Equal(PermissionClaims.OverviewRead);
    }

    [Fact]
    public void GetPermissions_Unauthenticated_ReturnsEmpty()
    {
        // An unauthenticated identity carrying a permission claim must not be reported as holding it
        var underTest = new AuthenticatedUserProvider(AccessorFor(new ClaimsIdentity([new Claim(PermissionClaims.OverviewRead, "True")])));

        underTest.GetPermissions().Should().BeEmpty();
        underTest.FullName.Should().BeNull();
    }

    [Fact]
    public void ApplicationAccessClaim_ApplicationName_IsPrefixedWithAuthorized()
    {
        PermissionClaims.ApplicationAccessClaim("TemplateUiWeb").Should().Be("Authorized.TemplateUiWeb");
    }

    private static IHttpContextAccessor AccessorFor(ClaimsIdentity identity)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(x => x.HttpContext).Returns(new DefaultHttpContext { User = new ClaimsPrincipal(identity) });
        return accessor.Object;
    }
}
