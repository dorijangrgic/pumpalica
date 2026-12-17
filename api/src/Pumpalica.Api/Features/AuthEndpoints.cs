using Pumpalica.Api.Common;
using Pumpalica.Application.Features.Auth;

namespace Pumpalica.Api.Features;

public static class AuthEndpoints
{
    public const string RateLimitPolicy = "auth";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth").RequireRateLimiting(RateLimitPolicy);

        group.MapPost("/register", async (RegisterRequest request, IAuthService service, CancellationToken ct) =>
                (await service.RegisterAsync(request, ct)).ToHttpResult())
            .Validate<RegisterRequest>();

        group.MapPost("/login", async (LoginRequest request, IAuthService service, CancellationToken ct) =>
                (await service.LoginAsync(request, ct)).ToHttpResult())
            .Validate<LoginRequest>();

        group.MapPost("/refresh", async (RefreshRequest request, IAuthService service, CancellationToken ct) =>
                (await service.RefreshAsync(request, ct)).ToHttpResult())
            .Validate<RefreshRequest>();

        group.MapPost("/logout", async (LogoutRequest request, IAuthService service, CancellationToken ct) =>
                (await service.LogoutAsync(request, ct)).ToHttpResult())
            .Validate<LogoutRequest>();

        group.MapPost("/confirm-email", async (ConfirmEmailRequest request, IAuthService service, CancellationToken ct) =>
                (await service.ConfirmEmailAsync(request, ct)).ToHttpResult())
            .Validate<ConfirmEmailRequest>();

        group.MapPost("/resend-confirmation", async (HttpContext http, IAuthService service, CancellationToken ct) =>
                (await service.ResendConfirmationAsync(http.User.GetUserId(), ct)).ToHttpResult())
            .RequireAuthorization();

        group.MapPost("/forgot-password", async (ForgotPasswordRequest request, IAuthService service, CancellationToken ct) =>
                (await service.ForgotPasswordAsync(request, ct)).ToHttpResult())
            .Validate<ForgotPasswordRequest>();

        group.MapPost("/reset-password", async (ResetPasswordRequest request, IAuthService service, CancellationToken ct) =>
                (await service.ResetPasswordAsync(request, ct)).ToHttpResult())
            .Validate<ResetPasswordRequest>();
    }
}
