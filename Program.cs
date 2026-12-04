using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Services;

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
builder.Services.AddScoped<IKlinikKayitService, KlinikKayitService>();
builder.Services.AddScoped<IKlinikYonetimService, KlinikYonetimService>();
builder.Services.AddScoped<IVeterinerYonetimService, VeterinerYonetimService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Geliştirmede HTTP profili de kullanılabilir; yayın ortamında HTTPS zorlanır.
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.Run();
