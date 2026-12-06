using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Api.Authentication;

namespace VestAlign.Api.IntegrationTests;

/// <summary>
/// Test-only endpoints, added by the tests and never by the Api: <c>/test/auth/user</c> under the fallback policy and
/// <c>/test/auth/admin</c> under <c>CatalogAdmin</c>. They run in their own routing branch ahead of the Api's pipeline,
/// with the Api's authentication scheme and policies (fallback included); other paths go on to the Api untouched.
/// </summary>
internal static class AuthProbe
{
    public const string UserPath = "/test/auth/user";
    public const string AdminPath = "/test/auth/admin";

    public static void Map(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, Filter>());

    private sealed class Filter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet(UserPath, () => TypedResults.Ok());
                endpoints.MapGet(AdminPath, () => TypedResults.Ok()).RequireAuthorization(AuthorizationPolicies.CatalogAdmin);
            });
            next(app);
        };
    }
}
