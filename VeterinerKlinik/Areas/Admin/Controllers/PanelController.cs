using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

/// <summary>
/// Admin paneli ana sayfası. [Area] ve [Authorize(Roles = Admin)] sayesinde
/// sadece Admin rolündeki kullanıcılar /Admin/Panel adresine erişebilir;
/// diğerleri "Erişim Engellendi" sayfasına yönlendirilir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController(UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.UyeSayisi = (await userManager.GetUsersInRoleAsync(Roller.Uye)).Count;
        ViewBag.VeterinerSayisi = (await userManager.GetUsersInRoleAsync(Roller.Veteriner)).Count;
        return View();
    }
}
