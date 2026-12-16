using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Vetsystem.Models.Entities;

namespace Vetsystem.Models.Api;

// Tarih/saatler Europe/Istanbul takvimidir; ücret decimal TL, audit zamanı UTC'dir.
public sealed record RandevuDto
{
    public int Id { get; init; }
    public int KlinikId { get; init; }
    public string KlinikAdi { get; init; } = string.Empty;
    public int EvcilHayvanId { get; init; }
    public string HayvanAdi { get; init; } = string.Empty;
    public int VeterinerId { get; init; }
    public string VeterinerAdi { get; init; } = string.Empty;
    public int HizmetId { get; init; }
    public string HizmetAdi { get; init; } = string.Empty;
    public DateOnly RandevuTarihi { get; init; }
    public TimeOnly BaslangicSaati { get; init; }
    public TimeOnly BitisSaati { get; init; }
    public int HizmetSuresiDakika { get; init; }
    public decimal HizmetUcreti { get; init; }
    public RandevuDurumu Durum { get; init; }
    public DateTimeOffset OlusturulmaZamani { get; init; }
    public string? Aciklama { get; init; }
    public DateTimeOffset? OnayRedZamani { get; init; }
    public string? IslemNotu { get; init; }
    public int? MuayeneKaydiId { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RandevuOlusturDto
{
    [Range(1, int.MaxValue)]
    public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue)]
    public int HizmetId { get; set; }
    [Range(1, int.MaxValue)]
    public int VeterinerId { get; set; }
    [Required]
    public DateOnly? RandevuTarihi { get; set; }
    [Required]
    public TimeOnly? BaslangicSaati { get; set; }
    [StringLength(2000)]
    public string? Aciklama { get; set; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RandevuIslemDto
{
    [StringLength(1000)]
    public string? IslemNotu { get; set; }
}

public sealed class RandevuSorgusu : SayfalamaSorgusu
{
    public DateOnly? Tarih { get; set; }
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly? BitisTarihi { get; set; }
    [Range(1, int.MaxValue)]
    public int? HayvanId { get; set; }
    [Range(1, int.MaxValue)]
    public int? VeterinerId { get; set; }
    [Range(1, int.MaxValue)]
    public int? HizmetId { get; set; }
    [EnumDataType(typeof(RandevuDurumu))]
    public RandevuDurumu? Durum { get; set; }

    public override IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in base.Validate(context)) yield return error;
        if (BaslangicTarihi.HasValue && BitisTarihi.HasValue &&
            BaslangicTarihi > BitisTarihi)
            yield return new ValidationResult(
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.",
                [nameof(BaslangicTarihi), nameof(BitisTarihi)]);
        if (Tarih == default(DateOnly) || BaslangicTarihi == default(DateOnly) ||
            BitisTarihi == default(DateOnly))
            yield return new ValidationResult("Geçerli bir tarih giriniz.",
                [nameof(Tarih), nameof(BaslangicTarihi), nameof(BitisTarihi)]);
    }
}

public sealed class UygunSaatSorgusu : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue)]
    public int HizmetId { get; set; }
    [Range(1, int.MaxValue)]
    public int VeterinerId { get; set; }
    [Required]
    public DateOnly? Tarih { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Tarih == default(DateOnly))
            yield return new ValidationResult("Geçerli bir tarih giriniz.", [nameof(Tarih)]);
    }
}

public sealed record CalismaAraligiDto(TimeOnly BaslangicSaati, TimeOnly BitisSaati);
public sealed record RandevuMusaitlikDto(DateOnly Tarih,
    IReadOnlyList<CalismaAraligiDto> CalismaAraliklari,
    IReadOnlyList<TimeOnly> BaslangicSaatleri, string? Mesaj);
