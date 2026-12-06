using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

/// <summary>
/// Evcil hayvan sayfaları. Tüm yetki kontrolleri EvcilHayvanServisi'nde yapılır:
/// üye sadece kendi hayvanlarını, veteriner kendisinden randevu almış hayvanları,
/// admin hepsini görür. Başkasının hayvanının id'si yazılırsa 404 döner.
/// </summary>
[Authorize]
public class EvcilHayvanlarController(
    EvcilHayvanServisi hayvanlar,
    FotografServisi fotograflar,
    UserManager<ApplicationUser> userManager) : Controller
{
    private KullaniciBaglami Ben => KullaniciBaglami.Olustur(User);

    public async Task<IActionResult> Index(string? arama)
    {
        var sorgu = hayvanlar.GorunurHayvanlar(Ben).Include(h => h.AsiKayitlari).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(a) || (h.Irk != null && h.Irk.Contains(a))
                                     || h.Sahip!.Ad.Contains(a) || h.Sahip.Soyad.Contains(a));
        }
        ViewBag.Arama = arama;
        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, id);
        if (hayvan is null) return NotFound();

        ViewBag.Takvim = (await hayvanlar.AsiTakvimiAsync(Ben, id)).Veri;
        ViewBag.Duzenleyebilir = Ben.AdminMi || hayvan.SahipId == Ben.Id;
        return View(hayvan);
    }

    // ------------------------------------------------------------------ Ekle

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create() => View(await UyeleriDoldurAsync(new EvcilHayvanFormModeli()));

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create(EvcilHayvanFormModeli form)
    {
        await FormuKontrolEtAsync(form);
        if (!ModelState.IsValid) return View(await UyeleriDoldurAsync(form));

        var hayvan = form.EntityyeDonustur();
        if (form.Fotograf is { Length: > 0 })
            hayvan.FotografYolu = await fotograflar.KaydetAsync(form.Fotograf);

        var sonuc = await hayvanlar.EkleAsync(Ben, hayvan);
        if (!sonuc.Basarili)
        {
            fotograflar.Sil(hayvan.FotografYolu);
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(await UyeleriDoldurAsync(form));
        }

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi. Aşı kayıtlarını ekleyebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
    }

    // ------------------------------------------------------------------ Düzenle

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, id);
        if (hayvan is null || !(Ben.AdminMi || hayvan.SahipId == Ben.Id)) return NotFound();
        return View(EvcilHayvanFormModeli.EntitydenOlustur(hayvan));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormModeli form)
    {
        if (id != form.Id) return BadRequest();
        var mevcut = await hayvanlar.GetirAsync(Ben, id);
        if (mevcut is null || !(Ben.AdminMi || mevcut.SahipId == Ben.Id)) return NotFound();

        form.SahipId = mevcut.SahipId; // düzenlemede sahip değiştirilemez
        form.MevcutFotografYolu = mevcut.FotografYolu;
        await FormuKontrolEtAsync(form);
        if (!ModelState.IsValid) return View(form);

        var yeni = form.EntityyeDonustur();
        string? eskiFoto = null;
        if (form.Fotograf is { Length: > 0 })
        {
            yeni.FotografYolu = await fotograflar.KaydetAsync(form.Fotograf);
            eskiFoto = mevcut.FotografYolu;
        }

        var sonuc = await hayvanlar.GuncelleAsync(Ben, id, yeni);
        if (!sonuc.Basarili)
        {
            fotograflar.Sil(yeni.FotografYolu);
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(form);
        }
        fotograflar.Sil(eskiFoto);

        TempData["Basari"] = $"{yeni.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Sil

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, id);
        if (hayvan is null || !(Ben.AdminMi || hayvan.SahipId == Ben.Id)) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await hayvanlar.GetirAsync(Ben, id);
        var sonuc = await hayvanlar.SilAsync(Ben, id);
        if (!sonuc.Basarili)
        {
            if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Details), new { id });
        }

        fotograflar.Sil(hayvan?.FotografYolu);
        TempData["Basari"] = $"{hayvan?.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Yardımcılar

    /// <summary>Sunucu tarafı ek doğrulamalar (data annotation'ların yakalayamadıkları).</summary>
    private async Task FormuKontrolEtAsync(EvcilHayvanFormModeli form)
    {
        var fotoHatasi = fotograflar.Dogrula(form.Fotograf);
        if (fotoHatasi is not null) ModelState.AddModelError(nameof(form.Fotograf), fotoHatasi);

        if (form.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(form.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (Ben.AdminMi && form.Id == 0)
        {
            var sahip = string.IsNullOrEmpty(form.SahipId) ? null : await userManager.FindByIdAsync(form.SahipId);
            if (sahip is null || !await userManager.IsInRoleAsync(sahip, Roller.Uye))
                ModelState.AddModelError(nameof(form.SahipId), "Hayvanın sahibi olacak üyeyi seçiniz.");
        }
        else if (form.Id == 0)
        {
            form.SahipId = null; // üye için sahip formdan alınmaz; servis oturumdaki kullanıcıyı atar
        }
    }

    private async Task<EvcilHayvanFormModeli> UyeleriDoldurAsync(EvcilHayvanFormModeli form)
    {
        if (Ben.AdminMi)
        {
            form.Uyeler = (await userManager.GetUsersInRoleAsync(Roller.Uye))
                .OrderBy(u => u.Ad).ThenBy(u => u.Soyad)
                .Select(u => new SelectListItem($"{u.AdSoyad} ({u.Email})", u.Id, u.Id == form.SahipId))
                .ToList();
        }
        return form;
    }
}
