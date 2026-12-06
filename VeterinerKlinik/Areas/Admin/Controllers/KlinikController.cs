using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

/// <summary>Tek kliniğin bilgileri ve çalışma saatleri.</summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Edit()
    {
        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati,CumartesiAcik,PazarAcik")] Klinik form)
    {
        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null) return NotFound();

        if (form.KapanisSaati <= form.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        if (!ModelState.IsValid) return View(form);

        klinik.Ad = form.Ad.Trim();
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        klinik.CumartesiAcik = form.CumartesiAcik;
        klinik.PazarAcik = form.PazarAcik;
        await db.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(Edit));
    }
}
