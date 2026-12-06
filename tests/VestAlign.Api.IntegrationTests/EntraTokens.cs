using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using VestAlign.Api.Authentication;

namespace VestAlign.Api.IntegrationTests;

/// <summary>
/// Stands in for Entra External ID (copied from FinGuard's EntraTokens): the Api gets a <c>ciamlogin.com</c> authority
/// and audience like production, and its metadata is replaced by a static document with a test RSA key, so nothing
/// goes to the network. Placeholder identifiers only.
/// </summary>
internal static class EntraTokens
{
    public const string TenantId = "00000000-0000-4000-8000-0000000000e1";
    public const string Authority = $"https://vestalignidtest.ciamlogin.com/{TenantId}/v2.0";

    /// <summary>The issuer the metadata document returns: the tenant id is the host.</summary>
    public const string Issuer = $"https://{TenantId}.ciamlogin.com/{TenantId}/v2.0";

    /// <summary>The API app's client id: the <c>aud</c> of a v2 access token.</summary>
    public const string Audience = "00000000-0000-4000-8000-0000000000a1";

    private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "vestalign-test-key" };

    /// <summary>Authority, audience and the static metadata: the Api validates Entra-shaped test tokens.</summary>
    public static void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting("Authentication:Schemes:Bearer:Authority", Authority);
        builder.UseSetting("Authentication:Schemes:Bearer:Audience", Audience);
        builder.ConfigureTestServices(services => services.PostConfigure<JwtBearerOptions>(
            JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
                metadata.SigningKeys.Add(SigningKey);
                options.Configuration = metadata;
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
            }));
    }

    /// <summary>The environment, with the Entra test authority outside Development (where the Api requires one).</summary>
    public static void UseEnvironment(IWebHostBuilder builder, string environment)
    {
        builder.UseEnvironment(environment);
        if (environment != "Development")
        {
            Configure(builder);
        }
    }

    public static VestAlignApiFactory CreateFactory(string connectionString, Action<IWebHostBuilder>? configure = null) =>
        new(connectionString, configure: builder =>
        {
            Configure(builder);
            configure?.Invoke(builder);
        });

    public static string CreateToken(
        string objectId,
        string issuer = Issuer,
        string audience = Audience,
        string? scope = AuthorizationPolicies.RequiredScope,
        string? role = null,
        DateTime? expires = null,
        bool signed = true)
    {
        var now = DateTime.UtcNow;
        var claims = new Dictionary<string, object> { ["sub"] = $"pairwise-{objectId}", ["oid"] = objectId };
        if (scope is not null)
        {
            claims["scp"] = scope;
        }

        if (role is not null)
        {
            claims["roles"] = new[] { role };
        }

        var notBefore = expires is { } e && e < now ? e.AddHours(-1) : now;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = notBefore,
            NotBefore = notBefore,
            Expires = expires ?? now.AddHours(1),
            SigningCredentials = signed ? new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256) : null,
        });
    }

    public static HttpClient CreateClient(VestAlignApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
