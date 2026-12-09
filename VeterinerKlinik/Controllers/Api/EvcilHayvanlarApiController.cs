using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

/// <summary>
/// Evcil hayvanlar ve aşı geçmişi. Üye yalnızca kendi hayvanlarını, veteriner kendi hastalarını,
/// admin hepsini görür (EvcilHayvanServisi.GorunurHayvanlar). Başkasının hayvanı → 404.
/// </summary>
[Route("api/evcil-hayvanlar")]
[Authorize]
public class EvcilHayvanlarApiController(EvcilHayvanServisi hayvanlar, KlinikSaati saat) : ApiTemel
{
    /// <summary>GET /api/evcil-hayvanlar?tur=Kedi&amp;arama=pam&amp;geciken=true</summary>
    /// <param name="geciken">true ise sadece dozu gecikmiş aşısı olan hayvanlar.</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EvcilHayvanDto>>> Liste(HayvanTuru? tur, string? arama, bool? geciken)
    {
        var bugun = saat.Bugun;
        var sorgu = hayvanlar.GorunurHayvanlar(Ben).AsNoTracking();
        if (tur is not null) sorgu = sorgu.Where(h => h.Tur == tur);
        if (!string.IsNullOrWhiteSpace(arama)) sorgu = sorgu.Where(h => h.Ad.Contains(arama) || (h.Irk != null && h.Irk.Contains(arama)));
        if (geciken == true) sorgu = sorgu.Where(h => h.AsiKayitlari.Any(a => a.SonrakiDozTarihi < bugun));

        var liste = await sorgu.OrderBy(h => h.Ad).ToListAsync();
        return Ok(liste.Select(h => HayvanDto(h, bugun)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EvcilHayvanDto>> Getir(int id)
    {
        var h = await hayvanlar.GetirAsync(Ben, id);
        return h is null ? BulunamadiCevabi("Evcil hayvan bulunamadı.") : Ok(HayvanDto(h, saat.Bugun));
    }

    /// <summary>
    /// Aşı geçmişi ve yaklaşan dozlar. GET /api/evcil-hayvanlar/1/asilar?gun=60
    /// gun: kaç gün içindeki dozlar "yaklaşan" sayılsın (1-365, varsayılan 60).
    /// </summary>
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id, int gun = EvcilHayvanServisi.YaklasanGunSayisi)
    {
        if (gun is < 1 or > 365) return Hata(HataTuru.Gecersiz, "gun 1 ile 365 arasında olmalıdır.");

        var h = await hayvanlar.GetirAsync(Ben, id);
        if (h is null) return BulunamadiCevabi("Evcil hayvan bulunamadı.");

        var bugun = saat.Bugun;
        var sinir = bugun.AddDays(gun);
        var asilar = h.AsiKayitlari.Select(a => AsiDtoOlustur(a, bugun, sinir)).ToList();

        return Ok(new AsiTakvimiDto(h.Id, h.Ad, asilar.Count,
            Geciken: asilar.Where(a => a.Durum == "Gecikti").OrderBy(a => a.SonrakiDozTarihi).ToList(),
            Yaklasan: asilar.Where(a => a.Durum == "Yaklaşıyor").OrderBy(a => a.SonrakiDozTarihi).ToList(),
            Gecmis: asilar.OrderByDescending(a => a.YapilmaTarihi).ToList()));
    }

    private static AsiDto AsiDtoOlustur(AsiKaydi a, DateOnly bugun, DateOnly sinir)
    {
        int? kalan = a.SonrakiDozTarihi is { } doz ? doz.DayNumber - bugun.DayNumber : null;
        var durum = a.SonrakiDozTarihi switch
        {
            null => "Tek doz",
            var d when d < bugun => "Gecikti",
            var d when d <= sinir => "Yaklaşıyor",
            _ => "Planlandı"
        };
        return new AsiDto(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, kalan, durum, a.Notlar);
    }

    private EvcilHayvanDto HayvanDto(EvcilHayvan h, DateOnly bugun) => new(
        h.Id, h.Ad, h.Tur.GorunenAd(), h.Irk, h.Cinsiyet?.GorunenAd(), h.DogumTarihi,
        Yardimcilar.YasMetni(h.DogumTarihi, bugun), h.Kilo, h.FotografYolu,
        Ben.AdminMi || Ben.VeterinerMi ? h.Sahip?.AdSoyad : null);
}
