using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Vetsystem.Mcp.Authorization;
using Vetsystem.Mcp.Models;
using Vetsystem.Models.Api;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Mcp.Tools;

// SDK bu sınıfı her çağrıda istek kapsamındaki servislerle oluşturur.
[McpServerToolType]
[Authorize(Policy = McpAuthorization.Policy)]
public sealed class VetsystemReadTools(IApiOkumaService okumalar,
    IApiRandevuService randevular, IIstekKullanicisi kullanici)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    [McpServerTool(Name = "veterinerleri_listele", ReadOnly = true,
        Destructive = false, Idempotent = true, OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(SayfalanmisSonucDto<VeterinerDto>))]
    [Description("Kullanıcının erişebildiği veterinerleri uzmanlık, hizmet, aktiflik " +
        "ve ad ile filtreler. Yalnız okur; her sayfada en fazla 100 kayıt döndürür.")]
    public async Task<CallToolResult> VeterinerleriListeleAsync(
        [Description("Uzmanlık filtresi; verilirse pozitif kayıt numarası."),
         Range(1, int.MaxValue)] int? uzmanlikId = null,
        [Description("Hizmet filtresi; verilirse pozitif kayıt numarası."),
         Range(1, int.MaxValue)] int? hizmetId = null,
        [Description("Aktiflik filtresi; boş bırakılırsa kullanıcının erişebildiği tüm durumlar.")]
        bool? aktif = null,
        [Description("Ad veya soyad araması; en fazla 160 karakter."), StringLength(160)]
        string? arama = null,
        [Description("Sayfa numarası; en az 1."), Range(1, int.MaxValue)] int page = 1,
        [Description("Sayfa başına kayıt sayısı; 1 ile 100 arasında."), Range(1, 100)]
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        // Araç doğrudan çağrılsa da rol denetimi veritabanı sorgusundan önce çalışır.
        if (!KullaniciIzinli(kullanici)) return Yetkisiz();
        var sorgu = new VeterinerSorgusu
        {
            UzmanlikId = uzmanlikId, HizmetId = hizmetId, Aktif = aktif,
            Arama = arama, Page = page, PageSize = pageSize
        };
        var hatalar = Dogrula(sorgu);
        if (hatalar.Count != 0) return DogrulamaHatasi(hatalar);

        // REST API ile aynı nesne kapsamı, SQL filtreleri ve DTO projeksiyonu.
        var sonuc = await okumalar.VeterinerleriListeleAsync(sorgu, cancellationToken);
        return Sonuc(sonuc);
    }

    [McpServerTool(Name = "uygun_saatleri_getir", ReadOnly = true,
        Destructive = false, Idempotent = true, OpenWorld = false,
        UseStructuredContent = true, OutputSchemaType = typeof(RandevuMusaitlikDto))]
    [Description("Yetkili olunan hayvan, veteriner, hizmet ve Türkiye takvim gününe " +
        "göre uygun randevu başlangıç saatlerini getirir. Randevu oluşturmaz.")]
    public async Task<CallToolResult> UygunSaatleriGetirAsync(
        [Description("Pozitif veteriner kayıt numarası."), Range(1, int.MaxValue)]
        int veterinerId,
        [Description("Pozitif hizmet kayıt numarası."), Range(1, int.MaxValue)]
        int hizmetId,
        [Description("Europe/Istanbul takviminde yyyy-MM-dd biçiminde tarih."),
         Required, StringLength(10, MinimumLength = 10)] string tarih,
        [Description("Kullanıcının erişebildiği evcil hayvanın pozitif kayıt numarası."),
         Range(1, int.MaxValue)] int evcilHayvanId,
        CancellationToken cancellationToken = default)
    {
        if (!KullaniciIzinli(kullanici)) return Yetkisiz();
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var gun))
            return DogrulamaHatasi([new ValidationResult(
                "Tarih yyyy-MM-dd biçiminde geçerli bir gün olmalıdır.", ["Tarih"])]);

        var sorgu = new UygunSaatSorgusu
        {
            VeterinerId = veterinerId, HizmetId = hizmetId,
            Tarih = gun, EvcilHayvanId = evcilHayvanId
        };
        var hatalar = Dogrula(sorgu);
        if (hatalar.Count != 0) return DogrulamaHatasi(hatalar);

        // Bu servis nesne yetkisini denetler ve mevcut IRandevuService hesabını çağırır.
        var sonuc = await randevular.UygunSaatlerAsync(sorgu, cancellationToken);
        if (sonuc.Hata is { } hata)
            return hata.Bulunamadi
                ? Sonuc(new McpToolErrorResponse(new(404, "Kayıt bulunamadı.")), true)
                : DogrulamaHatasi(hata.Hatalar);
        return sonuc.Veri is null
            ? Sonuc(new McpToolErrorResponse(new(404, "Kayıt bulunamadı.")), true)
            : Sonuc(sonuc.Veri);
    }

    private static bool KullaniciIzinli(IIstekKullanicisi actor) =>
        actor.KimligiDogrulanmis && !string.IsNullOrWhiteSpace(actor.KullaniciId) &&
        (actor.RolundeMi(Roller.Admin) || actor.RolundeMi(Roller.Veteriner) ||
         actor.RolundeMi(Roller.Uye));

    private static CallToolResult Yetkisiz() =>
        Sonuc(new McpToolErrorResponse(new(403, "Bu işlem için yetkiniz yok.")), true);

    private static List<ValidationResult> Dogrula(object input)
    {
        var hatalar = new List<ValidationResult>();
        // SDK şeması tek başına çalışma zamanı doğrulaması yapmaz.
        Validator.TryValidateObject(input, new ValidationContext(input), hatalar,
            validateAllProperties: true);
        return hatalar;
    }

    private static CallToolResult DogrulamaHatasi(IEnumerable<ValidationResult> hatalar)
    {
        var alanlar = hatalar.SelectMany(h => h.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(alan => new
                {
                    Alan = JsonNamingPolicy.CamelCase.ConvertName(alan),
                    Mesaj = h.ErrorMessage ?? "Geçersiz değer."
                }))
            .GroupBy(h => h.Alan).ToDictionary(g => g.Key,
                g => g.Select(h => h.Mesaj).Distinct().ToArray());
        return Sonuc(new McpToolErrorResponse(new(400, "İstek doğrulanamadı.", alanlar)), true);
    }

    private static CallToolResult Sonuc<T>(T veri, bool hata = false)
    {
        var json = JsonSerializer.SerializeToElement(veri, JsonOptions);
        return new CallToolResult
        {
            IsError = hata,
            StructuredContent = json,
            Content = [new TextContentBlock { Text = json.GetRawText() }]
        };
    }
}
