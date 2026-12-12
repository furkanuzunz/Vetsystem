using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Security;

namespace Vetsystem.Services;

// Randevularda hekim kapsamı tüm klinik yerine kendisine atanmış kayıtlardır.
internal sealed class RandevuErisimi(
    ApplicationDbContext db, IIstekKullanicisi kullanici)
{
    private bool KimlikVar => kullanici.KimligiDogrulanmis &&
        !string.IsNullOrWhiteSpace(kullanici.KullaniciId);
    internal string? KullaniciId => KimlikVar ? kullanici.KullaniciId : null;
    internal bool Admin => KimlikVar && kullanici.RolundeMi(Roller.Admin);
    internal bool Hekim => KimlikVar && kullanici.RolundeMi(Roller.Veteriner);
    internal bool Uye => KimlikVar && kullanici.RolundeMi(Roller.Uye);
    internal bool RolVar => Admin || Hekim || Uye;

    internal IQueryable<Randevu> Randevular()
    {
        var query = db.Set<Randevu>().AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(r => r.Veteriner.Aktif &&
            r.Veteriner.ApplicationUserId == KullaniciId);
        if (Uye) return query.Where(r => r.KlinikHastaKaydi.EvcilHayvan
            .HayvanSahibi.ApplicationUserId == KullaniciId);
        return query.Where(_ => false);
    }

    internal IQueryable<KlinikHastaKaydi> Hastalar()
    {
        var query = db.KlinikHastaKayitlari.AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(h => db.Veterinerler.Any(v =>
            v.Aktif && v.ApplicationUserId == KullaniciId &&
            v.KlinikId == h.KlinikId));
        if (Uye) return query.Where(h =>
            h.EvcilHayvan.HayvanSahibi.ApplicationUserId == KullaniciId);
        return query.Where(_ => false);
    }

    internal IQueryable<Veteriner> Hekimler()
    {
        var query = db.Veterinerler.AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(v => v.Aktif &&
            v.ApplicationUserId == KullaniciId);
        if (Uye) return query;
        return query.Where(_ => false);
    }
}
