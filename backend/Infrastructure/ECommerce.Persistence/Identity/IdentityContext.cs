using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Persistence.Identity;
public sealed class IdentityContext(DbContextOptions<IdentityContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options);
