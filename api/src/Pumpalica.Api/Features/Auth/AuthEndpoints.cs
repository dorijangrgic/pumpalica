using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Auth.ConfirmEmail;
using Pumpalica.Api.Features.Auth.ForgotPassword;
using Pumpalica.Api.Features.Auth.Login;
using Pumpalica.Api.Features.Auth.Logout;
using Pumpalica.Api.Features.Auth.Refresh;
using Pumpalica.Api.Features.Auth.Register;
using Pumpalica.Api.Features.Auth.ResetPassword;

namespace Pumpalica.Api.Features.Auth;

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

        group.MapPost("/resend-confirmation", async (IAuthService service, CancellationToken ct) =>
                (await service.ResendConfirmationAsync(ct)).ToHttpResult())
            .RequireAuthorization();

        group.MapPost("/forgot-password", async (ForgotPasswordRequest request, IAuthService service, CancellationToken ct) =>
                (await service.ForgotPasswordAsync(request, ct)).ToHttpResult())
            .Validate<ForgotPasswordRequest>();

        group.MapPost("/reset-password", async (ResetPasswordRequest request, IAuthService service, CancellationToken ct) =>
                (await service.ResetPasswordAsync(request, ct)).ToHttpResult())
            .Validate<ResetPasswordRequest>();
    }
}
