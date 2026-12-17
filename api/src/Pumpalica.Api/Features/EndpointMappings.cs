namespace Pumpalica.Api.Features;

public static class EndpointMappings
{
    public static void MapPumpalicaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapUserEndpoints();
        app.MapGroupEndpoints();
        app.MapInvitationEndpoints();
        app.MapWeekEndpoints();
        app.MapSubmissionEndpoints();
        app.MapLeaderboardEndpoints();
        app.MapPushEndpoints();
    }
}
