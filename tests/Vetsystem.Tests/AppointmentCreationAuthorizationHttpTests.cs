using System.Net;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Security;
using Xunit;

namespace Vetsystem.Tests;

public class AppointmentCreationAuthorizationHttpTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Development", Roller.Admin)]
    [InlineData("Development", Roller.Uye)]
    [InlineData("Development", Roller.Veteriner)]
    [InlineData("Production", Roller.Admin)]
    [InlineData("Production", Roller.Uye)]
    [InlineData("Production", Roller.Veteriner)]
    public async Task CreateLinkAndGetRespectTheCreationRole(string environment, string role)
    {
        await using var data = await AppointmentHttpData.CreateAsync(environment, Ct);
        using var client = data.Host.NewClient();
        var account = role == Roller.Admin ? data.Health.Admin
            : role == Roller.Uye ? data.Health.MemberA : data.Health.VetAccountA;
        using var login = await IdentityTestHost.LoginAsync(client, account, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var index = await client.GetAsync("/Randevular", Ct);
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        var html = await index.Content.ReadAsStringAsync(Ct);
        using var form = await client.GetAsync(data.PreparedCreate, Ct);
        if (role == Roller.Veteriner)
        {
            Assert.DoesNotContain("href=\"/Randevular/Create\"", html);
            await AssertForbiddenAsync(client, form);
            // Talebi oluşturamayan hekim mevcut kendi talebini yönetebilir.
            foreach (var action in new[] { "Details", "Onayla", "Reddet" })
            {
                using var own = await client.GetAsync($"/Randevular/{action}/{data.Own}", Ct);
                Assert.Equal(HttpStatusCode.OK, own.StatusCode);
                using var peer = await client.GetAsync($"/Randevular/{action}/{data.Peer}", Ct);
                Assert.Equal(HttpStatusCode.NotFound, peer.StatusCode);
            }
        }
        else
        {
            Assert.Contains("href=\"/Randevular/Create\"", html);
            Assert.Equal(HttpStatusCode.OK, form.StatusCode);
            Assert.Contains("name=\"EvcilHayvanId\"", await form.Content.ReadAsStringAsync(Ct));
        }
        await using var db = data.Host.Database();
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task VetCannotPostAValidOwnBookingEvenWithValidAntiforgery(string environment)
    {
        await using var data = await AppointmentHttpData.CreateAsync(environment, Ct);
        using var client = data.Host.NewClient();
        using var login = await IdentityTestHost.LoginAsync(client, data.Health.VetAccountA, Ct);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        // Create GET yasak olduğu için geçerli token yetkili profil formundan alınır.
        using var response = await IdentityTestHost.FormPostAsync(client,
            "/Randevular/Create", data.Form(), Ct, "/Hesap/Profil");
        await AssertForbiddenAsync(client, response);
        await using var db = data.Host.Database();
        Assert.Equal(5, await db.Randevular.CountAsync(Ct));
        Assert.False(await db.Randevular.AnyAsync(r => r.Aciklama == "HttpAppointmentCreatedOnly", Ct));
    }

    private static async Task AssertForbiddenAsync(HttpClient client, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Hesap/ErisimEngellendi", response.Headers.Location!.OriginalString);
        using var denied = await client.GetAsync(response.Headers.Location, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }
}
