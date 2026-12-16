using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Services;
using Vetsystem.Security;
using Vetsystem.Api;
using Vetsystem.Mcp;
using Vetsystem.Mcp.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Controller ve Razor View hizmetlerini kaydet.
builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((_, field) =>
        $"{field} alanına geçerli bir değer giriniz.");
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alan gereklidir.");
    messages.SetValueMustBeANumberAccessor(field =>
        $"{field} alanına geçerli bir sayı giriniz.");
});

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Veritabanı bağlantı ayarı bulunamadı.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddVetsystemIdentity(builder.Environment);
builder.Services.AddVetsystemApi(builder.Environment);
builder.Services.AddVetsystemMcp(builder.Environment);
// Arayüzler her çağrıda yetki denetler; ham sınıflar iş kurallarını korur.
builder.Services.AddScoped<KlinikKayitService>();
builder.Services.AddScoped<KlinikYonetimService>();
builder.Services.AddScoped<VeterinerYonetimService>();
builder.Services.AddScoped<IKlinikKayitService, YetkiliKlinikKayitService>();
builder.Services.AddScoped<IKlinikYonetimService, YetkiliKlinikYonetimService>();
builder.Services.AddScoped<IVeterinerYonetimService, YetkiliVeterinerYonetimService>();
builder.Services.AddScoped<IHesapService, HesapService>();
builder.Services.AddScoped<IKullaniciYonetimService, KullaniciYonetimService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IKlinikTakvimi, KlinikTakvimi>();
builder.Services.AddScoped<IAsiKaydiService, AsiKaydiService>();
builder.Services.AddScoped<IMuayeneKaydiService, MuayeneKaydiService>();
builder.Services.AddScoped<IKlinikHastaService, KlinikHastaService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

var app = builder.Build();

// MCP sınırı Production'da HTTPS yönlendirmesinden de önce 404 döndürür.
app.UseMiddleware<McpBoundaryMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Geliştirmede HTTP profili de kullanılabilir; yayın ortamında HTTPS zorlanır.
app.UseRouting();
app.UseMiddleware<ApiProblemMiddleware>();

app.UseAuthentication();
app.UseMiddleware<McpProtocolAccessMiddleware>();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().RequireAuthorization();
    app.MapMcp("/mcp").RequireAuthorization(McpAuthorization.Policy);
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
await IdentityBootstrapper.InitializeAsync(app.Services, app.Environment,
    app.Configuration, app.Lifetime.ApplicationStopping);
app.Run();

// Gerçek cookie akışıyla çalışan izole HTTP testlerinin giriş noktası.
public partial class Program { }
