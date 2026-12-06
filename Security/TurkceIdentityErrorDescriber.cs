using Microsoft.AspNetCore.Identity;

namespace Vetsystem.Security;

public sealed class TurkceIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Hata(string kod, string mesaj) =>
        new() { Code = kod, Description = mesaj };
    public override IdentityError DefaultError() =>
        Hata(nameof(DefaultError), "Hesap işlemi tamamlanamadı. Tekrar deneyiniz.");
    public override IdentityError ConcurrencyFailure() =>
        Hata(nameof(ConcurrencyFailure), "Hesap değişti. Sayfayı yenileyiniz.");
    public override IdentityError DuplicateEmail(string email) =>
        Hata(nameof(DuplicateEmail), "Bu e-posta ile kayıt yapılamadı.");
    public override IdentityError DuplicateUserName(string userName) =>
        Hata(nameof(DuplicateUserName), "Bu kullanıcı adı ile kayıt yapılamadı.");
    public override IdentityError InvalidEmail(string? email) =>
        Hata(nameof(InvalidEmail), "Geçerli bir e-posta giriniz.");
    public override IdentityError InvalidUserName(string? userName) =>
        Hata(nameof(InvalidUserName), "Geçerli bir kullanıcı adı giriniz.");
    public override IdentityError PasswordMismatch() =>
        Hata(nameof(PasswordMismatch), "Parola doğrulanamadı.");
    public override IdentityError PasswordTooShort(int length) =>
        Hata(nameof(PasswordTooShort), $"Parola en az {length} karakter olmalıdır.");
    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Hata(nameof(PasswordRequiresNonAlphanumeric), "Parola bir simge içermelidir.");
    public override IdentityError PasswordRequiresDigit() =>
        Hata(nameof(PasswordRequiresDigit), "Parola bir rakam içermelidir.");
    public override IdentityError PasswordRequiresLower() =>
        Hata(nameof(PasswordRequiresLower), "Parola küçük harf içermelidir.");
    public override IdentityError PasswordRequiresUpper() =>
        Hata(nameof(PasswordRequiresUpper), "Parola büyük harf içermelidir.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Hata(nameof(PasswordRequiresUniqueChars),
            $"Parola en az {uniqueChars} farklı karakter içermelidir.");
}
