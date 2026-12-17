using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Users.Lookup;
using Pumpalica.Api.Features.Users.Shared;
using Pumpalica.Api.Features.Users.UpdateProfile;

namespace Pumpalica.Api.Features.Users;

public interface IUserService
{
    Task<Result<UserProfileResponse>> GetProfileAsync(CancellationToken cancellationToken);
    Task<Result<UserProfileResponse>> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken);
    Task<Result<UserLookupResponse>> LookupAsync(string username, CancellationToken cancellationToken);
}
