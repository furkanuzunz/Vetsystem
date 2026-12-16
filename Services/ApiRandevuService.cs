using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Api;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

// Yazma ve boş saat hesabı aynı IRandevuService'te kalır; bu sınıf SQL okumasını sayfalar.
public sealed class ApiRandevuService(ApplicationDbContext db,
    IIstekKullanicisi kullanici, IRandevuService randevular, IKlinikTakvimi takvim)
    : IApiRandevuService
{
    private readonly RandevuErisimi erisim = new(db, kullanici);

    public async Task<SayfalanmisSonucDto<RandevuDto>> ListeleAsync(
        RandevuSorgusu sorgu, CancellationToken cancellationToken)
    {
        // Yetki kısıtı Count, OrderBy ve Skip/Take'ten önce SQL sorgusuna eklenir.
        var query = erisim.Randevular();
        if (sorgu.Tarih.HasValue)
            query = query.Where(r => r.RandevuTarihi == sorgu.Tarih);
        if (sorgu.BaslangicTarihi.HasValue)
            query = query.Where(r => r.RandevuTarihi >= sorgu.BaslangicTarihi);
        if (sorgu.BitisTarihi.HasValue)
            query = query.Where(r => r.RandevuTarihi <= sorgu.BitisTarihi);
        if (sorgu.HayvanId.HasValue)
            query = query.Where(r => r.EvcilHayvanId == sorgu.HayvanId);
        if (sorgu.VeterinerId.HasValue)
            query = query.Where(r => r.VeterinerId == sorgu.VeterinerId);
        if (sorgu.HizmetId.HasValue)
            query = query.Where(r => r.HizmetId == sorgu.HizmetId);
        if (sorgu.Durum.HasValue)
            query = query.Where(r => r.Durum == sorgu.Durum);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(r => r.RandevuTarihi)
            .ThenBy(r => r.BaslangicSaati).ThenBy(r => r.Id)
            .Skip(checked((sorgu.Page - 1) * sorgu.PageSize)).Take(sorgu.PageSize)
            .Select(r => new RandevuDto
            {
                Id = r.Id, KlinikId = r.KlinikId,
                KlinikAdi = r.KlinikHastaKaydi.Klinik.Ad,
                EvcilHayvanId = r.EvcilHayvanId,
                HayvanAdi = r.KlinikHastaKaydi.EvcilHayvan.Ad,
                VeterinerId = r.VeterinerId,
                VeterinerAdi = r.Veteriner.Ad + " " + r.Veteriner.Soyad,
                HizmetId = r.HizmetId, HizmetAdi = r.Hizmet.Ad,
                RandevuTarihi = r.RandevuTarihi,
                BaslangicSaati = r.BaslangicSaati, BitisSaati = r.BitisSaati,
                HizmetSuresiDakika = r.HizmetSuresiDakika,
                HizmetUcreti = r.HizmetUcreti, Durum = r.Durum,
                OlusturulmaZamani = r.OlusturulmaZamani, Aciklama = r.Aciklama,
                OnayRedZamani = r.OnayRedZamani, IslemNotu = r.IslemNotu,
                MuayeneKaydiId = r.MuayeneKaydi == null ? null : r.MuayeneKaydi.Id
            }).ToListAsync(cancellationToken);
        return new(rows, sorgu.Page, sorgu.PageSize, count);
    }

    public async Task<RandevuDto?> GetirAsync(int id, CancellationToken cancellationToken)
    {
        var item = await randevular.GetirAsync(id, cancellationToken);
        return item is null ? null : new RandevuDto
        {
            Id = item.Id, KlinikId = item.KlinikId, KlinikAdi = item.KlinikAdi,
            EvcilHayvanId = item.EvcilHayvanId, HayvanAdi = item.HayvanAdi,
            VeterinerId = item.VeterinerId, VeterinerAdi = item.VeterinerAdi,
            HizmetId = item.HizmetId, HizmetAdi = item.HizmetAdi,
            RandevuTarihi = item.RandevuTarihi, BaslangicSaati = item.BaslangicSaati,
            BitisSaati = item.BitisSaati, HizmetSuresiDakika = item.HizmetSuresiDakika,
            HizmetUcreti = item.HizmetUcreti, Durum = item.Durum,
            OlusturulmaZamani = item.OlusturulmaZamani, Aciklama = item.Aciklama,
            OnayRedZamani = item.OnayRedZamani, IslemNotu = item.IslemNotu,
            MuayeneKaydiId = item.MuayeneKaydiId
        };
    }

    public async Task<(RandevuMusaitlikDto? Veri, KayitSonucu? Hata)> UygunSaatlerAsync(
        UygunSaatSorgusu sorgu, CancellationToken cancellationToken)
    {
        var errors = SaglikErisimi.Dogrula(sorgu);
        if (errors.Count != 0) return (null, KayitSonucu.Gecersiz(errors));
        if (!erisim.RolVar) return (null, KayitSonucu.Yok());
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(takvim.UtcSimdi,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")).DateTime);
        if (sorgu.Tarih!.Value < today)
            return (null, KayitSonucu.Hata("Randevu tarihi geçmişte olamaz.", "Tarih"));
        if (!await KapsamIzinliAsync(sorgu.EvcilHayvanId, sorgu.HizmetId,
                sorgu.VeterinerId, cancellationToken))
            return (null, KayitSonucu.Yok());
        var result = await randevular.UygunSaatlerAsync(sorgu.EvcilHayvanId,
            sorgu.HizmetId, sorgu.VeterinerId, sorgu.Tarih.Value, cancellationToken);
        return (new(result.Tarih,
            result.CalismaAraliklari.Select(a =>
                new CalismaAraligiDto(a.BaslangicSaati, a.BitisSaati)).ToList(),
            result.BaslangicSaatleri, result.Mesaj), null);
    }

    public async Task<KayitSonucu> OlusturAsync(RandevuOlusturDto input,
        CancellationToken cancellationToken)
    {
        var errors = SaglikErisimi.Dogrula(input);
        if (errors.Count != 0) return KayitSonucu.Gecersiz(errors);
        // Bilinmeyen ve yetki dışındaki seçimler aynı yanıtı üretir.
        if (!await KapsamIzinliAsync(input.EvcilHayvanId, input.HizmetId,
                input.VeterinerId, cancellationToken))
            return KayitSonucu.Yok();
        // Asıl servis, transaction içinde yetkiyi ve uygunluğu yeniden doğrular.
        return await randevular.OlusturAsync(new RandevuInputModel
        {
            EvcilHayvanId = input.EvcilHayvanId, HizmetId = input.HizmetId,
            VeterinerId = input.VeterinerId, RandevuTarihi = input.RandevuTarihi,
            BaslangicSaati = input.BaslangicSaati, Aciklama = input.Aciklama
        }, cancellationToken);
    }

    private Task<bool> KapsamIzinliAsync(int hayvanId, int hizmetId,
        int veterinerId, CancellationToken cancellationToken)
    {
        if (!erisim.RolVar) return Task.FromResult(false);
        var patients = erisim.Hastalar();
        var vets = erisim.Hekimler();
        // Tek SQL sorgusu yalnız ilişki kapsamını denetler; saat hesabı yapmaz.
        return db.Hizmetler.AsNoTracking().AnyAsync(h => h.Id == hizmetId &&
            patients.Any(p => p.EvcilHayvanId == hayvanId && p.KlinikId == h.KlinikId) &&
            vets.Any(v => v.Id == veterinerId && v.KlinikId == h.KlinikId),
            cancellationToken);
    }
}
