using System.Reflection;
using System.Security.Claims;
using BitFinance.API.Authentication;
using BitFinance.API.Controllers;
using BitFinance.Business.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace BitFinance.API.UnitTests;

public class ApiKeyBudgetEndpointTests
{
    [Theory]
    [InlineData(nameof(OrganizationsController.GetBudget))]
    [InlineData(nameof(OrganizationsController.UpsertBudget))]
    public void BudgetEndpoints_OptInToApiKeys(string actionName)
    {
        var method = typeof(OrganizationsController).GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(method);
        Assert.NotNull(method!.GetCustomAttribute<AllowApiKeyAttribute>());
    }

    [Theory]
    [InlineData(nameof(OrganizationsController.UpdateOrganization))]
    [InlineData(nameof(OrganizationsController.DeleteOrganization))]
    [InlineData(nameof(OrganizationsController.TransferOwnership))]
    [InlineData(nameof(OrganizationsController.CreateInvite))]
    [InlineData(nameof(OrganizationsController.UpdateMemberRole))]
    [InlineData(nameof(OrganizationsController.RemoveMember))]
    public void SensitiveOrganizationEndpoints_DoNotOptInToApiKeys(string actionName)
    {
        var method = typeof(OrganizationsController).GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(method);
        Assert.Null(method!.GetCustomAttribute<AllowApiKeyAttribute>());
    }

    [Fact]
    public void ApiKeyScopeFilter_ReadOnlyKey_AllowsGetBudgetAndRejectsPutBudget()
    {
        var organizationId = Guid.NewGuid();
        var filter = new ApiKeyScopeFilter();

        var getContext = CreateContext(organizationId, ApiKeyAccess.Read, HttpMethods.Get, allowApiKey: true);
        filter.OnAuthorization(getContext);
        Assert.Null(getContext.Result);

        var putContext = CreateContext(organizationId, ApiKeyAccess.Read, HttpMethods.Put, allowApiKey: true);
        filter.OnAuthorization(putContext);
        var forbidden = Assert.IsType<ObjectResult>(putContext.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public void ApiKeyScopeFilter_ReadWriteKey_AllowsPutBudget()
    {
        var organizationId = Guid.NewGuid();
        var filter = new ApiKeyScopeFilter();

        var putContext = CreateContext(organizationId, ApiKeyAccess.ReadWrite, HttpMethods.Put, allowApiKey: true);
        filter.OnAuthorization(putContext);

        Assert.Null(putContext.Result);
    }

    private static AuthorizationFilterContext CreateContext(
        Guid organizationId,
        ApiKeyAccess access,
        string httpMethod,
        bool allowApiKey)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = httpMethod;
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "user-1"),
            new Claim(ApiKeyClaims.KeyId, Guid.NewGuid().ToString()),
            new Claim(ApiKeyClaims.Organization, $"{organizationId}:{access}")
        ], ApiKeyAuthenticationHandler.SchemeName));

        var routeData = new RouteData();
        routeData.Values["organizationId"] = organizationId.ToString();

        var descriptor = new ActionDescriptor
        {
            EndpointMetadata = allowApiKey ? [new AllowApiKeyAttribute()] : []
        };

        var actionContext = new ActionContext(httpContext, routeData, descriptor);
        return new AuthorizationFilterContext(actionContext, []);
    }
}
