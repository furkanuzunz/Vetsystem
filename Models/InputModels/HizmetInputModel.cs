using System.ComponentModel.DataAnnotations;
using Vetsystem.Models.Validation;

namespace Vetsystem.Models.InputModels;

public class HizmetInputModel
{
    [Display(Name = "Hizmet adı"), Required(ErrorMessage = "Hizmet adı gereklidir.")]
    [StringLength(120, ErrorMessage = "Ad en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }
    [Display(Name = "Süre (dakika)")]
    [Required(ErrorMessage = "Süre gereklidir.")]
    [Range(1, 1440, ErrorMessage = "Süre 1–1440 dakika arasında olmalıdır.")]
    public int? SureDakika { get; set; }
    [Display(Name = "Ücret (TL)"), Required(ErrorMessage = "Ücret gereklidir.")]
    [Range(typeof(decimal), "0", "1000000",
        ErrorMessage = "Ücret 0–1.000.000 TL arasında olmalıdır.")]
    [KurusHassasiyeti]
    public decimal? Ucret { get; set; }
    [Display(Name = "Aktif")]
    [Required(ErrorMessage = "{0} alanı gereklidir.")]
    public bool Aktif { get; set; } = true;
    [Range(1, int.MaxValue, ErrorMessage = "Önce klinik bilgilerini kaydedin.")]
    [Required(ErrorMessage = "Önce klinik bilgilerini kaydedin.")]
    public int KlinikId { get; set; }
}
