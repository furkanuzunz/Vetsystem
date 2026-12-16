using System.Security.Cryptography;
using System.Text.Json;
using Vetsystem.Models.Entities;

namespace Vetsystem.Services;

// Yetki sağlamaz; eski bir formun yeni kaydın üstüne yazmasını engeller.
internal static class RandevuSurumu
{
    internal static string Hesapla(Randevu r, int? muayeneId) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            r.Id, r.KlinikId, r.EvcilHayvanId, r.HizmetId, r.VeterinerId,
            r.RandevuTarihi, r.BaslangicSaati, r.BitisSaati,
            r.HizmetSuresiDakika, r.HizmetUcreti, r.Durum, r.Aciklama,
            r.OlusturanKullaniciId, r.OlusturulmaZamani,
            r.OnayRedKullaniciId, r.OnayRedZamani,
            r.SonIslemKullaniciId, r.SonIslemZamani, r.IslemNotu, muayeneId
        })));
}
