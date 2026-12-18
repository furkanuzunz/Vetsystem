using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class RandevuInputModel
{
    [Display(Name = "Evcil hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir hayvan seçiniz.")]
    [Required(ErrorMessage = "Bir hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir hizmet seçiniz.")]
    [Required(ErrorMessage = "Bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Display(Name = "Veteriner hekim")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner seçiniz.")]
    [Required(ErrorMessage = "Bir veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Randevu tarihi"), DataType(DataType.Date)]
    [Required(ErrorMessage = "Randevu tarihi gereklidir.")]
    public DateOnly? RandevuTarihi { get; set; }

    [Display(Name = "Başlangıç saati"), DataType(DataType.Time)]
    [Required(ErrorMessage = "Uygun bir başlangıç saati seçiniz.")]
    public TimeOnly? BaslangicSaati { get; set; }

    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }
}

public class RandevuIslemInputModel
{
    [Display(Name = "İşlem notu (isteğe bağlı)")]
    [StringLength(1000, ErrorMessage = "İşlem notu en fazla 1000 karakter olabilir.")]
    public string? IslemNotu { get; set; }
}

public class RandevuMuayeneInputModel
{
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
