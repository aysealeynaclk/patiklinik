using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

/// <summary>
/// Herkese açık klinik bilgileri: hizmetler, veterinerler ve belirli bir tarihte uygun hekimler.
/// Kişisel veri içermediği için giriş gerektirmez.
/// </summary>
[Route("api")]
[AllowAnonymous]
public class KlinikApiController(ApplicationDbContext db, RandevuServisi randevular) : ApiTemel
{
    /// <summary>GET /api/hizmetler?arama=muayene&amp;enFazlaUcret=1000&amp;siralama=ucret</summary>
    [HttpGet("hizmetler")]
    public async Task<ActionResult<IEnumerable<HizmetDto>>> Hizmetler(string? arama, decimal? enFazlaUcret, string? siralama)
    {
        var sorgu = db.Hizmetler.AsNoTracking().Where(h => h.Aktif);
        if (!string.IsNullOrWhiteSpace(arama)) sorgu = sorgu.Where(h => h.Ad.Contains(arama) || (h.Aciklama != null && h.Aciklama.Contains(arama)));
        if (enFazlaUcret is not null) sorgu = sorgu.Where(h => h.Ucret <= enFazlaUcret);
        sorgu = siralama switch
        {
            "ucret" => sorgu.OrderBy(h => h.Ucret),
            "sure" => sorgu.OrderBy(h => h.SureDakika),
            _ => sorgu.OrderBy(h => h.Ad)
        };
        return Ok((await sorgu.ToListAsync()).Select(HizmetDtoOlustur));
    }

    /// <summary>GET /api/hizmetler/3 — yoksa veya pasifse 404.</summary>
    [HttpGet("hizmetler/{id:int}")]
    public async Task<ActionResult<HizmetDto>> Hizmet(int id)
    {
        var h = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id && h.Aktif);
        return h is null ? BulunamadiCevabi("Hizmet bulunamadı.") : Ok(HizmetDtoOlustur(h));
    }

    /// <summary>GET /api/veterinerler?hizmetId=1&amp;uzmanlik=cerrahi</summary>
    [HttpGet("veterinerler")]
    public async Task<ActionResult<IEnumerable<VeterinerDto>>> Veterinerler(int? hizmetId, string? uzmanlik)
    {
        var sorgu = db.Veterinerler.AsNoTracking().Where(v => v.Aktif);
        if (hizmetId is not null) sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        if (!string.IsNullOrWhiteSpace(uzmanlik)) sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.Ad.Contains(uzmanlik)));

        var liste = await sorgu
            .OrderBy(v => v.Kullanici!.Ad).ThenBy(v => v.Kullanici!.Soyad)
            .Select(v => new VeterinerDto(
                v.Id, v.Kullanici!.Ad + " " + v.Kullanici.Soyad, v.Unvan, v.Biyografi,
                v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .ToListAsync();
        return Ok(liste);
    }

    /// <summary>
    /// Belirli bir tarihte, seçilen hizmeti verebilen ve boş saati olan hekimler.
    /// GET /api/veterinerler/uygun?hizmetId=1&amp;tarih=2026-12-10[&amp;saatSonra=14:00]
    /// Boş saati en çok olan hekim önce gelir. Geçmiş tarih → 400, hizmet yok → 404.
    /// </summary>
    [HttpGet("veterinerler/uygun")]
    public async Task<ActionResult<UygunHekimlerCevabi>> UygunHekimler([FromQuery] int hizmetId, [FromQuery] DateOnly tarih, [FromQuery] TimeOnly? saatSonra)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null) return BulunamadiCevabi("Hizmet bulunamadı.");

        var sonuc = await randevular.UygunSaatleriGetirAsync(hizmetId, tarih);
        if (!sonuc.Basarili) return Hata(sonuc);

        var hekimler = sonuc.Veri!
            .Select(h => new
            {
                h.VeterinerId, h.VeterinerAdi,
                Saatler = h.BosSaatler.Where(s => saatSonra == null || TimeOnly.FromDateTime(s) >= saatSonra)
                                      .Select(s => s.ToString("HH:mm")).ToList()
            })
            .Where(h => h.Saatler.Count > 0)
            .OrderByDescending(h => h.Saatler.Count).ThenBy(h => h.VeterinerAdi)
            .Select(h => new UygunHekimDto(h.VeterinerId, h.VeterinerAdi, h.Saatler.Count, h.Saatler.FirstOrDefault(), h.Saatler))
            .ToList();

        return Ok(new UygunHekimlerCevabi(tarih.ToString("yyyy-MM-dd"), RandevuServisi.GunAdi(tarih.DayOfWeek),
            HizmetDtoOlustur(hizmet), hekimler));
    }
}
