using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Application.Validation;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Auth;
using Pumpalica.Api.Features.Users.Lookup;
using Pumpalica.Api.Features.Users.Shared;
using Pumpalica.Api.Features.Users.UpdateProfile;

namespace Pumpalica.Api.Features.Users;

internal sealed class UserService(IUserRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser) : IUserService
{
    public async Task<Result<UserProfileResponse>> GetProfileAsync(CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdReadOnlyAsync(currentUser.Id, cancellationToken);
        return user is null ? UserErrors.UserNotFound : UserProfileResponse.From(user);
    }

    public async Task<Result<UserProfileResponse>> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(currentUser.Id, cancellationToken);
        if (user is null)
        {
            return UserErrors.UserNotFound;
        }

        if (request.Username is not null)
        {
            var username = Text.NormalizeUsername(request.Username);
            if (await repository.UsernameTakenAsync(username, user.Id, cancellationToken))
            {
                return AuthErrors.UsernameTaken;
            }

            user.Username = username;
        }

        user.TimeZone = request.TimeZone ?? user.TimeZone;
        user.ReminderTime = request.ReminderTime ?? user.ReminderTime;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserProfileResponse.From(user);
    }

    public async Task<Result<UserLookupResponse>> LookupAsync(string username, CancellationToken cancellationToken)
    {
        var user = await repository.GetByUsernameReadOnlyAsync(Text.NormalizeUsername(username), cancellationToken);
        return user is null ? UserErrors.UserNotFound : UserLookupResponse.From(user);
    }
}
