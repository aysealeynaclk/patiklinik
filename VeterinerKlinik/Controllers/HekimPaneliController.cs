using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

/// <summary>
/// Veterinerin günlük çalışma ekranı: bugünkü randevular, onay bekleyen talepler,
/// muayene notu girilecek randevular ve haftalık çalışma saatleri.
/// Randevular RandevuServisi.GorunurRandevular ile alındığı için hekim yalnızca kendi randevularını görür.
/// </summary>
[Authorize(Roles = Roller.Veteriner)]
public class HekimPaneliController(RandevuServisi randevular, ApplicationDbContext db, KlinikSaati saat) : Controller
{
    public async Task<IActionResult> Index()
    {
        var ben = KullaniciBaglami.Olustur(User);
        var hekim = await db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.KullaniciId == ben.Id);
        if (hekim is null) return NotFound();

        var simdi = saat.Simdi;
        var bugunBasi = saat.Bugun.ToDateTime(TimeOnly.MinValue);
        var yarinBasi = bugunBasi.AddDays(1);
        var benimkiler = randevular.GorunurRandevular(ben);

        var model = new HekimPaneliModeli
        {
            Hekim = hekim,
            Bugun = await benimkiler
                .Where(r => r.BaslangicZamani >= bugunBasi && r.BaslangicZamani < yarinBasi
                            && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync(),
            Bekleyenler = await benimkiler
                .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync(),
            // Günü gelmiş/geçmiş ama notu girilmemiş onaylı randevular
            NotBekleyenler = await benimkiler
                .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani < bugunBasi)
                .OrderBy(r => r.BaslangicZamani).ToListAsync(),
            YaklasanOnaylilar = await benimkiler
                .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani >= yarinBasi)
                .OrderBy(r => r.BaslangicZamani).Take(10).ToListAsync(),
            BuAyTamamlanan = await benimkiler.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi
                && r.BaslangicZamani.Year == simdi.Year && r.BaslangicZamani.Month == simdi.Month)
        };
        return View(model);
    }
}

public class HekimPaneliModeli
{
    public required Veteriner Hekim { get; init; }
    public List<Randevu> Bugun { get; init; } = [];
    public List<Randevu> Bekleyenler { get; init; } = [];
    public List<Randevu> NotBekleyenler { get; init; } = [];
    public List<Randevu> YaklasanOnaylilar { get; init; } = [];
    public int BuAyTamamlanan { get; init; }
}
