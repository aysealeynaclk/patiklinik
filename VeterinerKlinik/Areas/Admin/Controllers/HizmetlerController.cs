using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

/// <summary>Hizmet CRUD'u (muayene, aşı, kısırlaştırma...). Sadece Admin.</summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Veterinerler).ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null) return NotFound();

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    public IActionResult Create() => View(new Hizmet { SureDakika = 30 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        await AdBenzersizMiAsync(hizmet);
        if (!ModelState.IsValid) return View(hizmet);

        hizmet.Ad = hizmet.Ad.Trim();
        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet form)
    {
        if (id != form.Id) return BadRequest();
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();

        await AdBenzersizMiAsync(form);
        if (!ModelState.IsValid) return View(form);

        // Not: süre/ücret değişikliği geçmiş randevuları etkilemez; randevu oluşturulurken kopyalanmıştı.
        hizmet.Ad = form.Ad.Trim();
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        hizmet.Aktif = form.Aktif;
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.Include(h => h.Veterinerler).FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null) return NotFound();

        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmetine ait randevular olduğu için silinemez. Bunun yerine pasif hale getirebilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet); // veteriner-hizmet ara tablo kayıtları da silinir
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task AdBenzersizMiAsync(Hizmet hizmet)
    {
        var ad = (hizmet.Ad ?? "").Trim();
        if (ad.Length > 0 && await db.Hizmetler.AnyAsync(h => h.Ad == ad && h.Id != hizmet.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adda bir hizmet zaten var.");
    }
}
