using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

/// <summary>
/// Kullanıcının kendi MCP erişim anahtarını oluşturduğu / sildiği sayfa.
/// Anahtar sadece oluşturulduğu cevapta bir kez gösterilir (TempData'ya veya çereze yazılmaz).
/// </summary>
[Authorize]
public class McpAnahtariController(McpAnahtarServisi anahtarlar, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var ben = await userManager.GetUserAsync(User);
        if (ben is null) return Challenge();
        ViewBag.AnahtarVar = await anahtarlar.VarMiAsync(ben);
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var ben = await userManager.GetUserAsync(User);
        if (ben is null) return Challenge();

        ViewBag.YeniAnahtar = await anahtarlar.OlusturAsync(ben);
        ViewBag.AnahtarVar = true;
        // Bu sayfa önbelleğe alınmasın; anahtar tarayıcı geçmişinde kalmasın.
        Response.Headers.CacheControl = "no-store";
        return View(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil()
    {
        var ben = await userManager.GetUserAsync(User);
        if (ben is null) return Challenge();
        await anahtarlar.SilAsync(ben);
        TempData["Basari"] = "MCP erişim anahtarınız silindi; bu anahtarla yapılan istekler artık reddedilir.";
        return RedirectToAction(nameof(Index));
    }
}
