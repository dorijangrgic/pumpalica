using Pumpalica.Application.Abstractions;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Users;

public interface IUserService
{
    Task<Result<UserProfileResponse>> GetProfileAsync(int userId, CancellationToken cancellationToken);
    Task<Result<UserProfileResponse>> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken);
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
        user.Nickname = request.Nickname?.Trim() ?? user.Nickname;
        user.TimeZone = request.TimeZone ?? user.TimeZone;
        user.ReminderTime = request.ReminderTime ?? user.ReminderTime;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(user);
    }

    private static UserProfileResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.Nickname, user.EmailConfirmed, user.TimeZone, user.ReminderTime);
}
