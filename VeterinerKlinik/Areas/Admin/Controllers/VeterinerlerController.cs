using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Areas.Admin.Models;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

/// <summary>
/// Veteriner hekim CRUD'u. Yeni hekim eklenirken "Veteriner" rolünde bir kullanıcı hesabı da
/// açılır; böylece hekim giriş yapıp kendi randevularını onaylayabilir. Müsaitlik saatleri
/// hekim detay sayfasından yönetilir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var liste = await db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.Kullanici!.Ad).ThenBy(v => v.Kullanici!.Soyad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await DetayliGetirAsync(id);
        if (veteriner is null) return NotFound();

        ViewBag.MusaitlikFormu = new MusaitlikFormModeli { VeterinerId = id };
        ViewBag.Gunler = GunListesi();
        ViewBag.YaklasanRandevuSayisi = await db.Randevular.CountAsync(r =>
            r.VeterinerId == id && r.BaslangicZamani >= DateTime.Today
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
        return View(veteriner);
    }

    // ------------------------------------------------------------------ Ekle

    public async Task<IActionResult> Create() => View(await SecenekleriDoldurAsync(new VeterinerFormModeli()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormModeli form)
    {
        if (string.IsNullOrWhiteSpace(form.Sifre))
            ModelState.AddModelError(nameof(form.Sifre), "Yeni hekim için şifre zorunludur.");
        if (await userManager.FindByEmailAsync(form.Email) is not null)
            ModelState.AddModelError(nameof(form.Email), "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
        if (!ModelState.IsValid) return View(await SecenekleriDoldurAsync(form));

        // Kullanıcı hesabı + veteriner kaydı birlikte oluşmalı: biri başarısız olursa ikisi de geri alınır.
        await using var islem = await db.Database.BeginTransactionAsync();

        var kullanici = new ApplicationUser
        {
            UserName = form.Email.Trim(),
            Email = form.Email.Trim(),
            EmailConfirmed = true,
            PhoneNumber = form.Telefon,
            Ad = form.Ad.Trim(),
            Soyad = form.Soyad.Trim()
        };
        var sonuc = await userManager.CreateAsync(kullanici, form.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(await SecenekleriDoldurAsync(form));
        }
        await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

        var veteriner = new Veteriner
        {
            KullaniciId = kullanici.Id,
            Unvan = form.Unvan.Trim(),
            Biyografi = form.Biyografi,
            Aktif = form.Aktif,
            UzmanlikAlanlari = await db.UzmanlikAlanlari.Where(u => form.UzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await db.Hizmetler.Where(h => form.HizmetIdleri.Contains(h.Id)).ToListAsync()
        };
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{veteriner.Unvan} {kullanici.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // ------------------------------------------------------------------ Düzenle

    public async Task<IActionResult> Edit(int id)
    {
        var v = await DetayliGetirAsync(id);
        if (v is null) return NotFound();

        var form = new VeterinerFormModeli
        {
            Id = v.Id,
            Ad = v.Kullanici!.Ad,
            Soyad = v.Kullanici.Soyad,
            Email = v.Kullanici.Email ?? "",
            Telefon = v.Kullanici.PhoneNumber,
            Unvan = v.Unvan,
            Biyografi = v.Biyografi,
            Aktif = v.Aktif,
            UzmanlikIdleri = v.UzmanlikAlanlari.Select(u => u.Id).ToList(),
            HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList()
        };
        return View(await SecenekleriDoldurAsync(form));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormModeli form)
    {
        if (id != form.Id) return BadRequest();
        var v = await DetayliGetirAsync(id);
        if (v is null) return NotFound();

        var ayniEposta = await userManager.FindByEmailAsync(form.Email);
        if (ayniEposta is not null && ayniEposta.Id != v.KullaniciId)
            ModelState.AddModelError(nameof(form.Email), "Bu e-posta başka bir kullanıcıya ait.");
        if (!ModelState.IsValid) return View(await SecenekleriDoldurAsync(form));

        var kullanici = v.Kullanici!;
        kullanici.Ad = form.Ad.Trim();
        kullanici.Soyad = form.Soyad.Trim();
        kullanici.PhoneNumber = form.Telefon;
        kullanici.Email = kullanici.UserName = form.Email.Trim();
        var sonuc = await userManager.UpdateAsync(kullanici); // NormalizedEmail vb. alanları da günceller

        if (sonuc.Succeeded && !string.IsNullOrWhiteSpace(form.Sifre))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(kullanici);
            sonuc = await userManager.ResetPasswordAsync(kullanici, token, form.Sifre);
        }
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(await SecenekleriDoldurAsync(form));
        }

        v.Unvan = form.Unvan.Trim();
        v.Biyografi = form.Biyografi;
        v.Aktif = form.Aktif;

        // Çoka-çok listeleri yeniden kur: EF eklenen/çıkarılanları ara tabloya yansıtır.
        v.UzmanlikAlanlari.Clear();
        foreach (var u in await db.UzmanlikAlanlari.Where(u => form.UzmanlikIdleri.Contains(u.Id)).ToListAsync())
            v.UzmanlikAlanlari.Add(u);
        v.Hizmetler.Clear();
        foreach (var h in await db.Hizmetler.Where(h => form.HizmetIdleri.Contains(h.Id)).ToListAsync())
            v.Hizmetler.Add(h);

        await db.SaveChangesAsync();
        TempData["Basari"] = $"{v.Unvan} {kullanici.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Sil

    public async Task<IActionResult> Delete(int id)
    {
        var v = await DetayliGetirAsync(id);
        if (v is null) return NotFound();
        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(v);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var v = await db.Veterinerler.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez. Bunun yerine pasif hale getirebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Adı silmeden önce al: silme sonrası EF, silinen kullanıcıya giden gezinme özelliğini null yapar.
        var adSoyad = $"{v.Unvan} {v.Kullanici!.AdSoyad}";

        // Kullanıcı silinince veteriner kaydı, müsaitlikleri ve ara tablo kayıtları cascade ile silinir.
        var sonuc = await userManager.DeleteAsync(v.Kullanici);
        if (!sonuc.Succeeded)
        {
            TempData["Hata"] = "Hekim silinemedi: " + string.Join(", ", sonuc.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["Basari"] = $"{adSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Müsaitlik

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikFormModeli form)
    {
        var veteriner = await db.Veterinerler.Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == form.VeterinerId);
        if (veteriner is null) return NotFound();

        var hata = await MusaitlikHatasiAsync(form, veteriner);
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Details), new { id = form.VeterinerId });
        }

        veteriner.Musaitlikler.Add(new VeterinerMusaitlik
        {
            Gun = form.Gun,
            BaslangicSaati = form.BaslangicSaati!.Value,
            BitisSaati = form.BitisSaati!.Value
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{RandevuServisi.GunAdi(form.Gun)} {form.BaslangicSaati:HH\\:mm}-{form.BitisSaati:HH\\:mm} müsaitliği eklendi.";
        return RedirectToAction(nameof(Details), new { id = form.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var m = await db.VeterinerMusaitlikleri.FindAsync(id);
        if (m is null) return NotFound();
        db.VeterinerMusaitlikleri.Remove(m);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik aralığı silindi. (Mevcut randevular etkilenmez.)";
        return RedirectToAction(nameof(Details), new { id = m.VeterinerId });
    }

    // ------------------------------------------------------------------ Yardımcılar

    private async Task<string?> MusaitlikHatasiAsync(MusaitlikFormModeli f, Veteriner v)
    {
        if (f.BaslangicSaati is null || f.BitisSaati is null) return "Başlangıç ve bitiş saati zorunludur.";
        if (!Enum.IsDefined(f.Gun)) return "Geçersiz gün.";
        var (bas, bit) = (f.BaslangicSaati.Value, f.BitisSaati.Value);
        if (bit <= bas) return "Bitiş saati başlangıç saatinden sonra olmalıdır.";

        var klinik = await db.Klinikler.AsNoTracking().FirstAsync();
        if (bas < klinik.AcilisSaati || bit > klinik.KapanisSaati)
            return $"Müsaitlik klinik çalışma saatleri ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}) içinde olmalıdır.";
        if ((f.Gun == DayOfWeek.Saturday && !klinik.CumartesiAcik) || (f.Gun == DayOfWeek.Sunday && !klinik.PazarAcik))
            return $"Klinik {RandevuServisi.GunAdi(f.Gun)} günleri kapalı.";

        var cakisan = v.Musaitlikler.FirstOrDefault(m => m.Gun == f.Gun && bas < m.BitisSaati && m.BaslangicSaati < bit);
        if (cakisan is not null)
            return $"Bu aralık mevcut {RandevuServisi.GunAdi(f.Gun)} {cakisan.BaslangicSaati:HH\\:mm}-{cakisan.BitisSaati:HH\\:mm} aralığıyla çakışıyor.";
        return null;
    }

    private Task<Veteriner?> DetayliGetirAsync(int id) => db.Veterinerler
        .Include(v => v.Kullanici)
        .Include(v => v.UzmanlikAlanlari)
        .Include(v => v.Hizmetler)
        .Include(v => v.Musaitlikler)
        .FirstOrDefaultAsync(v => v.Id == id);

    private async Task<VeterinerFormModeli> SecenekleriDoldurAsync(VeterinerFormModeli f)
    {
        f.TumUzmanliklar = await db.UzmanlikAlanlari.OrderBy(u => u.Ad)
            .Select(u => new SelectListItem(u.Ad, u.Id.ToString(), f.UzmanlikIdleri.Contains(u.Id)))
            .ToListAsync();
        f.TumHizmetler = await db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new SelectListItem(h.Ad + (h.Aktif ? "" : " (pasif)"), h.Id.ToString(), f.HizmetIdleri.Contains(h.Id)))
            .ToListAsync();
        return f;
    }

    /// <summary>Pazartesi'den başlayan Türkçe gün listesi (select için).</summary>
    public static List<SelectListItem> GunListesi() =>
        new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
            .Select(g => new SelectListItem(RandevuServisi.GunAdi(g), ((int)g).ToString()))
            .ToList();
}
