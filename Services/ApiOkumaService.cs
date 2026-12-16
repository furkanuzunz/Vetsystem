using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Api;
using Vetsystem.Models.Entities;
using Vetsystem.Security;

namespace Vetsystem.Services;

// MVC ile aynı nesne erişim sorgularını kullanır; sayım bile bu kapsamdan sonra yapılır.
public sealed class ApiOkumaService(ApplicationDbContext db,
    IIstekKullanicisi kullanici) : IApiOkumaService
{
    private readonly SaglikErisimi saglik = new(db, kullanici);
    private readonly RandevuErisimi randevu = new(db, kullanici);

    public async Task<SayfalanmisSonucDto<VeterinerDto>> VeterinerleriListeleAsync(
        VeterinerSorgusu sorgu, CancellationToken cancellationToken)
    {
        var query = IzinliVeterinerler();
        if (!string.IsNullOrWhiteSpace(sorgu.Arama))
        {
            var arama = sorgu.Arama.Trim();
            query = query.Where(v => (v.Ad + " " + v.Soyad).Contains(arama));
        }
        if (sorgu.UzmanlikId.HasValue)
            query = query.Where(v => v.Uzmanliklar.Any(u =>
                u.UzmanlikId == sorgu.UzmanlikId));
        if (sorgu.HizmetId.HasValue)
            query = query.Where(v => v.Hizmetler.Any(h => h.HizmetId == sorgu.HizmetId));
        if (sorgu.Aktif.HasValue)
            query = query.Where(v => v.Aktif == sorgu.Aktif);
        // Her sayfa için sabit sayıda sorgu; her hekim için ayrı sorgu açılmaz.
        return await SayfalaAsync(query.AsSplitQuery().OrderBy(v => v.Ad)
            .ThenBy(v => v.Soyad).ThenBy(v => v.Id), sorgu,
            VeterinerProjeksiyonu, cancellationToken);
    }

    public Task<VeterinerDto?> VeterinerGetirAsync(int id,
        CancellationToken cancellationToken) => IzinliVeterinerler().AsSplitQuery()
        .Where(v => v.Id == id).Select(VeterinerProjeksiyonu)
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<SayfalanmisSonucDto<EvcilHayvanDto>> HayvanlariListeleAsync(
        HayvanSorgusu sorgu, CancellationToken cancellationToken)
    {
        var query = IzinliHayvanlar();
        if (!string.IsNullOrWhiteSpace(sorgu.Ad))
        {
            var ad = sorgu.Ad.Trim();
            query = query.Where(h => h.Ad == ad);
        }
        if (!string.IsNullOrWhiteSpace(sorgu.Arama))
        {
            var arama = sorgu.Arama.Trim();
            query = query.Where(h => h.Ad.Contains(arama) || h.Tur.Contains(arama));
        }
        if (!string.IsNullOrWhiteSpace(sorgu.Tur))
        {
            var tur = sorgu.Tur.Trim();
            query = query.Where(h => h.Tur == tur);
        }
        return await SayfalaAsync(query.OrderBy(h => h.Ad).ThenBy(h => h.Id),
            sorgu, HayvanProjeksiyonu, cancellationToken);
    }

    public Task<EvcilHayvanDto?> HayvanGetirAsync(int id,
        CancellationToken cancellationToken) => IzinliHayvanlar()
        .Where(h => h.Id == id).Select(HayvanProjeksiyonu)
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<SayfalanmisSonucDto<AsiKaydiDto>?> AsilariListeleAsync(
        int hayvanId, SaglikSorgusu sorgu, CancellationToken cancellationToken)
    {
        if (!await IzinliHayvanlar().AnyAsync(h => h.Id == hayvanId, cancellationToken))
            return null;
        var query = saglik.Asilar().Where(a => a.EvcilHayvanId == hayvanId);
        if (sorgu.BaslangicTarihi.HasValue)
            query = query.Where(a => a.UygulamaTarihi >= sorgu.BaslangicTarihi);
        if (sorgu.BitisTarihi.HasValue)
            query = query.Where(a => a.UygulamaTarihi <= sorgu.BitisTarihi);
        var sirali = sorgu.EskiTarihten
            ? query.OrderBy(a => a.UygulamaTarihi).ThenBy(a => a.Id)
            : query.OrderByDescending(a => a.UygulamaTarihi).ThenByDescending(a => a.Id);
        return await SayfalaAsync(sirali, sorgu, a => new AsiKaydiDto(
            a.Id, a.EvcilHayvanId, a.KlinikId, a.AsiAdi, a.UygulamaTarihi,
            a.SonrakiDozTarihi, a.Aciklama), cancellationToken);
    }

    public async Task<SayfalanmisSonucDto<MuayeneKaydiDto>?> MuayeneleriListeleAsync(
        int hayvanId, MuayeneSorgusu sorgu, CancellationToken cancellationToken)
    {
        if (!await IzinliHayvanlar().AnyAsync(h => h.Id == hayvanId, cancellationToken))
            return null;
        var query = saglik.Muayeneler().Where(m => m.EvcilHayvanId == hayvanId);
        if (sorgu.VeterinerId.HasValue)
            query = query.Where(m => m.VeterinerId == sorgu.VeterinerId);
        if (sorgu.BaslangicTarihi.HasValue)
            query = query.Where(m => m.MuayeneTarihi >= sorgu.BaslangicTarihi);
        if (sorgu.BitisTarihi.HasValue)
            query = query.Where(m => m.MuayeneTarihi <= sorgu.BitisTarihi);
        var sirali = sorgu.EskiTarihten
            ? query.OrderBy(m => m.MuayeneTarihi).ThenBy(m => m.Id)
            : query.OrderByDescending(m => m.MuayeneTarihi).ThenByDescending(m => m.Id);
        return await SayfalaAsync(sirali, sorgu, m => new MuayeneKaydiDto(
            m.Id, m.EvcilHayvanId, m.KlinikId, m.VeterinerId,
            m.Veteriner.Ad + " " + m.Veteriner.Soyad, m.MuayeneTarihi,
            m.Sikayet, m.KlinikGozlem, m.TaniNotu, m.TedaviOneriNotu,
            m.RandevuId, m.Kaynak == MuayeneKaynakTuru.Randevu ? "Randevu" : "GecmisKayit"),
            cancellationToken);
    }

    public async Task<RandevuRaporDto?> RandevuRaporuAsync(
        RaporSorgusu sorgu, CancellationToken cancellationToken)
    {
        // Controller dışında gelecekteki bir servis çağrısı da raporu alamaz.
        if (!randevu.Admin) return null;
        var query = RaporRandevulari(sorgu);
        var toplamlar = await query.GroupBy(_ => 1).Select(g => new RaporToplamlari(
            g.Count(), g.Count(r => r.Durum == RandevuDurumu.OnayBekliyor),
            g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
            g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
            g.Count(r => r.Durum == RandevuDurumu.IptalEdildi),
            g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.HizmetUcreti : 0m)))
            .SingleOrDefaultAsync(cancellationToken) ?? new(0, 0, 0, 0, 0, 0, 0m);
        var gruplar = query.GroupBy(r => new
            { r.VeterinerId, r.Veteriner.Ad, r.Veteriner.Soyad });
        var grupSayisi = await gruplar.CountAsync(cancellationToken);
        var veterinerler = await gruplar.OrderBy(g => g.Key.Ad)
            .ThenBy(g => g.Key.Soyad).ThenBy(g => g.Key.VeterinerId)
            .Skip(Atlanacak(sorgu)).Take(sorgu.PageSize)
            .Select(g => new VeterinerRaporSatiriDto(g.Key.VeterinerId,
                g.Key.Ad + " " + g.Key.Soyad, g.Count())).ToListAsync(cancellationToken);
        return new(sorgu.BaslangicTarihi, sorgu.BitisTarihi, toplamlar.Toplam,
            toplamlar.Bekleyen, toplamlar.Onaylanan, toplamlar.Reddedilen,
            toplamlar.IptalEdilen, toplamlar.Tamamlanan, toplamlar.KayitliUcret,
            new(veterinerler, sorgu.Page, sorgu.PageSize, grupSayisi));
    }

    public async Task<HizmetRaporDto?> HizmetRaporuAsync(
        RaporSorgusu sorgu, CancellationToken cancellationToken)
    {
        if (!randevu.Admin) return null;
        var gruplar = RaporRandevulari(sorgu).GroupBy(r => new { r.HizmetId, r.Hizmet.Ad });
        var grupSayisi = await gruplar.CountAsync(cancellationToken);
        var hizmetler = await gruplar.OrderBy(g => g.Key.Ad).ThenBy(g => g.Key.HizmetId)
            .Skip(Atlanacak(sorgu)).Take(sorgu.PageSize)
            .Select(g => new HizmetRaporSatiriDto(g.Key.HizmetId, g.Key.Ad, g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Model dönüştürücüsü decimal TL'yi INTEGER kuruşa bağlar.
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.HizmetUcreti : 0m)))
            .ToListAsync(cancellationToken);
        return new(sorgu.BaslangicTarihi, sorgu.BitisTarihi,
            new(hizmetler, sorgu.Page, sorgu.PageSize, grupSayisi));
    }

    private IQueryable<Randevu> RaporRandevulari(RaporSorgusu sorgu)
    {
        var query = randevu.Randevular();
        if (sorgu.BaslangicTarihi.HasValue)
            query = query.Where(r => r.RandevuTarihi >= sorgu.BaslangicTarihi);
        if (sorgu.BitisTarihi.HasValue)
            query = query.Where(r => r.RandevuTarihi <= sorgu.BitisTarihi);
        if (sorgu.VeterinerId.HasValue)
            query = query.Where(r => r.VeterinerId == sorgu.VeterinerId);
        if (sorgu.HizmetId.HasValue)
            query = query.Where(r => r.HizmetId == sorgu.HizmetId);
        return query;
    }

    private IQueryable<Veteriner> IzinliVeterinerler()
    {
        var query = randevu.Hekimler();
        if (!randevu.Admin && !randevu.Hekim)
        {
            var hastalar = saglik.Hastalar();
            query = query.Where(v => v.Aktif && v.Klinik.Aktif &&
                hastalar.Any(h => h.KlinikId == v.KlinikId));
        }
        return query;
    }

    private IQueryable<EvcilHayvan> IzinliHayvanlar()
    {
        var query = db.EvcilHayvanlar.AsNoTracking();
        if (randevu.Admin) return query;
        if (randevu.Hekim)
        {
            var hastalar = saglik.Hastalar();
            return query.Where(h => hastalar.Any(k => k.EvcilHayvanId == h.Id));
        }
        if (randevu.Uye)
            return query.Where(h => h.HayvanSahibi.ApplicationUserId == randevu.KullaniciId);
        return query.Where(_ => false);
    }

    private static int Atlanacak(SayfalamaSorgusu sorgu) =>
        checked((sorgu.Page - 1) * sorgu.PageSize);

    private static async Task<SayfalanmisSonucDto<TDto>> SayfalaAsync<TEntity, TDto>(
        IQueryable<TEntity> query, SayfalamaSorgusu sorgu,
        Expression<Func<TEntity, TDto>> projeksiyon, CancellationToken ct)
    {
        var sayi = await query.CountAsync(ct);
        var kayitlar = await query.Skip(Atlanacak(sorgu)).Take(sorgu.PageSize)
            .Select(projeksiyon).ToListAsync(ct);
        return new(kayitlar, sorgu.Page, sorgu.PageSize, sayi);
    }

    private static readonly Expression<Func<EvcilHayvan, EvcilHayvanDto>> HayvanProjeksiyonu =
        h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo);

    private static readonly Expression<Func<Veteriner, VeterinerDto>> VeterinerProjeksiyonu =
        v => new VeterinerDto(v.Id, v.Ad, v.Soyad, v.KlinikId, v.Klinik.Ad, v.Aktif,
            v.Uzmanliklar.OrderBy(u => u.Uzmanlik.Ad).ThenBy(u => u.UzmanlikId)
                .Select(u => new UzmanlikDto(u.UzmanlikId, u.Uzmanlik.Ad)).ToList(),
            v.Hizmetler.OrderBy(h => h.Hizmet.Ad).ThenBy(h => h.HizmetId)
                .Select(h => new HizmetOzetiDto(h.HizmetId, h.Hizmet.Ad,
                    h.Hizmet.SureDakika, h.Hizmet.Ucret, h.Hizmet.Aktif)).ToList());

    private sealed record RaporToplamlari(int Toplam, int Bekleyen, int Onaylanan,
        int Reddedilen, int IptalEdilen, int Tamamlanan, decimal KayitliUcret);
}
