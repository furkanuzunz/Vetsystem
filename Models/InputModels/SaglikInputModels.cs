using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class KlinikHastaInputModel
{
    [Display(Name = "Evcil hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir hayvan seçiniz.")]
    [Required(ErrorMessage = "Bir hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir klinik seçiniz.")]
    [Required(ErrorMessage = "Bir klinik seçiniz.")]
    public int KlinikId { get; set; }
}

public class AsiKaydiInputModel : KlinikHastaInputModel, IValidatableObject
{
    [Display(Name = "Aşı adı"), Required(ErrorMessage = "Aşı adı gereklidir.")]
    [StringLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Uygulama tarihi"), DataType(DataType.Date)]
    [Required(ErrorMessage = "Uygulama tarihi gereklidir.")]
    public DateOnly? UygulamaTarihi { get; set; }

    [Display(Name = "Sonraki doz tarihi"), DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (UygulamaTarihi.HasValue && SonrakiDozTarihi < UygulamaTarihi)
            yield return new ValidationResult(
                "Sonraki doz tarihi uygulama tarihinden önce olamaz.",
                [nameof(SonrakiDozTarihi)]);
    }
}

public class MuayeneKaydiInputModel : KlinikHastaInputModel
{
    [Display(Name = "Veteriner hekim")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner seçiniz.")]
    [Required(ErrorMessage = "Bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Muayene tarihi"), DataType(DataType.Date)]
    [Required(ErrorMessage = "Muayene tarihi gereklidir.")]
    public DateOnly? MuayeneTarihi { get; set; }

    [Display(Name = "Şikâyet / başvuru nedeni")]
    [Required(ErrorMessage = "Başvuru nedeni gereklidir.")]
    [StringLength(1000, ErrorMessage = "Başvuru nedeni en fazla 1000 karakter olabilir.")]
    public string Sikayet { get; set; } = string.Empty;

    [Display(Name = "Klinik gözlem")]
    [StringLength(4000, ErrorMessage = "Gözlem en fazla 4000 karakter olabilir.")]
    public string? KlinikGozlem { get; set; }

    [Display(Name = "Tanı notu")]
    [StringLength(2000, ErrorMessage = "Tanı notu en fazla 2000 karakter olabilir.")]
    public string? TaniNotu { get; set; }

    [Display(Name = "Tedavi / öneri notu")]
    [StringLength(4000, ErrorMessage = "Öneri notu en fazla 4000 karakter olabilir.")]
    public string? TedaviOneriNotu { get; set; }
}
