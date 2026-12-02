using ECommerce.Application.Messaging;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
namespace ECommerce.Api.Identity;
public sealed record CurrentUserQuery(Guid Id) : IQuery<UserResponse?>;
public sealed class CurrentUserHandler(UserManager<AppUser> users) : IRequestHandler<CurrentUserQuery, UserResponse?>
{
    public async Task<UserResponse?> Handle(CurrentUserQuery request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(request.Id.ToString());
        return user is null ? null : new(user.Id, user.Email!, user.FullName,
            (await users.GetRolesAsync(user)).ToArray());
    }
}
