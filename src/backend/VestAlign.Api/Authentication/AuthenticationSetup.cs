using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace VestAlign.Api.Authentication;

internal static class AuthenticationSetup
{
    internal const string AuthorityKey = "Authentication:Schemes:Bearer:Authority";
    internal const string AudienceKey = "Authentication:Schemes:Bearer:Audience";

    /// <summary>
    /// JWT bearer authentication (ADR-0006; FinGuard D-370, D-379) and the authorization policies. With
    /// <c>Authentication:Schemes:Bearer:Authority</c> set, tokens are validated against that authority (Entra External ID,
    /// <c>ciamlogin.com</c>) in every environment: issuer and signing keys from its metadata, the audience from
    /// <c>Authentication:Schemes:Bearer:Audience</c>. Without it, Development validates tokens from
    /// <see cref="DevTokenIssuer"/> and every other environment refuses to start.
    /// </summary>
    public static WebApplicationBuilder AddVestAlignAuthentication(this WebApplicationBuilder builder)
    {
        var authentication = builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);

        if (!string.IsNullOrWhiteSpace(builder.Configuration[AuthorityKey]))
        {
            RejectWhitespaceOrControlCharacters(AuthorityKey, builder.Configuration[AuthorityKey]);
            RejectWhitespaceOrControlCharacters(AudienceKey, builder.Configuration[AudienceKey]);
            // The framework binds Authority from Authentication:Schemes:Bearer but not Audience (only ValidAudiences), so
            // it is set here; without one no token could be valid. The issuer comes from the authority's metadata.
            var audience = builder.Configuration[AudienceKey];
            if (string.IsNullOrWhiteSpace(audience))
            {
                throw new InvalidOperationException($"'{AudienceKey}' is missing. Set it to the API app's client id.");
            }

            authentication.AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.Audience = audience;
            });
        }
        else if (builder.Environment.IsDevelopment())
        {
            var issuer = new DevTokenIssuer();
            builder.Services.AddSingleton(issuer);
            authentication.AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = DevIdentities.Issuer,
                    ValidAudience = DevIdentities.Audience,
                    IssuerSigningKey = issuer.SigningKey,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                };
            });
        }
        else
        {
            // The startup check of the development sign-in: it never runs outside Development.
            throw new InvalidOperationException(
                $"'{AuthorityKey}' is missing. Outside Development the Api needs an external token authority; "
                + "the development sign-in runs only in Development.");
        }

        builder.Services.AddSingleton<IAuthorizationHandler, ApiScopeRequirement>();
        builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, UnmatchedRouteResultHandler>();
        var apiUser = new AuthorizationPolicyBuilder().RequireApiScope().Build();
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.ApiUser, apiUser)
            .AddPolicy(AuthorizationPolicies.CatalogAdmin, policy => policy
                .Combine(apiUser)
                .RequireClaim(AuthorizationPolicies.RolesClaim, AuthorizationPolicies.CatalogAdminRole))
            .SetFallbackPolicy(apiUser);

        return builder;
    }

    /// <summary>True when the development issuer is active: Development without an external authority.</summary>
    public static bool UsesDevTokenIssuer(this WebApplication app) => app.Services.GetService<DevTokenIssuer>() is not null;

    /// <summary>
    /// A pasted trailing CR+LF once reached Entra inside the scope (FinGuard, AADSTS500011); a value like that never
    /// matches a token, so the Api fails at startup instead. The message names the setting, never the value.
    /// </summary>
    private static void RejectWhitespaceOrControlCharacters(string key, string? value)
    {
        if (value is not null && value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            throw new InvalidOperationException($"'{key}' must not contain whitespace or control characters.");
        }
    }
}
