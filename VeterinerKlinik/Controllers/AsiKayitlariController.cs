using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

/// <summary>
/// Aşı kayıtları her zaman bir evcil hayvanın detay sayfasından yönetilir.
/// Hayvanı görebilen kullanıcı (sahibi, admin, hayvanı muayene eden hekim) aşı ekleyebilir;
/// görünmeyen bir hayvanın / aşının id'si yazılırsa 404 döner.
/// </summary>
[Authorize]
public class AsiKayitlariController(EvcilHayvanServisi hayvanlar, KlinikSaati saat) : Controller
{
    private KullaniciBaglami Ben => KullaniciBaglami.Olustur(User);

    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, hayvanId);
        if (hayvan is null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapilmaTarihi = saat.Bugun });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asi)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, asi.EvcilHayvanId);
        if (hayvan is null) return NotFound();
        ViewBag.HayvanAdi = hayvan.Ad;
        if (!ModelState.IsValid) return View(asi);

        var sonuc = await hayvanlar.AsiEkleAsync(Ben, asi.EvcilHayvanId, asi);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(asi);
        }

        TempData["Basari"] = $"{asi.AsiAdi} aşısı eklendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var asi = await hayvanlar.AsiGetirAsync(Ben, id);
        if (asi is null) return NotFound();
        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi form)
    {
        if (id != form.Id) return BadRequest();
        var mevcut = await hayvanlar.AsiGetirAsync(Ben, id);
        if (mevcut is null) return NotFound();

        form.EvcilHayvanId = mevcut.EvcilHayvanId; // hayvan formdan değiştirilemez
        ViewBag.HayvanAdi = mevcut.EvcilHayvan!.Ad;
        if (!ModelState.IsValid) return View(form);

        var sonuc = await hayvanlar.AsiGuncelleAsync(Ben, id, form);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(form);
        }

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = form.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await hayvanlar.AsiGetirAsync(Ben, id);
        if (asi is null) return NotFound();

        await hayvanlar.AsiSilAsync(Ben, id);
        TempData["Basari"] = $"{asi.AsiAdi} aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }
}
