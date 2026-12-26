using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Common;
using NossoSabor.Domain.Common;
using NossoSabor.Domain.Users;

namespace NossoSabor.Application.Accounts;

/// <summary>Cada pessoa edita o próprio perfil.</summary>
public sealed class ProfileService(
    IUserRepository users,
    ICurrentUser currentUser,
    IImageStorage imageStorage,
    ISitePublisher sitePublisher,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<UserDto>> UpdateMineAsync(ProfileDetails details, CancellationToken cancellationToken = default)
    {
        var user = currentUser.Id is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
        if (user is null) return AuthErrors.NotAuthenticated;

        // Trocar a foto apaga a anterior. Uma conta comum poderia informar a foto de outra pessoa só para apagá-la.
        var previousAvatar = user.AvatarUrl;
        if (user.Role == UserRole.Member && !string.IsNullOrWhiteSpace(details.AvatarUrl) && details.AvatarUrl != previousAvatar)
            return AccountErrors.PhotoNotAllowed;

        user.UpdateProfile(details);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (previousAvatar is not null && previousAvatar != user.AvatarUrl)
            await imageStorage.DeleteAsync(previousAvatar, CancellationToken.None);
        // Só o perfil dos autores aparece no site.
        if (user.Role is UserRole.Admin or UserRole.SuperAdmin)
            await sitePublisher.RequestRebuildAsync();

        return UserDto.From(user);
    }
}
