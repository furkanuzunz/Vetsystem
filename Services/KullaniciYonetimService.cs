using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Identity;
using Vetsystem.Security;

namespace Vetsystem.Services;

public sealed class KullaniciYonetimService(ApplicationDbContext db,
    UserManager<ApplicationUser> users, IIstekKullanicisi actor)
    : IKullaniciYonetimService
{
    public async Task<IReadOnlyList<KullaniciSatiri>> ListeleAsync(CancellationToken ct)
    {
        if (!actor.RolundeMi(Roller.Admin)) return [];
        var accounts = await users.Users.AsNoTracking().OrderBy(u => u.UserName)
            .ToListAsync(ct);
        var result = new List<KullaniciSatiri>();
        foreach (var user in accounts)
            result.Add(new(user.Id, user.UserName ?? "", user.Email,
                string.Join(", ", await users.GetRolesAsync(user))));
        return result;
    }

    public async Task<KullaniciYetkiFormViewModel?> GetirAsync(string id,
        CancellationToken ct)
    {
        if (!actor.RolundeMi(Roller.Admin) || string.IsNullOrWhiteSpace(id)) return null;
        var user = await users.FindByIdAsync(id);
        if (user is null) return null;
        var roles = await users.GetRolesAsync(user);
        return new KullaniciYetkiFormViewModel
        {
            KullaniciAdi = user.UserName ?? "", Rol = roles.FirstOrDefault() ?? Roller.Uye,
            HayvanSahibiId = await db.HayvanSahipleri.AsNoTracking()
                .Where(s => s.ApplicationUserId == id).Select(s => (int?)s.Id)
                .SingleOrDefaultAsync(ct),
            VeterinerId = await db.Veterinerler.AsNoTracking()
                .Where(v => v.ApplicationUserId == id).Select(v => (int?)v.Id)
                .SingleOrDefaultAsync(ct),
            Sahipler = await db.HayvanSahipleri.AsNoTracking()
                .Where(s => s.ApplicationUserId == null || s.ApplicationUserId == id)
                .OrderBy(s => s.Ad).Select(s => new HesapBagSecenegi(
                    s.Id, s.Ad + " " + s.Soyad)).ToListAsync(ct),
            Hekimler = await db.Veterinerler.AsNoTracking()
                .Where(v => v.ApplicationUserId == null || v.ApplicationUserId == id)
                .OrderBy(v => v.Ad).Select(v => new HesapBagSecenegi(
                    v.Id, v.Ad + " " + v.Soyad)).ToListAsync(ct)
        };
    }

    public async Task<KayitSonucu> KaydetAsync(string id,
        KullaniciYetkiInputModel input, CancellationToken ct)
    {
        if (!actor.RolundeMi(Roller.Admin) || string.IsNullOrWhiteSpace(id))
            return KayitSonucu.Yok();
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), errors, true);
        if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var user = await users.FindByIdAsync(id);
            if (user is null) return KayitSonucu.Yok();
            if (user.GelistirmeDemoHesabi)
                return KayitSonucu.Hata("Yerel demo hesabının rolü ve bağları değiştirilmez.");
            var roles = await users.GetRolesAsync(user);
            if (roles.Contains(Roller.Admin) && input.Rol != Roller.Admin &&
                (actor.KullaniciId == id ||
                 (await users.GetUsersInRoleAsync(Roller.Admin)).Count <= 1))
                return KayitSonucu.Hata(
                    "Kendi Admin yetkinizi veya son Admin yetkisini kaldıramazsınız.");
            var owner = input.HayvanSahibiId.HasValue
                ? await db.HayvanSahipleri.SingleOrDefaultAsync(
                    s => s.Id == input.HayvanSahibiId.Value, ct) : null;
            var vet = input.VeterinerId.HasValue
                ? await db.Veterinerler.SingleOrDefaultAsync(
                    v => v.Id == input.VeterinerId.Value, ct) : null;
            if (input.HayvanSahibiId.HasValue && owner is null ||
                input.VeterinerId.HasValue && vet is null)
                return KayitSonucu.Hata("Seçilen profil bulunamadı.");
            if (owner?.ApplicationUserId is { } ownerUser && ownerUser != id ||
                vet?.ApplicationUserId is { } vetUser && vetUser != id)
                return KayitSonucu.Hata(
                    "Profil başka hesaba bağlı. Önce yetkili olarak o bağı kaldırınız.");
            var previousOwner = await db.HayvanSahipleri.SingleOrDefaultAsync(
                s => s.ApplicationUserId == id, ct);
            var previousVet = await db.Veterinerler.SingleOrDefaultAsync(
                v => v.ApplicationUserId == id, ct);
            // Önce eski bağları boşaltırız; benzersizlik her adımda korunur.
            if (previousOwner is not null) previousOwner.ApplicationUserId = null;
            if (previousVet is not null) previousVet.ApplicationUserId = null;
            await db.SaveChangesAsync(ct);
            if (owner is not null) owner.ApplicationUserId = id;
            if (vet is not null) vet.ApplicationUserId = id;
            await db.SaveChangesAsync(ct);
            var removed = roles.Where(r => r != input.Rol).ToList();
            if (removed.Count > 0 &&
                !(await users.RemoveFromRolesAsync(user, removed)).Succeeded)
                return Basarisiz();
            if (!roles.Contains(input.Rol) &&
                !(await users.AddToRoleAsync(user, input.Rol)).Succeeded)
                return Basarisiz();
            if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
                return Basarisiz();
            await tx.CommitAsync(ct);
            return KayitSonucu.Tamam();
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException
            { SqliteErrorCode: 19 or 5 or 6 })
        { return Basarisiz(); }
        catch (SqliteException e) when (e.SqliteErrorCode is 5 or 6)
        { return Basarisiz(); }
    }

    private KayitSonucu Basarisiz()
    {
        db.ChangeTracker.Clear();
        return KayitSonucu.Hata(
            "Hesap değişikliği tamamlanamadı. Sayfayı yenileyip tekrar deneyiniz.");
    }
}
