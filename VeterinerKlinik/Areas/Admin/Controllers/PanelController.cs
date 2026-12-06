using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
public class PanelController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.UyeSayisi = (await userManager.GetUsersInRoleAsync(Roller.Uye)).Count;
        ViewBag.VeterinerSayisi = await db.Veterinerler.CountAsync(v => v.Aktif);
        ViewBag.HizmetSayisi = await db.Hizmetler.CountAsync(h => h.Aktif);
        ViewBag.HayvanSayisi = await db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevu = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.MusaitligiOlmayanHekim = await db.Veterinerler.CountAsync(v => v.Aktif && !v.Musaitlikler.Any());
        return View();
    }
}
