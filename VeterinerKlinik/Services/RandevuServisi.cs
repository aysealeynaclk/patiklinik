using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

/// <summary>
/// Randevu iş kurallarının TEK yeri. MVC sayfaları, REST API ve MCP araçları
/// randevuyla ilgili her şeyi bu sınıf üzerinden yapar:
///  - uygun saatlerin hesaplanması (hekim müsaitliği + klinik saatleri + mevcut randevular)
///  - çakışma kontrolü (hizmet süresi dahil)
///  - "Bekliyor" durumunda randevu oluşturma
///  - onay / red, iptal, muayene notu
///  - kim hangi randevuyu görebilir (yetkilendirme)
/// </summary>
public class RandevuServisi(ApplicationDbContext db, KlinikSaati saat)
{
    /// <summary>Boş saatler bu aralıklarla önerilir (09:00, 09:15, 09:30...).</summary>
    public const int SlotAraligiDakika = 15;

    /// <summary>Bu durumlardaki randevular hekimin takviminde yer kaplamaz.</summary>
    private static readonly RandevuDurumu[] PasifDurumlar = [RandevuDurumu.Reddedildi, RandevuDurumu.IptalEdildi];

    // ------------------------------------------------------------------ Sorgular

    /// <summary>
    /// Kullanıcının görmeye yetkili olduğu randevular. Admin hepsini, veteriner sadece
    /// kendisine ait olanları, üye sadece kendi hayvanlarının randevularını görür.
    /// IQueryable döndüğü için çağıran taraf üzerine LINQ filtresi ekleyebilir.
    /// </summary>
    public IQueryable<Randevu> GorunurRandevular(KullaniciBaglami k)
    {
        var sorgu = db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .AsQueryable();

        if (k.AdminMi) return sorgu;
        if (k.VeterinerMi) return sorgu.Where(r => r.Veteriner!.KullaniciId == k.Id);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == k.Id);
    }

    /// <summary>Yetkisi olmayan kullanıcı için null döner (adres çubuğunda id değiştirme koruması).</summary>
    public Task<Randevu?> GetirAsync(KullaniciBaglami k, int randevuId) =>
        GorunurRandevular(k).FirstOrDefaultAsync(r => r.Id == randevuId);

    // ------------------------------------------------------------------ Uygun saatler

    /// <summary>
    /// Seçilen gün ve hizmet için, o hizmeti verebilen her hekimin boş başlangıç saatlerini listeler.
    /// O gün hiç boş saati olmayan hekim listede yer almaz (REST API ve MCP bunu kullanır).
    /// </summary>
    public async Task<Sonuc<IReadOnlyList<UygunHekim>>> UygunSaatleriGetirAsync(
        int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
    {
        var gunler = await HekimGunleriniGetirAsync(hizmetId, tarih, veterinerId, haricRandevuId);
        if (!gunler.Basarili)
            return gunler.HataTuru == HataTuru.Bulunamadi
                ? Sonuc<IReadOnlyList<UygunHekim>>.Bulunamadi(gunler.Hata!)
                : Sonuc<IReadOnlyList<UygunHekim>>.Gecersiz(gunler.Hata!);

        return Sonuc<IReadOnlyList<UygunHekim>>.Tamam(gunler.Veri!
            .Select(h => new UygunHekim(h.VeterinerId, h.VeterinerAdi,
                h.Saatler.Where(s => s.DoluNedeni is null).Select(s => s.Baslangic).ToList()))
            .Where(h => h.BosSaatler.Count > 0)
            .ToList());
    }

    /// <summary>
    /// Seçilen hizmeti verebilen bütün hekimler ve o günkü saatleri; dolu saatler de listede kalır.
    /// Bir saat ancak [başlangıç, başlangıç + hizmet süresi) aralığının tamamı boşsa boş sayılır.
    /// </summary>
    public async Task<Sonuc<IReadOnlyList<HekimGunu>>> HekimGunleriniGetirAsync(
        int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
    {
        var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
            return Sonuc<IReadOnlyList<HekimGunu>>.Bulunamadi("Hizmet bulunamadı.");
        if (tarih < saat.Bugun)
            return Sonuc<IReadOnlyList<HekimGunu>>.Gecersiz("Geçmiş bir tarih için randevu alınamaz.");

        var klinik = await KlinikAsync();
        var gun = tarih.DayOfWeek;
        var klinikAcik = KlinikAcikMi(klinik, gun);

        var hekimler = await db.Veterinerler
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .OrderBy(v => v.Id)
            .Select(v => new
            {
                v.Id,
                Ad = v.Unvan + " " + v.Kullanici!.Ad + " " + v.Kullanici.Soyad,
                Uzmanliklar = v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                Araliklar = v.Musaitlikler.Where(m => m.Gun == gun)
                    .Select(m => new { m.BaslangicSaati, m.BitisSaati }).ToList()
            })
            .ToListAsync();

        var hekimIdleri = hekimler.Select(h => h.Id).ToList();
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        // O gün bu hekimlerin dolu olduğu aralıklar (tek sorguda).
        var doluAraliklar = await db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && r.Id != haricRandevuId // düzenlenen randevu kendi saatini dolu göstermesin
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi
                        && !PasifDurumlar.Contains(r.Durum))
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = saat.Simdi;
        var sonuc = new List<HekimGunu>();

        foreach (var hekim in hekimler)
        {
            var calisiyor = klinikAcik && hekim.Araliklar.Count > 0;
            var saatler = new SortedDictionary<DateTime, SaatDurumu>();
            foreach (var aralik in calisiyor ? hekim.Araliklar : [])
            {
                // Hekimin müsaitliği klinik çalışma saatlerinin dışına taşamaz.
                var bas = tarih.ToDateTime(Enbuyuk(aralik.BaslangicSaati, klinik.AcilisSaati));
                var bit = tarih.ToDateTime(Enkucuk(aralik.BitisSaati, klinik.KapanisSaati));

                for (var t = bas; t.AddMinutes(hizmet.SureDakika) <= bit; t = t.AddMinutes(SlotAraligiDakika))
                {
                    if (t <= simdi) continue;
                    var tBitis = t.AddMinutes(hizmet.SureDakika);
                    var dolu = doluAraliklar.FirstOrDefault(d =>
                        d.VeterinerId == hekim.Id && t < d.BitisZamani && d.BaslangicZamani < tBitis);

                    // Saat ya bir randevunun içindedir ya da işlem sonraki randevudan önce bitmez.
                    var neden = dolu is null ? null
                        : t >= dolu.BaslangicZamani
                            ? $"Hekimin {dolu.BaslangicZamani:HH\\:mm}-{dolu.BitisZamani:HH\\:mm} arası dolu."
                            : $"İşlem {hizmet.SureDakika} dk sürüyor; hekimin {dolu.BaslangicZamani:HH\\:mm} randevusuna yetişmez.";
                    saatler[t] = new SaatDurumu(t, neden);
                }
            }
            sonuc.Add(new HekimGunu(hekim.Id, hekim.Ad, hekim.Uzmanliklar, calisiyor, saatler.Values.ToList()));
        }

        return Sonuc<IReadOnlyList<HekimGunu>>.Tamam(sonuc);
    }

    // ------------------------------------------------------------------ Çakışma kontrolü

    /// <summary>
    /// Verilen hekim ve zaman aralığına randevu alınamıyorsa NEDENİNİ, alınabiliyorsa null döner.
    /// Kontrol sırası: klinik açık mı → hekim o saatte çalışıyor mu → başka randevuyla çakışıyor mu.
    /// </summary>
    public async Task<string?> UygunOlmamaNedeniAsync(
        int veterinerId, DateTime baslangic, int sureDakika, int? haricRandevuId = null)
    {
        var bitis = baslangic.AddMinutes(sureDakika);
        var tarih = DateOnly.FromDateTime(baslangic);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        if (bitis.Date != baslangic.Date)
            return "Randevu aynı gün içinde bitmelidir.";

        var klinik = await KlinikAsync();
        if (!KlinikAcikMi(klinik, baslangic.DayOfWeek))
            return $"Klinik {GunAdi(baslangic.DayOfWeek)} günleri kapalıdır.";
        if (basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            return $"Klinik {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet verir.";

        var araliklar = await db.VeterinerMusaitlikleri
            .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
            .ToListAsync();
        if (araliklar.Count == 0)
            return $"Hekim {GunAdi(baslangic.DayOfWeek)} günleri çalışmıyor.";
        if (!araliklar.Any(a => basSaat >= a.BaslangicSaati && bitSaat <= a.BitisSaati))
        {
            var saatler = string.Join(", ", araliklar.OrderBy(a => a.BaslangicSaati)
                .Select(a => $"{a.BaslangicSaati:HH\\:mm}-{a.BitisSaati:HH\\:mm}"));
            return $"Hekim bu saatte müsait değil. {GunAdi(baslangic.DayOfWeek)} müsaitlik saatleri: {saatler}. " +
                   $"(Hizmet süresi {sureDakika} dk olduğu için randevu {bitis:HH\\:mm}'e kadar sürer.)";
        }

        // Çakışma: iki aralık [a1,a2) ve [b1,b2) ancak a1 < b2 VE b1 < a2 ise çakışır.
        var cakisan = await db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && r.Id != haricRandevuId
                        && !PasifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < bitis && baslangic < r.BitisZamani)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();
        if (cakisan is not null)
            return $"Hekimin {cakisan.BaslangicZamani:dd.MM.yyyy HH\\:mm}-{cakisan.BitisZamani:HH\\:mm} " +
                   "arasında başka bir randevusu var. Lütfen farklı bir saat seçin.";

        return null;
    }

    // ------------------------------------------------------------------ Oluşturma

    /// <summary>Üyenin kendi hayvanı için "Bekliyor" durumunda randevu oluşturur.</summary>
    public async Task<Sonuc<Randevu>> OlusturAsync(KullaniciBaglami k, RandevuOlusturIstegi istek)
    {
        var (hata, plan) = await PlanlaAsync(k, istek);
        if (plan is null) return hata!;

        var randevu = new Randevu
        {
            EvcilHayvanId = plan.Hayvan.Id,
            VeterinerId = istek.VeterinerId,
            HizmetId = plan.Hizmet.Id,
            BaslangicZamani = plan.Baslangic,
            BitisZamani = plan.Baslangic.AddMinutes(plan.SureDakika),
            SureDakika = plan.SureDakika,   // hizmetin o anki süresi ve ücreti kopyalanır
            Ucret = plan.Hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = NotuTemizle(istek.SahipNotu),
            OlusturmaZamani = saat.Simdi
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    // ------------------------------------------------------------------ Düzenleme ve silme

    /// <summary>
    /// Hayvan sahibi (veya admin) henüz onaylanmamış randevusunu değiştirir. Oluşturmadaki bütün
    /// kontroller yeniden çalışır; randevu yalnızca kendisiyle çakışıyor sayılmaz.
    /// Hizmet değişmediyse ilk talepteki süre ve ücret korunur.
    /// </summary>
    public async Task<Sonuc<Randevu>> GuncelleAsync(KullaniciBaglami k, int randevuId, RandevuOlusturIstegi istek)
    {
        var randevu = await db.Randevular.Include(r => r.EvcilHayvan).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null || (!k.AdminMi && randevu.EvcilHayvan!.SahipId != k.Id))
            return Sonuc<Randevu>.Bulunamadi("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return Sonuc<Randevu>.Gecersiz("Sadece 'Bekliyor' durumundaki randevular düzenlenebilir.");

        var (hata, plan) = await PlanlaAsync(k, istek, randevu);
        if (plan is null) return hata!;

        if (randevu.HizmetId != plan.Hizmet.Id) randevu.Ucret = plan.Hizmet.Ucret;
        randevu.EvcilHayvanId = plan.Hayvan.Id;
        randevu.VeterinerId = istek.VeterinerId;
        randevu.HizmetId = plan.Hizmet.Id;
        randevu.BaslangicZamani = plan.Baslangic;
        randevu.BitisZamani = plan.Baslangic.AddMinutes(plan.SureDakika);
        randevu.SureDakika = plan.SureDakika;
        randevu.SahipNotu = NotuTemizle(istek.SahipNotu);

        await db.SaveChangesAsync();
        return Sonuc<Randevu>.Tamam(randevu);
    }

    /// <summary>
    /// Randevu kaydını kalıcı olarak siler (sadece Admin). Üyeler silmek yerine iptal eder.
    /// Tamamlanan randevu silinemez: muayene notu ve ciro raporu bu kayda bağlıdır.
    /// </summary>
    public async Task<Sonuc> SilAsync(KullaniciBaglami k, int randevuId)
    {
        if (!k.AdminMi) return Sonuc.YetkiYok("Randevu kaydını sadece Admin silebilir.");

        var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return Sonuc.Bulunamadi("Randevu bulunamadı.");
        if (randevu.Durum == RandevuDurumu.Tamamlandi)
            return Sonuc.Gecersiz("Tamamlanmış randevu silinemez; muayene notu ve ciro kaydı korunur.");

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    private sealed record RandevuPlani(EvcilHayvan Hayvan, Hizmet Hizmet, DateTime Baslangic, int SureDakika);

    /// <summary>
    /// Oluşturma ve düzenlemenin ortak kontrolleri: hayvan kullanıcının mı, hekim bu hizmeti veriyor mu,
    /// saat uygun mu, hayvanın aynı saatte başka randevusu var mı. Hata varsa Plan null döner.
    /// </summary>
    private async Task<(Sonuc<Randevu>? Hata, RandevuPlani? Plan)> PlanlaAsync(
        KullaniciBaglami k, RandevuOlusturIstegi istek, Randevu? duzenlenen = null)
    {
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId);
        // Başkasının hayvanı için "bulunamadı" deriz; hayvanın var olduğunu bile sızdırmayız.
        if (hayvan is null || (!k.AdminMi && hayvan.SahipId != k.Id))
            return (Sonuc<Randevu>.Bulunamadi("Evcil hayvan bulunamadı."), null);

        var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Id == istek.HizmetId && h.Aktif);
        if (hizmet is null)
            return (Sonuc<Randevu>.Bulunamadi("Hizmet bulunamadı."), null);

        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId && v.Aktif);
        if (veteriner is null)
            return (Sonuc<Randevu>.Bulunamadi("Veteriner bulunamadı."), null);
        if (veteriner.Hizmetler.All(h => h.Id != hizmet.Id))
            return (Sonuc<Randevu>.Gecersiz($"Seçilen hekim '{hizmet.Ad}' hizmetini vermiyor."), null);

        // Saniye/milisaniye kırıntılarını at (14:30:27 → 14:30).
        var baslangic = new DateTime(istek.BaslangicZamani.Year, istek.BaslangicZamani.Month,
            istek.BaslangicZamani.Day, istek.BaslangicZamani.Hour, istek.BaslangicZamani.Minute, 0);
        if (baslangic <= saat.Simdi)
            return (Sonuc<Randevu>.Gecersiz("Geçmiş bir zamana randevu alınamaz."), null);

        var sure = duzenlenen?.HizmetId == hizmet.Id ? duzenlenen.SureDakika : hizmet.SureDakika;
        var haricId = duzenlenen?.Id;

        var neden = await UygunOlmamaNedeniAsync(veteriner.Id, baslangic, sure, haricId);
        if (neden is not null)
            return (Sonuc<Randevu>.Gecersiz(neden), null);

        var bitis = baslangic.AddMinutes(sure);
        var hayvaninBaskaRandevusu = await db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == hayvan.Id && r.Id != haricId && !PasifDurumlar.Contains(r.Durum)
            && r.BaslangicZamani < bitis && baslangic < r.BitisZamani);
        if (hayvaninBaskaRandevusu)
            return (Sonuc<Randevu>.Gecersiz($"{hayvan.Ad} için bu saatlerde zaten bir randevu var."), null);

        return (null, new RandevuPlani(hayvan, hizmet, baslangic, sure));
    }

    private static string? NotuTemizle(string? not) => string.IsNullOrWhiteSpace(not) ? null : not.Trim();

    // ------------------------------------------------------------------ Onay / red / iptal / muayene

    /// <summary>Bekleyen randevuyu onaylar veya reddeder. Sadece Admin ya da randevunun hekimi yapabilir.</summary>
    public async Task<Sonuc> KararVerAsync(KullaniciBaglami k, int randevuId, OnayKarari karar, string? redNedeni = null)
    {
        var randevu = await db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return Sonuc.Bulunamadi("Randevu bulunamadı.");
        if (!HekimVeyaAdminMi(k, randevu))
            return Sonuc.YetkiYok("Bu randevu için karar verme yetkiniz yok.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return Sonuc.Gecersiz("Sadece 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");

        if (karar == OnayKarari.Onayla)
        {
            if (randevu.BaslangicZamani <= saat.Simdi)
                return Sonuc.Gecersiz("Zamanı geçmiş bir randevu onaylanamaz.");
            randevu.Durum = RandevuDurumu.Onaylandi;
            randevu.RedNedeni = null;
        }
        else
        {
            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = string.IsNullOrWhiteSpace(redNedeni) ? null : redNedeni.Trim();
        }

        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    /// <summary>Hayvan sahibi (veya admin) henüz gerçekleşmemiş randevusunu iptal eder.</summary>
    public async Task<Sonuc> IptalEtAsync(KullaniciBaglami k, int randevuId)
    {
        var randevu = await db.Randevular.Include(r => r.EvcilHayvan).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null || (!k.AdminMi && randevu.EvcilHayvan!.SahipId != k.Id))
            return Sonuc.Bulunamadi("Randevu bulunamadı.");
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return Sonuc.Gecersiz("Bu randevu iptal edilemez.");
        if (randevu.BaslangicZamani <= saat.Simdi)
            return Sonuc.Gecersiz("Zamanı gelmiş veya geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    /// <summary>
    /// Onaylanmış ve günü gelmiş randevu için hekim muayene notu girer; randevu "Tamamlandı" olur.
    /// Notta kilo girildiyse hayvanın güncel kilosu da güncellenir.
    /// </summary>
    public async Task<Sonuc> MuayeneNotuEkleAsync(KullaniciBaglami k, int randevuId, MuayeneNotuIstegi istek)
    {
        var randevu = await db.Randevular
            .Include(r => r.Veteriner)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return Sonuc.Bulunamadi("Randevu bulunamadı.");
        if (!HekimVeyaAdminMi(k, randevu))
            return Sonuc.YetkiYok("Sadece randevunun hekimi muayene notu girebilir.");
        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return Sonuc.Gecersiz("Muayene notu sadece onaylanmış randevulara girilebilir.");
        if (DateOnly.FromDateTime(randevu.BaslangicZamani) > saat.Bugun)
            return Sonuc.Gecersiz("Randevu günü gelmeden muayene notu girilemez.");
        if (string.IsNullOrWhiteSpace(istek.Bulgular))
            return Sonuc.Gecersiz("Bulgular boş olamaz.");

        randevu.MuayeneNotu = new MuayeneNotu
        {
            Bulgular = istek.Bulgular.Trim(),
            Tedavi = string.IsNullOrWhiteSpace(istek.Tedavi) ? null : istek.Tedavi.Trim(),
            Kilo = istek.Kilo,
            OlusturmaZamani = saat.Simdi
        };
        randevu.Durum = RandevuDurumu.Tamamlandi;
        if (istek.Kilo is > 0) randevu.EvcilHayvan!.Kilo = istek.Kilo.Value;

        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    // ------------------------------------------------------------------ Yardımcılar

    private static bool HekimVeyaAdminMi(KullaniciBaglami k, Randevu r) =>
        k.AdminMi || (k.VeterinerMi && r.Veteriner?.KullaniciId == k.Id);

    private async Task<Klinik> KlinikAsync() =>
        await db.Klinikler.AsNoTracking().FirstOrDefaultAsync() ?? new Klinik();

    private static bool KlinikAcikMi(Klinik klinik, DayOfWeek gun) => gun switch
    {
        DayOfWeek.Saturday => klinik.CumartesiAcik,
        DayOfWeek.Sunday => klinik.PazarAcik,
        _ => true
    };

    private static TimeOnly Enbuyuk(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Enkucuk(TimeOnly a, TimeOnly b) => a < b ? a : b;

    public static string GunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };
}
