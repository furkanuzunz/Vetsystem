namespace Vetsystem.Models;

public record PlanSaatAraligi(TimeOnly BaslangicSaati, TimeOnly BitisSaati);

// Haftalık plandır; randevu doluluğunu veya boş randevu saatlerini hesaplamaz.
public record VeterinerGunlukPlan(int VeterinerId, DateOnly Tarih,
    bool VeterinerAktif, bool KlinikAcik, bool? HizmetAktif,
    bool HizmetAtanmis, IReadOnlyList<PlanSaatAraligi> Araliklar);
