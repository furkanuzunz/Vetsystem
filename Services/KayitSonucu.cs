using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Services;

public record KayitSonucu(
    int? Id, bool Bulunamadi, IReadOnlyList<ValidationResult> Hatalar)
{
    public bool Basarili => !Bulunamadi && Hatalar.Count == 0;

    public static KayitSonucu Tamam(int id) => new(id, false, []);
    public static KayitSonucu Tamam() => new(null, false, []);
    public static KayitSonucu Yok() => new(null, true, []);
    public static KayitSonucu Gecersiz(
        IReadOnlyList<ValidationResult> hatalar) => new(null, false, hatalar);

    public static KayitSonucu Hata(string mesaj, string alan = "") =>
        Gecersiz([new ValidationResult(mesaj, [alan])]);
}
