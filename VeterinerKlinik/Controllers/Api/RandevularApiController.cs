using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

/// <summary>
/// Randevular. Liste her zaman RandevuServisi.GorunurRandevular üzerinden gelir:
/// üye kendi hayvanlarının, veteriner kendisinin randevularını görür; admin hepsini.
/// </summary>
[Route("api/randevular")]
[Authorize]
public class RandevularApiController(RandevuServisi randevular) : ApiTemel
{
    /// <summary>
    /// GET /api/randevular?durum=Bekliyor&amp;baslangic=2026-12-01&amp;bitis=2026-12-31&amp;veterinerId=1&amp;evcilHayvanId=2&amp;hizmetId=1
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RandevuDto>>> Liste(
        RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis, int? veterinerId, int? evcilHayvanId, int? hizmetId)
    {
        if (baslangic > bitis) return Hata(HataTuru.Gecersiz, "baslangic, bitis tarihinden sonra olamaz.");

        var sorgu = randevular.GorunurRandevular(Ben).AsNoTracking();
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic is not null) { var b = baslangic.Value.ToDateTime(TimeOnly.MinValue); sorgu = sorgu.Where(r => r.BaslangicZamani >= b); }
        if (bitis is not null) { var s = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); sorgu = sorgu.Where(r => r.BaslangicZamani < s); }
        if (veterinerId is not null) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        if (evcilHayvanId is not null) sorgu = sorgu.Where(r => r.EvcilHayvanId == evcilHayvanId);
        if (hizmetId is not null) sorgu = sorgu.Where(r => r.HizmetId == hizmetId);

        var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
        return Ok(liste.Select(RandevuDtoOlustur));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await randevular.GetirAsync(Ben, id);
        return r is null ? BulunamadiCevabi("Randevu bulunamadı.") : Ok(RandevuDtoOlustur(r));
    }

    /// <summary>
    /// POST /api/randevular — "Bekliyor" durumunda randevu oluşturur.
    /// 201 + Location başlığı; çakışma / uygun olmayan saat → 400; başkasının hayvanı → 404.
    /// </summary>
    [HttpPost, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    [ProducesResponseType<RandevuDto>(201), ProducesResponseType(400), ProducesResponseType(404)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        var sonuc = await randevular.OlusturAsync(Ben, new RandevuOlusturIstegi(
            istek.EvcilHayvanId!.Value, istek.HizmetId!.Value, istek.VeterinerId!.Value,
            istek.BaslangicZamani!.Value, istek.SahipNotu));
        if (!sonuc.Basarili) return Hata(sonuc);

        var olusan = await randevular.GetirAsync(Ben, sonuc.Veri!.Id);
        return CreatedAtAction(nameof(Getir), new { id = olusan!.Id }, RandevuDtoOlustur(olusan));
    }

    /// <summary>PUT /api/randevular/5 — bekleyen randevuyu günceller; gövde POST ile aynıdır. 200 + güncel kayıt.</summary>
    [HttpPut("{id:int}"), Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<ActionResult<RandevuDto>> Guncelle(int id, RandevuOlusturDto istek)
    {
        var sonuc = await randevular.GuncelleAsync(Ben, id, new RandevuOlusturIstegi(
            istek.EvcilHayvanId!.Value, istek.HizmetId!.Value, istek.VeterinerId!.Value,
            istek.BaslangicZamani!.Value, istek.SahipNotu));
        if (!sonuc.Basarili) return Hata(sonuc);

        return Ok(RandevuDtoOlustur((await randevular.GetirAsync(Ben, id))!));
    }

    /// <summary>DELETE /api/randevular/5 — kaydı kalıcı siler (Admin). 204; tamamlanmış randevu için 400.</summary>
    [HttpDelete("{id:int}"), Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await randevular.SilAsync(Ben, id);
        return sonuc.Basarili ? NoContent() : Hata(sonuc);
    }

    /// <summary>POST /api/randevular/5/iptal — 204; iptal edilemiyorsa 400.</summary>
    [HttpPost("{id:int}/iptal"), Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.IptalEtAsync(Ben, id);
        return sonuc.Basarili ? NoContent() : Hata(sonuc);
    }

    /// <summary>PUT /api/randevular/5/karar  {"karar":"Onayla"} veya {"karar":"Reddet","redNedeni":"..."}</summary>
    [HttpPut("{id:int}/karar"), Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public async Task<IActionResult> Karar(int id, RandevuKararDto istek)
    {
        // Başka hekimin randevusu: önce görünürlük kontrolü → 404 (varlığını sızdırmamak için).
        if (await randevular.GetirAsync(Ben, id) is null) return BulunamadiCevabi("Randevu bulunamadı.");
        var sonuc = await randevular.KararVerAsync(Ben, id, istek.KararDegeri(), istek.RedNedeni);
        return sonuc.Basarili ? NoContent() : Hata(sonuc);
    }
}

/// <summary>Yönetim raporları (sadece Admin).</summary>
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(ApplicationDbContext db, KlinikSaati saat) : ApiTemel
{
    /// <summary>
    /// Hizmet türüne göre randevu sayıları ve ciro.
    /// GET /api/raporlar/hizmetler?baslangic=2026-12-01&amp;bitis=2026-12-31
    /// Ciro yalnızca "Tamamlandı" randevuların, randevu anında kopyalanan ücretinden hesaplanır.
    /// Tarih verilmezse içinde bulunulan ay kullanılır.
    /// </summary>
    [HttpGet("hizmetler")]
    public async Task<ActionResult<HizmetRaporuCevabi>> HizmetRaporu(DateOnly? baslangic, DateOnly? bitis)
    {
        var bugun = saat.Bugun;
        var bas = baslangic ?? new DateOnly(bugun.Year, bugun.Month, 1);
        var bit = bitis ?? bas.AddMonths(1).AddDays(-1);
        if (bas > bit) return Hata(HataTuru.Gecersiz, "baslangic, bitis tarihinden sonra olamaz.");
        if (bit.DayNumber - bas.DayNumber > 366) return Hata(HataTuru.Gecersiz, "Rapor aralığı en fazla 1 yıl olabilir.");

        var basZ = bas.ToDateTime(TimeOnly.MinValue);
        var bitZ = bit.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // 1) Filtreleme veritabanında (LINQ to Entities)...
        var satirlar = await db.Randevular.AsNoTracking()
            .Where(r => r.BaslangicZamani >= basZ && r.BaslangicZamani < bitZ)
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        // 2) ...gruplama ve toplamlar bellekte (SQLite decimal SUM desteklemediği için).
        var hizmetler = satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g =>
            {
                var tamamlanan = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).ToList();
                return new HizmetOzetiDto(
                    g.Key.HizmetId, g.Key.HizmetAdi,
                    RandevuSayisi: g.Count(),
                    Bekleyen: g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                    Onaylanan: g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                    Tamamlanan: tamamlanan.Count,
                    IptalVeyaRed: g.Count(r => r.Durum is RandevuDurumu.IptalEdildi or RandevuDurumu.Reddedildi),
                    Ciro: tamamlanan.Sum(r => r.Ucret),
                    OrtalamaUcret: tamamlanan.Count == 0 ? 0 : Math.Round(tamamlanan.Average(r => r.Ucret), 2));
            })
            .OrderByDescending(h => h.Ciro).ThenByDescending(h => h.RandevuSayisi)
            .ToList();

        return Ok(new HizmetRaporuCevabi(bas, bit, satirlar.Count, hizmetler.Sum(h => h.Ciro), hizmetler));
    }
}
