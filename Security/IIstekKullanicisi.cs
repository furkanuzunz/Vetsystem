using System.Security.Claims;

namespace Vetsystem.Security;

public interface IIstekKullanicisi
{
    bool KimligiDogrulanmis { get; }
    string? KullaniciId { get; }
    bool RolundeMi(string rol);
}

public sealed class IstekKullanicisi(IHttpContextAccessor accessor)
    : IIstekKullanicisi
{
    private ClaimsPrincipal? Kullanici => accessor.HttpContext?.User;
    public bool KimligiDogrulanmis => Kullanici?.Identity?.IsAuthenticated == true;
    public string? KullaniciId => KimligiDogrulanmis
        ? Kullanici!.FindFirstValue(ClaimTypes.NameIdentifier) : null;
    public bool RolundeMi(string rol) => KimligiDogrulanmis &&
        KullaniciId is not null && Kullanici!.IsInRole(rol);
}
