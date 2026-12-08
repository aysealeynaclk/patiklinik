using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

/// <summary>
/// Randevu sayfaları. Uygunluk ve çakışma kuralları RandevuServisi'nde; bu controller sadece
/// formu hazırlar, servisi çağırır ve sonucu gösterir.
/// </summary>
[Authorize]
public class RandevularController(
    RandevuServisi randevular,
    EvcilHayvanServisi hayvanlar,
    ApplicationDbContext db,
    KlinikSaati saat) : Controller
{
    private KullaniciBaglami Ben => KullaniciBaglami.Olustur(User);

    // ------------------------------------------------------------------ Liste ve detay

    /// <param name="zaman">yaklasan (varsayılan) | gecmis | tumu</param>
    /// <param name="durum">İsteğe bağlı durum filtresi.</param>
    public async Task<IActionResult> Index(string zaman = "yaklasan", RandevuDurumu? durum = null)
    {
        var simdi = saat.Simdi;
        var sorgu = randevular.GorunurRandevular(Ben);

        sorgu = zaman switch
        {
            "gecmis" => sorgu.Where(r => r.BaslangicZamani < simdi),
            "tumu" => sorgu,
            _ => sorgu.Where(r => r.BaslangicZamani >= simdi)
        };
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);

        var liste = zaman == "yaklasan"
            ? await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync()
            : await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();

        ViewBag.Zaman = zaman;
        ViewBag.Durum = durum;
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await randevular.GetirAsync(Ben, id);
        return randevu is null ? NotFound() : View(randevu);
    }

    // ------------------------------------------------------------------ Randevu al

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create(int? hayvanId, int? hizmetId)
    {
        var form = new RandevuFormModeli
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = saat.Bugun.AddDays(1)
        };
        await SecenekleriDoldurAsync(form);
        if (form.Hayvanlar.Count == 0 && !Ben.AdminMi)
        {
            TempData["Hata"] = "Randevu alabilmek için önce evcil hayvanınızı eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvanlar");
        }
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create(RandevuFormModeli form)
    {
        if (ModelState.IsValid)
        {
            var istek = new RandevuOlusturIstegi(
                form.EvcilHayvanId!.Value, form.HizmetId!.Value, form.VeterinerId!.Value,
                form.Tarih!.Value.ToDateTime(form.Saat!.Value), form.SahipNotu);

            var sonuc = await randevular.OlusturAsync(Ben, istek);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Hekim onayladığında durumu 'Onaylandı' olarak görünecek.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
            }
            // Çakışma, hekimin çalışmadığı saat, geçmiş zaman vb. → formda uyarı olarak gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    /// <summary>
    /// AJAX: seçilen hizmet ve gün için hekim bazında boş saatler.
    /// GET /Randevular/UygunSaatler?hizmetId=1&amp;tarih=2026-12-09
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? veterinerId)
    {
        var sonuc = await randevular.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        if (!sonuc.Basarili)
            return sonuc.HataTuru == HataTuru.Bulunamadi
                ? NotFound(new { hata = sonuc.Hata })
                : BadRequest(new { hata = sonuc.Hata });

        return Json(new
        {
            tarih = tarih.ToString("yyyy-MM-dd"),
            gun = RandevuServisi.GunAdi(tarih.DayOfWeek),
            hekimler = sonuc.Veri!.Select(h => new
            {
                veterinerId = h.VeterinerId,
                veterinerAdi = h.VeterinerAdi,
                saatler = h.BosSaatler.Select(s => s.ToString("HH:mm"))
            })
        });
    }

    // ------------------------------------------------------------------ İptal

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.IptalEtAsync(Ben, id);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = "Randevu iptal edildi.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Hekim işlemleri

    /// <summary>Bekleyen randevuyu onaylar. Sadece randevunun hekimi veya Admin.</summary>
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public Task<IActionResult> Onayla(int id, string? donus) =>
        KararVerAsync(id, OnayKarari.Onayla, null, "Randevu onaylandı.", donus);

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public Task<IActionResult> Reddet(int id, string? redNedeni, string? donus) =>
        KararVerAsync(id, OnayKarari.Reddet, redNedeni, "Randevu reddedildi.", donus);

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuFormModeli form)
    {
        var randevu = await randevular.GetirAsync(Ben, id);
        if (randevu is null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Details), new { id });
        }

        var sonuc = await randevular.MuayeneNotuEkleAsync(Ben, id, new MuayeneNotuIstegi(form.Bulgular, form.Tedavi, form.Kilo));
        if (sonuc.HataTuru == HataTuru.YetkiYok) return Forbid();
        if (sonuc.Basarili) TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> KararVerAsync(int id, OnayKarari karar, string? redNedeni, string basariMesaji, string? donus)
    {
        // Önce görünürlük: başka hekimin randevusu için 404 (var olduğunu bile söylemeyiz).
        if (await randevular.GetirAsync(Ben, id) is null) return NotFound();

        var sonuc = await randevular.KararVerAsync(Ben, id, karar, redNedeni);
        if (sonuc.HataTuru == HataTuru.YetkiYok) return Forbid();
        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;

        // Hekim paneli gibi yerel bir sayfadan gelindiyse oraya dön (açık yönlendirme koruması).
        return !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus)
            ? LocalRedirect(donus)
            : RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Yardımcılar

    private async Task SecenekleriDoldurAsync(RandevuFormModeli form)
    {
        // Üye yalnızca kendi hayvanlarını görür; admin herkesinkini (sahip adıyla).
        form.Hayvanlar = (await hayvanlar.GorunurHayvanlar(Ben).OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new SelectListItem(
                Ben.AdminMi ? $"{h.Ad} ({h.Sahip?.AdSoyad})" : $"{h.Ad} ({h.Tur.GorunenAd()})",
                h.Id.ToString(), h.Id == form.EvcilHayvanId))
            .ToList();

        form.Hizmetler = await db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenegi(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync();

        form.Hekimler = await db.Veterinerler.Where(v => v.Aktif)
            .OrderBy(v => v.Kullanici!.Ad)
            .Select(v => new HekimSecenegi(v.Id, v.Unvan + " " + v.Kullanici!.Ad + " " + v.Kullanici.Soyad,
                v.Hizmetler.Select(h => h.Id).ToList()))
            .ToListAsync();
    }
}
