
using System.Net;

namespace LIMS.IntegrationTests.Authorization;

public sealed class AuthorizationHttpTests
    : IClassFixture<AuthorizationWebApplicationFactory>
{
    private const string Endpoint =
        "/__test/authorization/experiments";

    private const string RequiredPermission =
        "Laboratory.Experiments.Create";

    private readonly AuthorizationWebApplicationFactory _factory;

    public AuthorizationHttpTests(
        AuthorizationWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetExperiments_ShouldReturn401_WhenTokenIsMissing()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetExperiments_ShouldReturn403_WhenPermissionIsMissing()
    {
        using var client = _factory.CreateClient();

        var token = _factory.CreateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetExperiments_ShouldReturn200_WhenPermissionIsGranted()
    {
        using var client = _factory.CreateClient();

        var token = _factory.CreateToken(
            RequiredPermission);

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}
