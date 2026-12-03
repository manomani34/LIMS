
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LIMS.IntegrationTests.Authorization;

public sealed class AuthorizationWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private const string Issuer = "ChemResearchHub";
    private const string Audience = "LIMS.Api";

    private const string IssuerKey = "Authentication__Issuer";
    private const string AudienceKey = "Authentication__Audience";
    private const string PublicKeyKey = "Authentication__PublicKeyPem";
    private const string DatabaseKey = "ConnectionStrings__LimsDatabase";

    private readonly RSA _rsa = RSA.Create(2048);

    private readonly Dictionary<string, string?> _originalEnvironmentValues;

    public AuthorizationWebApplicationFactory()
    {
        _originalEnvironmentValues = new Dictionary<string, string?>
        {
            [IssuerKey] = Environment.GetEnvironmentVariable(IssuerKey),
            [AudienceKey] = Environment.GetEnvironmentVariable(AudienceKey),
            [PublicKeyKey] = Environment.GetEnvironmentVariable(PublicKeyKey),
            [DatabaseKey] = Environment.GetEnvironmentVariable(DatabaseKey)
        };

        Environment.SetEnvironmentVariable(IssuerKey, Issuer);
        Environment.SetEnvironmentVariable(AudienceKey, Audience);

        Environment.SetEnvironmentVariable(
            PublicKeyKey,
            _rsa.ExportSubjectPublicKeyInfoPem());

        Environment.SetEnvironmentVariable(
            DatabaseKey,
            "Server=localhost;" +
            "Database=LimsIntegrationTests;" +
            "User Id=test;" +
            "Password=NotARealPassword123!;" +
            "TrustServerCertificate=True");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services
                .AddControllers()
                .AddApplicationPart(
                    typeof(AuthorizationTestController).Assembly);
        });
    }

    public string CreateToken(string? permission = null)
    {
        var claims = new List<Claim>
        {
            new("sub", "integration-test-user"),
            new("name", "Integration Test User")
        };

        if (!string.IsNullOrWhiteSpace(permission))
        {
            claims.Add(new Claim("Permission", permission));
        }

        var credentials = new SigningCredentials(
            new RsaSecurityKey(_rsa),
            SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddSeconds(-5),
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            base.Dispose(true);

            foreach (var item in _originalEnvironmentValues)
            {
                Environment.SetEnvironmentVariable(item.Key, item.Value);
            }

            _rsa.Dispose();
            return;
        }

        base.Dispose(false);
    }
}
