using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

// Kimlik ve rol alanları formdan kabul edilmez.
public class KayitInputModel
{
    [Display(Name = "Ad"), Required(ErrorMessage = "Ad gereklidir.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
    [Display(Name = "Soyad"), Required(ErrorMessage = "Soyad gereklidir.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;
    [Display(Name = "Telefon"), Required(ErrorMessage = "Telefon gereklidir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;
    [Display(Name = "E-posta"), Required(ErrorMessage = "E-posta gereklidir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    public string Eposta { get; set; } = string.Empty;
    [Display(Name = "Parola"), Required(ErrorMessage = "Parola gereklidir.")]
    [StringLength(128, MinimumLength = 10,
        ErrorMessage = "Parola 10-128 karakter arasında olmalıdır.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = string.Empty;
    [Display(Name = "Parola tekrarı")]
    [Required(ErrorMessage = "Parolayı tekrar giriniz.")]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı olmalıdır.")]
    [DataType(DataType.Password)]
    public string ParolaTekrar { get; set; } = string.Empty;
}

public class GirisInputModel
{
    [Display(Name = "Kullanıcı adı veya e-posta")]
    [Required(ErrorMessage = "Kullanıcı adı veya e-posta gereklidir.")]
    [StringLength(256, ErrorMessage = "Kullanıcı adı en fazla 256 karakter olabilir.")]
    public string KullaniciAdi { get; set; } = string.Empty;
    [Display(Name = "Parola"), Required(ErrorMessage = "Parola gereklidir.")]
    [StringLength(128, ErrorMessage = "Parola en fazla 128 karakter olabilir.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = string.Empty;
    [Display(Name = "Beni hatırla")]
    [Required(ErrorMessage = "{0} alanı gereklidir.")]
    public bool BeniHatirla { get; set; }
    public string? ReturnUrl { get; set; }
}
