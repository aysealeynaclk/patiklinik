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
            var sonuc = await randevular.OlusturAsync(Ben, IstekOlustur(form));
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

    // ------------------------------------------------------------------ Düzenle ve sil

    /// <summary>Bekleyen randevuyu düzenleme formu. Başkasının randevusu için 404.</summary>
    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await randevular.GetirAsync(Ben, id);
        if (r is null) return NotFound();
        if (r.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Saati geçmiş talepte eski saat seçili gelmez; kullanıcı yarından itibaren yeni saat seçer.
        var gecmis = r.BaslangicZamani <= saat.Simdi;
        var form = new RandevuFormModeli
        {
            DuzenlenenId = id,
            EvcilHayvanId = r.EvcilHayvanId,
            HizmetId = r.HizmetId,
            Tarih = gecmis ? saat.Bugun.AddDays(1) : DateOnly.FromDateTime(r.BaslangicZamani),
            VeterinerId = gecmis ? null : r.VeterinerId,
            Saat = gecmis ? null : TimeOnly.FromDateTime(r.BaslangicZamani),
            SahipNotu = r.SahipNotu
        };
        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id, RandevuFormModeli form)
    {
        if (await randevular.GetirAsync(Ben, id) is null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await randevular.GuncelleAsync(Ben, id, IstekOlustur(form));
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        form.DuzenlenenId = id;
        await SecenekleriDoldurAsync(form);
        return View(form);
    }

    /// <summary>Silme onay sayfası. Kalıcı silme yalnızca Admin'e açıktır; üyeler iptal eder.</summary>
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await randevular.GetirAsync(Ben, id);
        return r is null ? NotFound() : View(r);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await randevular.SilAsync(Ben, id);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["Basari"] = $"#{id} numaralı randevu silindi.";
        return RedirectToAction(nameof(Index), new { zaman = "tumu" });
    }

    /// <summary>
    /// AJAX: seçilen hizmeti veren hekimler ve o günkü saatleri (dolu olanlar nedeniyle birlikte).
    /// GET /Randevular/UygunSaatler?hizmetId=1&amp;tarih=2026-12-09
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? duzenlenenId)
    {
        // Düzenlenen randevunun kendi saati boş sayılır; ama yalnızca kullanıcının görebildiği randevu için.
        if (duzenlenenId is { } d && await randevular.GetirAsync(Ben, d) is null) duzenlenenId = null;

        var sonuc = await randevular.HekimGunleriniGetirAsync(hizmetId, tarih, haricRandevuId: duzenlenenId);
        if (!sonuc.Basarili)
            return sonuc.HataTuru == HataTuru.Bulunamadi
                ? NotFound(new { hata = sonuc.Hata })
                : BadRequest(new { hata = sonuc.Hata });

        return Json(new
        {
            tarih = tarih.ToString("yyyy-MM-dd"),
            gun = RandevuServisi.GunAdi(tarih.DayOfWeek),
            sureDakika = await db.Hizmetler.Where(h => h.Id == hizmetId).Select(h => h.SureDakika).FirstAsync(),
            hekimler = sonuc.Veri!.Select(h => new
            {
                veterinerId = h.VeterinerId,
                veterinerAdi = h.VeterinerAdi,
                uzmanlik = string.Join(", ", h.Uzmanliklar),
                calisiyor = h.Calisiyor,
                bosSayisi = h.Saatler.Count(s => s.DoluNedeni is null),
                saatler = h.Saatler.Select(s => new { saat = s.Baslangic.ToString("HH:mm"), doluNedeni = s.DoluNedeni })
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

    private static RandevuOlusturIstegi IstekOlustur(RandevuFormModeli form) => new(
        form.EvcilHayvanId!.Value, form.HizmetId!.Value, form.VeterinerId!.Value,
        form.Tarih!.Value.ToDateTime(form.Saat!.Value), form.SahipNotu);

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
    }
}
