using Microsoft.AspNetCore.Identity;

namespace Vetsystem.Models.Identity;

public class ApplicationUser : IdentityUser
{
    // Bu alan kayıt veya profil formundan bağlanmaz.
    public bool GelistirmeDemoHesabi { get; set; }
}
