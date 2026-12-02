using Microsoft.AspNetCore.Identity;
namespace ECommerce.Persistence.Identity;
public sealed class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
}
