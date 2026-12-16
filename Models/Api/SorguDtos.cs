using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Api;

public class SayfalamaSorgusu : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Sayfa en az 1 olmalıdır.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır.")]
    public int PageSize { get; set; } = 20;

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Page > 0 && PageSize > 0 && (long)(Page - 1) * PageSize > int.MaxValue)
            yield return new ValidationResult("İstenen sayfa aralığı çok büyük.",
                [nameof(Page)]);
    }
}

public class TarihAraligiSorgusu : SayfalamaSorgusu
{
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly? BitisTarihi { get; set; }

    public override IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in base.Validate(context)) yield return error;
        if (BaslangicTarihi == default(DateOnly) || BitisTarihi == default(DateOnly))
            yield return new ValidationResult("Geçerli bir tarih giriniz.",
                [nameof(BaslangicTarihi), nameof(BitisTarihi)]);
        if (BaslangicTarihi.HasValue && BitisTarihi.HasValue &&
            BaslangicTarihi > BitisTarihi)
            yield return new ValidationResult(
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.",
                [nameof(BaslangicTarihi), nameof(BitisTarihi)]);
    }
}

public sealed class VeterinerSorgusu : SayfalamaSorgusu
{
    [StringLength(160)]
    public string? Arama { get; set; }
    [Range(1, int.MaxValue)]
    public int? UzmanlikId { get; set; }
    [Range(1, int.MaxValue)]
    public int? HizmetId { get; set; }
    public bool? Aktif { get; set; }
}

public sealed class HayvanSorgusu : SayfalamaSorgusu
{
    // MCP'de ada göre seçim, türü de arayan serbest aramadan ayrı ve tam eşleşir.
    [StringLength(100)]
    public string? Ad { get; set; }
    [StringLength(160)]
    public string? Arama { get; set; }
    [StringLength(50)]
    public string? Tur { get; set; }
}

public class SaglikSorgusu : TarihAraligiSorgusu
{
    public bool EskiTarihten { get; set; }
}

public sealed class MuayeneSorgusu : SaglikSorgusu
{
    [Range(1, int.MaxValue)]
    public int? VeterinerId { get; set; }
}

public sealed class RaporSorgusu : TarihAraligiSorgusu
{
    [Range(1, int.MaxValue)]
    public int? VeterinerId { get; set; }
    [Range(1, int.MaxValue)]
    public int? HizmetId { get; set; }
}

public sealed class VeterinerMusaitlikSorgusu : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue)]
    public int HizmetId { get; set; }
    [Required]
    public DateOnly? Tarih { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Tarih == default(DateOnly))
            yield return new ValidationResult("Geçerli bir tarih giriniz.",
                [nameof(Tarih)]);
    }
}
