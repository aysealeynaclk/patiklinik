using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

/// <summary>Uzmanlık alanları (küçük hayvan, egzotik, cerrahi...). Liste sayfasında ekleme formu da var.</summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanliklarController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Liste = await db.UzmanlikAlanlari.Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad).ToListAsync();
        return View(new UzmanlikAlani());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad")] UzmanlikAlani uzmanlik)
    {
        await AdKontrolAsync(uzmanlik);
        if (!ModelState.IsValid)
        {
            ViewBag.Liste = await db.UzmanlikAlanlari.Include(u => u.Veterinerler).OrderBy(u => u.Ad).ToListAsync();
            return View(nameof(Index), uzmanlik);
        }

        uzmanlik.Ad = uzmanlik.Ad.Trim();
        db.UzmanlikAlanlari.Add(uzmanlik);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{uzmanlik.Ad}' eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var u = await db.UzmanlikAlanlari.FindAsync(id);
        return u is null ? NotFound() : View(u);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad")] UzmanlikAlani form)
    {
        if (id != form.Id) return BadRequest();
        var u = await db.UzmanlikAlanlari.FindAsync(id);
        if (u is null) return NotFound();

        await AdKontrolAsync(form);
        if (!ModelState.IsValid) return View(form);

        u.Ad = form.Ad.Trim();
        await db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var u = await db.UzmanlikAlanlari.FindAsync(id);
        if (u is null) return NotFound();
        db.UzmanlikAlanlari.Remove(u); // hekimlerle olan bağlantıları da kaldırılır
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{u.Ad}' silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task AdKontrolAsync(UzmanlikAlani u)
    {
        var ad = (u.Ad ?? "").Trim();
        if (ad.Length > 0 && await db.UzmanlikAlanlari.AnyAsync(x => x.Ad == ad && x.Id != u.Id))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu uzmanlık alanı zaten var.");
    }
}
