using Pumpalica.Api.Common;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Features.Auth;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users;

public interface IUserService
{
    Task<Result<UserProfileResponse>> GetProfileAsync(int userId, CancellationToken cancellationToken);
    Task<Result<UserProfileResponse>> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken);
    Task<Result<UserLookupResponse>> LookupAsync(string username, CancellationToken cancellationToken);
}

internal sealed class UserService(IUserRepository repository, IUnitOfWork unitOfWork) : IUserService
{
    public async Task<Result<UserProfileResponse>> GetProfileAsync(int userId, CancellationToken cancellationToken)
    {
        var userResult = await repository.GetByIdAsync(userId, cancellationToken);
        return userResult.IsSuccess ? ToResponse(userResult.Value) : userResult.Error;
    }

    public async Task<Result<UserProfileResponse>> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var userResult = await repository.GetByIdAsync(userId, cancellationToken);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        var user = userResult.Value;
        if (request.Username is not null)
        {
            var username = Text.NormalizeUsername(request.Username);
            if (await repository.UsernameTakenAsync(username, userId, cancellationToken))
            {
                return AuthErrors.UsernameTaken;
            }

            user.Username = username;
        }

        user.TimeZone = request.TimeZone ?? user.TimeZone;
        user.ReminderTime = request.ReminderTime ?? user.ReminderTime;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    public async Task<Result<UserLookupResponse>> LookupAsync(string username, CancellationToken cancellationToken)
    {
        var userResult = await repository.GetByUsernameAsync(Text.NormalizeUsername(username), cancellationToken);
        return userResult.IsSuccess ? new UserLookupResponse(userResult.Value.Id, userResult.Value.Username) : userResult.Error;
    }

    private static UserProfileResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.Username, user.EmailConfirmed, user.TimeZone, user.ReminderTime);
}
