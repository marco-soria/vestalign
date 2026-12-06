using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Questionnaire.GetQuestionnaire;

namespace VestAlign.Api.Endpoints;

internal static class QuestionnaireEndpoints
{
    public static RouteGroupBuilder MapQuestionnaireEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/questionnaire", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetQuestionnaireQuery(), cancellationToken)).ToHttpResult())
            .WithTags("Questionnaire")
            .WithName("GetQuestionnaire")
            .WithSummary("The current questionnaire: sections, questions and options with their wording, without points.")
            .Produces<QuestionnaireResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);
        return v1;
    }
}
