namespace Vetsystem.Models;

public record HesapProfilViewModel(string KullaniciAdi, string? Eposta,
    string? Telefon, IReadOnlyList<string> Roller,
    int? HayvanSahibiId, int? VeterinerId);
