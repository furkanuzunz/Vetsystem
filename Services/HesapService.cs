using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.Identity;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public class HesapService(ApplicationDbContext context,
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    IIstekKullanicisi istek, LocalDemoAccess demoAccess,
    IConfiguration configuration) : IHesapService
{
    public async Task<IdentityResult> KayitAsync(KayitInputModel input,
        CancellationToken cancellationToken)
    {
        var hatalar = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input),
                hatalar, validateAllProperties: true))
            return IdentityResult.Failed(hatalar.Select(h => new IdentityError
            {
                Code = "InputValidation",
                Description = h.ErrorMessage ?? "Bilgilerinizi kontrol ediniz."
            }).ToArray());

        ApplicationUser user;
        try
        {
            // Identity ve sahip kaydı aynı scoped DbContext/transaction'ı kullanır.
            await using var transaction =
                await context.Database.BeginTransactionAsync(cancellationToken);
            user = new ApplicationUser
            {
                UserName = input.Eposta.Trim(), Email = input.Eposta.Trim(),
                PhoneNumber = input.Telefon.Trim(), GelistirmeDemoHesabi = false
            };
            var sonuc = await users.CreateAsync(user, input.Parola);
            if (!sonuc.Succeeded)
            {
                context.ChangeTracker.Clear();
                return TurkceHatalar(sonuc);
            }
            // Rol, formdaki herhangi bir değerden alınmaz.
            sonuc = await users.AddToRoleAsync(user, Roller.Uye);
            if (!sonuc.Succeeded)
            {
                context.ChangeTracker.Clear();
                return TurkceHatalar(sonuc);
            }
            // E-posta eşleşmesine bakarak eski bir klinik kaydı sahiplenilmez.
            context.HayvanSahipleri.Add(new HayvanSahibi
            {
                Ad = input.Ad.Trim(), Soyad = input.Soyad.Trim(),
                Telefon = input.Telefon.Trim(), Eposta = input.Eposta.Trim(),
                ApplicationUserId = user.Id
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException
            { SqliteErrorCode: 19 or 5 or 6 })
        {
            context.ChangeTracker.Clear();
            return KayitHatasi();
        }
        catch (SqliteException e) when (e.SqliteErrorCode is 5 or 6)
        {
            context.ChangeTracker.Clear();
            return KayitHatasi();
        }

        // Başarı cookie'si ancak kullanıcı/rol/sahip birlikte kalıcı olduktan sonra.
        await signIn.SignInAsync(user, isPersistent: false);
        return IdentityResult.Success;
    }

    public async Task<SignInResult> GirisAsync(GirisInputModel input,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Validator.TryValidateObject(input, new ValidationContext(input),
                new List<ValidationResult>(), validateAllProperties: true))
            return SignInResult.Failed;
        var user = await users.FindByNameAsync(input.KullaniciAdi.Trim());
        // Mevcut yerel demo kaydını/kimliğini değiştirmeden ödev e-posta biçimi.
        // Normal hesaplar ve Production bu takma ad yolunu kullanmaz.
        if (user is null && demoAccess.DemoIcinYerelOrtam &&
            configuration.GetValue<bool>("DemoAdmin:Enabled") &&
            configuration["DemoAdmin:StudentNumber"] is { Length: > 0 } number &&
            string.Equals(input.KullaniciAdi.Trim(), number + "@sakarya.edu.tr",
                StringComparison.OrdinalIgnoreCase))
        {
            var candidate = await users.FindByNameAsync(number);
            if (candidate is { GelistirmeDemoHesabi: true } &&
                await users.IsInRoleAsync(candidate, Roller.Admin)) user = candidate;
        }
        if (user is null || !demoAccess.IzinliMi(user))
            return SignInResult.Failed;
        return await signIn.PasswordSignInAsync(user, input.Parola,
            input.BeniHatirla, lockoutOnFailure: true);
    }

    public Task CikisAsync() => signIn.SignOutAsync();

    public async Task<HesapProfilViewModel?> ProfilGetirAsync(
        CancellationToken cancellationToken)
    {
        if (!istek.KimligiDogrulanmis || istek.KullaniciId is not { } userId)
            return null;
        var user = await users.FindByIdAsync(userId);
        if (user is null || !demoAccess.IzinliMi(user)) return null;
        var roller = await users.GetRolesAsync(user);
        var sahipId = await context.HayvanSahipleri.AsNoTracking()
            .Where(s => s.ApplicationUserId == userId)
            .Select(s => (int?)s.Id).SingleOrDefaultAsync(cancellationToken);
        var veterinerId = await context.Veterinerler.AsNoTracking()
            .Where(v => v.ApplicationUserId == userId)
            .Select(v => (int?)v.Id).SingleOrDefaultAsync(cancellationToken);
        return new HesapProfilViewModel(user.UserName ?? "Hesabım", user.Email,
            user.PhoneNumber, roller.ToList(), sahipId, veterinerId);
    }

    private static IdentityResult KayitHatasi() => IdentityResult.Failed(
        new IdentityError { Code = "RegistrationFailed", Description =
            "Kayıt tamamlanamadı. Bilgilerinizi kontrol edip tekrar deneyiniz." });

    private static IdentityResult TurkceHatalar(IdentityResult sonuc) =>
        IdentityResult.Failed(sonuc.Errors.Select(h => new IdentityError
        {
            Code = h.Code,
            Description = h.Code switch
            {
                "PasswordTooShort" => "Parola en az 10 karakter olmalıdır.",
                "PasswordRequiresDigit" => "Parola en az bir rakam içermelidir.",
                "PasswordRequiresLower" => "Parola en az bir küçük harf içermelidir.",
                "PasswordRequiresUpper" => "Parola en az bir büyük harf içermelidir.",
                "PasswordRequiresNonAlphanumeric" => "Parola en az bir sembol içermelidir.",
                "PasswordRequiresUniqueChars" =>
                    "Parola en az dört farklı karakter içermelidir.",
                "DuplicateUserName" or "DuplicateEmail" =>
                    "Bu e-posta ile yeni hesap oluşturulamıyor. Giriş ekranını deneyiniz.",
                "InvalidEmail" or "InvalidUserName" =>
                    "Geçerli bir e-posta adresi giriniz.",
                _ => "Kayıt tamamlanamadı. Bilgilerinizi kontrol ediniz."
            }
        }).ToArray());
}
