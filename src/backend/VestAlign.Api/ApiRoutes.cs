namespace VestAlign.Api;

/// <summary>Versioned route groups. Endpoint groups map under <see cref="V1"/> from Brief #5 on.</summary>
internal static class ApiRoutes
{
    public const string V1Prefix = "/api/v1";

    public static RouteGroupBuilder V1(this IEndpointRouteBuilder endpoints) => endpoints.MapGroup(V1Prefix);
}
