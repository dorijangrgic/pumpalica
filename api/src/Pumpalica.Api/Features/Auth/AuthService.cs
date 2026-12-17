using Microsoft.Extensions.Options;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);
    Task<Result> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken);
    Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken);
    Task<Result> ResendConfirmationAsync(int userId, CancellationToken cancellationToken);
    Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

internal sealed class AuthService(
    IAuthRepository repository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccessTokenProvider accessTokenProvider,
    ISecureTokenGenerator tokenGenerator,
    IEmailSender emailSender,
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

        var user = new User
        {
            Email = email,
            Username = username,
            PasswordHash = passwordHasher.Hash(request.Password),
            TimeZone = TimeZones.IsValid(request.TimeZone) ? request.TimeZone! : TimeZones.Default,
            CreatedAt = UtcNow
        };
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
        var userResult = Text.LooksLikeEmail(login)
            ? await repository.GetUserByEmailAsync(Text.NormalizeEmail(login), cancellationToken)
            : await repository.GetUserByUsernameAsync(Text.NormalizeUsername(login), cancellationToken);
        if (userResult.IsFailure || !passwordHasher.Verify(request.Password, userResult.Value.PasswordHash))
        {
            return AuthErrors.InvalidCredentials;
        }

        var response = IssueTokens(userResult.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var tokenResult = await repository.GetRefreshTokenAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (tokenResult.IsFailure)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var current = tokenResult.Value;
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
        var tokenResult = await repository.GetRefreshTokenAsync(tokenGenerator.Hash(request.RefreshToken), cancellationToken);
        if (tokenResult.IsSuccess && !tokenResult.Value.IsRevoked)
        {
            tokenResult.Value.RevokedAt = UtcNow;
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

    public async Task<Result> ResendConfirmationAsync(int userId, CancellationToken cancellationToken)
    {
        var userResult = await repository.GetUserByIdAsync(userId, cancellationToken);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        var user = userResult.Value;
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
        var userResult = await repository.GetUserByEmailAsync(Text.NormalizeEmail(request.Email), cancellationToken);
        if (userResult.IsFailure)
        {
            return Result.Success();
        }

        var user = userResult.Value;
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
        var tokenResult = await repository.GetUserTokenAsync(tokenGenerator.Hash(token), purpose, cancellationToken);
        if (tokenResult.IsFailure || !tokenResult.Value.IsUsable(UtcNow))
        {
            return AuthErrors.InvalidLinkToken;
        }

        return tokenResult.Value;
    }

    private AuthResponse IssueTokens(User user)
    {
        var accessToken = accessTokenProvider.Create(user);
        var refreshToken = tokenGenerator.Generate();
        var entity = new RefreshToken
        {
            User = user,
            TokenHash = refreshToken.Hash,
            CreatedAt = UtcNow,
            ExpiresAt = UtcNow.AddHours(_app.RefreshTokenLifetimeHours)
        };
        repository.AddRefreshToken(entity);

        return new AuthResponse(accessToken.Token, accessToken.ExpiresAt, refreshToken.Value, entity.ExpiresAt);
    }

    private string AddUserToken(User user, UserTokenPurpose purpose, TimeSpan lifetime)
    {
        var token = tokenGenerator.Generate();
        repository.AddUserToken(new UserToken
        {
            User = user,
            Purpose = purpose,
            TokenHash = token.Hash,
            CreatedAt = UtcNow,
            ExpiresAt = UtcNow.Add(lifetime)
        });
        return token.Value;
    }

    private Task SendConfirmationEmailAsync(User user, string token, CancellationToken cancellationToken)
    {
        var link = $"{_app.FrontendBaseUrl}/potvrda-emaila?token={Uri.EscapeDataString(token)}";
        return emailSender.SendAsync(AuthEmails.ConfirmEmail(user.Email, user.Username, link), cancellationToken);
    }
}
