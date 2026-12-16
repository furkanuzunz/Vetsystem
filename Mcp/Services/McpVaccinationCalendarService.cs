using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Mcp.Models;
using Vetsystem.Models.Api;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Mcp.Services;

public sealed class McpVaccinationCalendarService(IApiOkumaService okumalar,
    ApplicationDbContext db, IIstekKullanicisi actor, IKlinikTakvimi takvim)
{
    public async Task<McpAsiTakvimiDto?> GetirAsync(int? id, string? ad,
        int page, int pageSize, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(takvim.UtcSimdi,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")).DateTime);
        var animal = id.HasValue ? await okumalar.HayvanGetirAsync(id.Value, ct) : null;
        if (!id.HasValue)
        {
            var matches = await okumalar.HayvanlariListeleAsync(new HayvanSorgusu
            { Ad = ad, Page = 1, PageSize = 100 }, ct);
            if (matches.ToplamKayit == 0) return null;
            if (matches.ToplamKayit > 1)
                return new("SecimGerekli",
                    "Aynı adlı birden fazla yetkili hayvan var; evcilHayvanId ile seçiniz.",
                    null, null, matches.Kayitlar.Select(h =>
                        new McpHayvanAdayi(h.Id, h.Ad)).ToArray(),
                    matches.ToplamKayit, matches.ToplamKayit > matches.Kayitlar.Count,
                    null, null, today);
            animal = matches.Kayitlar.Single();
        }
        if (animal is null) return null;
        var records = await okumalar.AsilariListeleAsync(animal.Id,
            new SaglikSorgusu { Page = page, PageSize = pageSize }, ct);
        if (records is null) return null;
        // Yalnız kayıtlı gelecek doz; sayfada görünmeyen kayıtlar da aynı yetki
        // kapsamıyla SQL'de değerlendirilir. Klinik/tıbbi tahmin yapılmaz.
        var next = await new SaglikErisimi(db, actor).Asilar()
            .Where(a => a.EvcilHayvanId == animal.Id && a.SonrakiDozTarihi >= today)
            .OrderBy(a => a.SonrakiDozTarihi).ThenBy(a => a.Id)
            .Select(a => new AsiKaydiDto(a.Id, a.EvcilHayvanId, a.KlinikId,
                a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi, a.Aciklama))
            .FirstOrDefaultAsync(ct);
        return new("Bulundu", next is null
                ? "Kayıtlı gelecek doz tarihi bulunmuyor; tahmin yapılmadı."
                : "En yakın tarih, yalnız erişilebilen kayıtlı sonraki dozlardan alındı.",
            animal.Id, animal.Ad, [], 1, false, records, next, today);
    }
}
