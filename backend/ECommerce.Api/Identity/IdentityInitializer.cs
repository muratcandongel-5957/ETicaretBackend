using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Api.Identity;
public static class IdentityInitializer
{
    public static async Task InitializeIdentityAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IdentityContext>().Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        if (!await roles.RoleExistsAsync("Admin"))
        {
            var result = await roles.CreateAsync(new IdentityRole<Guid>("Admin"));
            if (!result.Succeeded) throw new InvalidOperationException("Admin rolü oluşturulamadı.");
        }
        var email = app.Configuration["BootstrapAdmin:Email"];
        var password = app.Configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, FullName = "Yönetici" };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded) throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        }
        if (!await users.IsInRoleAsync(user, "Admin"))
        {
            var added = await users.AddToRoleAsync(user, "Admin");
            if (!added.Succeeded) throw new InvalidOperationException("Admin rolü atanamadı.");
        }
    }
}
