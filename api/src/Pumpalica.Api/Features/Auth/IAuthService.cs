using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Auth.ConfirmEmail;
using Pumpalica.Api.Features.Auth.ForgotPassword;
using Pumpalica.Api.Features.Auth.Login;
using Pumpalica.Api.Features.Auth.Logout;
using Pumpalica.Api.Features.Auth.Refresh;
using Pumpalica.Api.Features.Auth.Register;
using Pumpalica.Api.Features.Auth.ResetPassword;
using Pumpalica.Api.Features.Auth.Shared;

namespace Pumpalica.Api.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);
    Task<Result> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken);
    Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken);
    Task<Result> ResendConfirmationAsync(CancellationToken cancellationToken);
    Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}
