using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api;

/// <summary>
/// API oturumu: site ile aynı Identity çerezi kullanılır. Giriş başarılı olunca çerez döner;
/// sonraki isteklerde bu çerez gönderilir. Yetkisiz isteklerde sayfaya yönlendirme yerine 401/403 döner.
/// </summary>
[Route("api/hesap")]
public class HesapApiController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : ApiTemel
{
    /// <summary>POST /api/hesap/giris — 200 + kullanıcı bilgisi, hatalı bilgide 401.</summary>
    [HttpPost("giris"), AllowAnonymous]
    [ProducesResponseType<GirisCevabi>(200), ProducesResponseType(400), ProducesResponseType(401)]
    public async Task<ActionResult<GirisCevabi>> Giris(GirisIstegi istek)
    {
        var sonuc = await signInManager.PasswordSignInAsync(istek.Email, istek.Sifre, isPersistent: false, lockoutOnFailure: true);
        if (!sonuc.Succeeded)
            return Problem(sonuc.IsLockedOut ? "Çok fazla hatalı deneme; hesap geçici olarak kilitlendi." : "E-posta veya şifre hatalı.",
                statusCode: 401, title: "Giriş başarısız");

        var kullanici = (await userManager.FindByEmailAsync(istek.Email))!;
        var roller = (await userManager.GetRolesAsync(kullanici)).ToList();
        return Ok(new GirisCevabi(kullanici.Id, kullanici.AdSoyad, kullanici.Email!, roller));
    }

    /// <summary>GET /api/hesap/ben — oturumdaki kullanıcı.</summary>
    [HttpGet("ben"), Authorize]
    public async Task<ActionResult<GirisCevabi>> Ben_()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null) return Unauthorized();
        return Ok(new GirisCevabi(kullanici.Id, kullanici.AdSoyad, kullanici.Email!, (await userManager.GetRolesAsync(kullanici)).ToList()));
    }

    [HttpPost("cikis"), Authorize]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}
