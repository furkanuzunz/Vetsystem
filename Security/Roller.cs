namespace Vetsystem.Security;

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Üye";
    public static readonly string[] TumRoller = [Admin, Veteriner, Uye];
}

public static class YetkiPolitikalari
{
    public const string UyeKayitlari = "UyeKayitlari";
    public const string HekimIslemleri = "HekimIslemleri";
    public const string KlinikIslemleri = "KlinikIslemleri";
}
