using Microsoft.Extensions.Options;
using Pumpalica.Api.Application;
using Pumpalica.Api.Application.Email;
using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Application.Security;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Features.Auth.ConfirmEmail;
using Pumpalica.Api.Features.Auth.ForgotPassword;
using Pumpalica.Api.Features.Auth.Login;
using Pumpalica.Api.Features.Auth.Logout;
using Pumpalica.Api.Features.Auth.Refresh;
using Pumpalica.Api.Features.Auth.Register;
using Pumpalica.Api.Features.Auth.ResetPassword;
using Pumpalica.Api.Features.Auth.Shared;

namespace Pumpalica.Api.Features.Auth;

internal sealed class AuthService(
    IAuthRepository repository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccessTokenProvider accessTokenProvider,
    ISecureTokenGenerator tokenGenerator,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    IOptions<AppOptions> appOptions,
    TimeProvider timeProvider) : IAuthService
{
    private readonly AppOptions _app = appOptions.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = Text.NormalizeEmail(request.Email);
        if (await repository.EmailExistsAsync(email, cancellationToken))
        {
            return AuthErrors.EmailTaken;
        }

        var username = Text.NormalizeUsername(request.Username);
        if (await repository.UsernameExistsAsync(username, cancellationToken))
        {
            return AuthErrors.UsernameTaken;
        }

        var timeZone = TimeZones.IsValid(request.TimeZone) ? request.TimeZone! : TimeZones.Default;
        var user = User.Create(email, username, passwordHasher.Hash(request.Password), timeZone, UtcNow);
        repository.AddUser(user);

        var confirmationToken = AddUserToken(user, UserTokenPurpose.EmailConfirmation, TimeSpan.FromHours(_app.EmailConfirmationLifetimeHours));
        await unitOfWork.SaveChangesAsync(cancellationToken); // the access token needs the generated user id

        var response = IssueTokens(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await SendConfirmationEmailAsync(user, confirmationToken, cancellationToken);
        return response;
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var login = request.Login.Trim();
        var user = Text.LooksLikeEmail(login)
            ? await repository.GetUserByEmailAsync(Text.NormalizeEmail(login), cancellationToken)
            : await repository.GetUserByUsernameAsync(Text.NormalizeUsername(login), cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return AuthErrors.InvalidCredentials;
        }

        var response = IssueTokens(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var current = await repository.GetRefreshTokenAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (current is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        if (current.IsRevoked)
        {
            // A revoked token was used again: assume it was stolen and end every session of this user.
            await repository.RevokeAllRefreshTokensAsync(current.UserId, UtcNow, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!current.IsActive(UtcNow))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        current.RevokedAt = UtcNow;
        var response = IssueTokens(current.User);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task<Result> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken)
    {
        var token = await repository.GetRefreshTokenAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (token is { IsRevoked: false })
        {
            token.RevokedAt = UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var tokenResult = await GetUsableTokenAsync(request.Token, UserTokenPurpose.EmailConfirmation, cancellationToken);
        if (tokenResult.IsFailure)
        {
            return tokenResult.Error;
        }

        var userToken = tokenResult.Value;
        userToken.UsedAt = UtcNow;
        userToken.User.EmailConfirmed = true;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ResendConfirmationAsync(CancellationToken cancellationToken)
    {
        var user = await repository.GetUserByIdAsync(currentUser.Id, cancellationToken);
        if (user is null)
        {
            return UserErrors.UserNotFound;
        }

        if (user.EmailConfirmed)
        {
            return AuthErrors.EmailAlreadyConfirmed;
        }

        var token = AddUserToken(user, UserTokenPurpose.EmailConfirmation, TimeSpan.FromHours(_app.EmailConfirmationLifetimeHours));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await SendConfirmationEmailAsync(user, token, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        // Always succeeds, so the endpoint does not reveal which e-mails have an account.
        var user = await repository.GetUserByEmailAsync(Text.NormalizeEmail(request.Email), cancellationToken);
        if (user is null)
        {
            return Result.Success();
        }

        var token = AddUserToken(user, UserTokenPurpose.PasswordReset, TimeSpan.FromMinutes(_app.PasswordResetLifetimeMinutes));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var link = $"{_app.FrontendBaseUrl}/nova-lozinka?token={Uri.EscapeDataString(token)}";
        await emailSender.SendAsync(AuthEmails.ResetPassword(user.Email, user.Username, link), cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var tokenResult = await GetUsableTokenAsync(request.Token, UserTokenPurpose.PasswordReset, cancellationToken);
        if (tokenResult.IsFailure)
        {
            return tokenResult.Error;
        }

        var userToken = tokenResult.Value;
        userToken.UsedAt = UtcNow;
        userToken.User.PasswordHash = passwordHasher.Hash(request.NewPassword);
        await repository.RevokeAllRefreshTokensAsync(userToken.UserId, UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result<UserToken>> GetUsableTokenAsync(string token, UserTokenPurpose purpose, CancellationToken cancellationToken)
    {
        var userToken = await repository.GetUserTokenAsync(tokenGenerator.Hash(token), purpose, cancellationToken);
        if (userToken is null || !userToken.IsUsable(UtcNow))
        {
            return AuthErrors.InvalidLinkToken;
        }

        return userToken;
    }

    private AuthResponse IssueTokens(User user)
    {
        var accessToken = accessTokenProvider.Create(user);
        var refreshToken = tokenGenerator.Generate();
        var entity = RefreshToken.Create(user, refreshToken.Hash, UtcNow, UtcNow.AddHours(_app.RefreshTokenLifetimeHours));
        repository.AddRefreshToken(entity);

        return AuthResponse.Create(accessToken, refreshToken.Value, entity.ExpiresAt);
    }

    private string AddUserToken(User user, UserTokenPurpose purpose, TimeSpan lifetime)
    {
        var token = tokenGenerator.Generate();
        repository.AddUserToken(UserToken.Create(user, purpose, token.Hash, UtcNow, UtcNow.Add(lifetime)));
        return token.Value;
    }

    private Task SendConfirmationEmailAsync(User user, string token, CancellationToken cancellationToken)
    {
        var link = $"{_app.FrontendBaseUrl}/potvrda-emaila?token={Uri.EscapeDataString(token)}";
        return emailSender.SendAsync(AuthEmails.ConfirmEmail(user.Email, user.Username, link), cancellationToken);
    }
}
