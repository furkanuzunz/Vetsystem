using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Identity;

namespace Vetsystem.Security;

public static class IdentityBootstrapper
{
    public static async Task InitializeAsync(IServiceProvider services,
        IHostEnvironment environment, IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in Roller.TumRoller)
        {
            if (await roles.RoleExistsAsync(name)) continue;
            var result = await roles.CreateAsync(new IdentityRole(name));
            if (!result.Succeeded && !await roles.RoleExistsAsync(name))
                throw new InvalidOperationException("Uygulama rolleri hazırlanamadı.");
        }
        // Genel parola kuralları değişmez; yerel demo açıkça etkinleştirilmelidir.
        if (!environment.IsDevelopment() ||
            !configuration.GetValue<bool>("DemoAdmin:Enabled")) return;
        var number = configuration["DemoAdmin:StudentNumber"];
        var password = configuration["DemoAdmin:Password"];
        if (string.IsNullOrWhiteSpace(number) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException(
                "Demo hesap için yerel gizli ayarlar tamamlanmalıdır.");
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await users.FindByNameAsync(number);
        if (existing is not null)
        {
            if (!existing.GelistirmeDemoHesabi ||
                !await users.IsInRoleAsync(existing, Roller.Admin))
                throw new InvalidOperationException(
                    "Demo adı mevcut bir hesapla çakışıyor; hesap değiştirilmedi.");
            return;
        }
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser
        {
            UserName = number, Email = number + "@demo.invalid",
            GelistirmeDemoHesabi = true,
            LockoutEnabled = true
        };
        var create = await users.CreateAsync(user);
        if (!create.Succeeded)
            throw new InvalidOperationException("Yerel demo hesabı oluşturulamadı.");
        // Kısa demo parolası yalnız bu kapalı başlangıç yolunda hash'lenir.
        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        var update = await users.UpdateAsync(user);
        var role = await users.AddToRoleAsync(user, Roller.Admin);
        if (!update.Succeeded || !role.Succeeded)
            throw new InvalidOperationException("Yerel demo hesabı tamamlanamadı.");
        await transaction.CommitAsync(cancellationToken);
    }
}
