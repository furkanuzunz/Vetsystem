using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Security;

namespace Vetsystem.Services;

// Aynı SQL kapsamını MVC, ileride API ve MCP servis çağrıları kullanır.
internal sealed class SaglikErisimi(
    ApplicationDbContext db, IIstekKullanicisi kullanici)
{
    private bool KimlikVar => kullanici.KimligiDogrulanmis &&
        !string.IsNullOrWhiteSpace(kullanici.KullaniciId);
    internal string? KullaniciId => KimlikVar ? kullanici.KullaniciId : null;
    internal bool Admin => KimlikVar && kullanici.RolundeMi(Roller.Admin);
    internal bool Hekim => KimlikVar && kullanici.RolundeMi(Roller.Veteriner);
    internal bool Uye => KimlikVar && kullanici.RolundeMi(Roller.Uye);
    internal bool YazmaRolu => Admin || Hekim;

    internal IQueryable<KlinikHastaKaydi> Hastalar()
    {
        var query = db.Set<KlinikHastaKaydi>().AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(h => db.Veterinerler.Any(v =>
            v.ApplicationUserId == KullaniciId && v.Aktif &&
            v.KlinikId == h.KlinikId));
        if (Uye) return query.Where(h =>
            h.EvcilHayvan.HayvanSahibi.ApplicationUserId == KullaniciId);
        return query.Where(_ => false);
    }

    internal IQueryable<AsiKaydi> Asilar()
    {
        var query = db.Set<AsiKaydi>().AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(a => db.Veterinerler.Any(v =>
            v.ApplicationUserId == KullaniciId && v.Aktif &&
            v.KlinikId == a.KlinikId));
        if (Uye) return query.Where(a =>
            a.EvcilHayvan.HayvanSahibi.ApplicationUserId == KullaniciId);
        return query.Where(_ => false);
    }

    internal IQueryable<MuayeneKaydi> Muayeneler()
    {
        var query = db.Set<MuayeneKaydi>().AsNoTracking();
        if (Admin) return query;
        if (Hekim) return query.Where(m => db.Veterinerler.Any(v =>
            v.ApplicationUserId == KullaniciId && v.Aktif &&
            v.KlinikId == m.KlinikId));
        if (Uye) return query.Where(m =>
            m.EvcilHayvan.HayvanSahibi.ApplicationUserId == KullaniciId);
        return query.Where(_ => false);
    }

    internal Task<bool> HastaIzinliAsync(int hayvanId, int klinikId,
        CancellationToken ct) => Hastalar().AnyAsync(h =>
            h.EvcilHayvanId == hayvanId && h.KlinikId == klinikId, ct);

    internal Task<bool> KendiHekimiAsync(int hekimId, int klinikId,
        CancellationToken ct) => db.Veterinerler.AnyAsync(v =>
            v.Id == hekimId && v.KlinikId == klinikId && v.Aktif &&
            v.ApplicationUserId == KullaniciId, ct);

    internal async Task<SaglikFormSecenekleri> SeceneklerAsync(
        CancellationToken ct)
    {
        var patients = Hastalar();
        var animals = await patients
            .Select(h => new { Id = h.EvcilHayvanId, h.EvcilHayvan.Ad })
            .Distinct().OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new SaglikHayvanSecenegi(h.Id, h.Ad)).ToListAsync(ct);
        var clinics = await patients
            .Select(h => new { Id = h.KlinikId, h.Klinik.Ad })
            .Distinct().OrderBy(k => k.Ad).ThenBy(k => k.Id)
            .Select(k => new SaglikKlinikSecenegi(k.Id, k.Ad)).ToListAsync(ct);
        var vets = db.Veterinerler.AsNoTracking();
        if (Admin || Hekim)
            vets = vets.Where(v => patients.Any(h => h.KlinikId == v.KlinikId));
        else if (Uye)
        {
            var records = Muayeneler();
            vets = vets.Where(v => records.Any(m => m.VeterinerId == v.Id));
        }
        else vets = vets.Where(_ => false);
        var admin = Admin;
        var hekim = Hekim;
        var userId = KullaniciId;
        var veterinarians = await vets.OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ThenBy(v => v.Id).Select(v => new SaglikVeterinerSecenegi(
                v.Id, v.KlinikId, v.Ad + " " + v.Soyad,
                admin || hekim && v.Aktif && v.ApplicationUserId == userId))
            .ToListAsync(ct);
        return new(animals, clinics, veterinarians);
    }

    internal static List<ValidationResult> Dogrula(object input)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input),
            errors, validateAllProperties: true);
        return errors;
    }

    internal static string? BosIseNull(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
