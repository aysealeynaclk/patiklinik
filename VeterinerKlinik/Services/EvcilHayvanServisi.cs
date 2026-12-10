using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

/// <summary>
/// Evcil hayvan ve aşı kayıtlarının iş kuralları. En önemli görevi yetkilendirme:
/// bir üye, adres çubuğunda id değiştirse bile başka birinin hayvanını göremez/değiştiremez.
/// </summary>
public class EvcilHayvanServisi(ApplicationDbContext db, KlinikSaati saat)
{
    /// <summary>Aşı dozu bu kadar gün içindeyse "yaklaşan" sayılır.</summary>
    public const int YaklasanGunSayisi = 60;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// Kullanıcının görebildiği hayvanlar: Admin hepsini, veteriner kendisinden randevu
    /// almış hayvanları, üye yalnızca kendi hayvanlarını görür.
    /// </summary>
    public IQueryable<EvcilHayvan> GorunurHayvanlar(KullaniciBaglami k)
    {
        var sorgu = db.EvcilHayvanlar.Include(h => h.Sahip).AsQueryable();
        if (k.AdminMi) return sorgu;
        if (k.VeterinerMi)
            return sorgu.Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == k.Id));
        return sorgu.Where(h => h.SahipId == k.Id);
    }

    /// <summary>Yetkisiz erişimde null döner; çağıran taraf 404 gösterir.</summary>
    public Task<EvcilHayvan?> GetirAsync(KullaniciBaglami k, int id) =>
        GorunurHayvanlar(k)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);

    // ------------------------------------------------------------------ Hayvan CRUD

    /// <summary>Üye kendi adına hayvan ekler (SahipId her zaman oturumdaki kullanıcıdır; formdan alınmaz).</summary>
    public async Task<Sonuc<EvcilHayvan>> EkleAsync(KullaniciBaglami k, EvcilHayvan hayvan)
    {
        if (!k.AdminMi || string.IsNullOrEmpty(hayvan.SahipId))
            hayvan.SahipId = k.Id;

        var hata = HayvanDogrula(hayvan);
        if (hata is not null) return Sonuc<EvcilHayvan>.Gecersiz(hata);

        hayvan.Id = 0;
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return Sonuc<EvcilHayvan>.Tamam(hayvan);
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami k, int id, EvcilHayvan yeni)
    {
        var hayvan = await DuzenlenebilirHayvanAsync(k, id);
        if (hayvan is null) return Sonuc.Bulunamadi("Evcil hayvan bulunamadı.");

        var hata = HayvanDogrula(yeni);
        if (hata is not null) return Sonuc.Gecersiz(hata);

        // Sadece izin verilen alanlar kopyalanır (overposting koruması: SahipId değiştirilemez).
        hayvan.Ad = yeni.Ad.Trim();
        hayvan.Tur = yeni.Tur;
        hayvan.Irk = yeni.Irk?.Trim();
        hayvan.Cinsiyet = yeni.Cinsiyet;
        hayvan.DogumTarihi = yeni.DogumTarihi;
        hayvan.Kilo = yeni.Kilo;
        if (yeni.FotografYolu is not null) hayvan.FotografYolu = yeni.FotografYolu;

        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami k, int id)
    {
        var hayvan = await DuzenlenebilirHayvanAsync(k, id);
        if (hayvan is null) return Sonuc.Bulunamadi("Evcil hayvan bulunamadı.");
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return Sonuc.Gecersiz($"{hayvan.Ad} adına kayıtlı randevular olduğu için silinemez.");

        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları cascade ile silinir
        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    // ------------------------------------------------------------------ Aşı kayıtları

    /// <summary>Aşı kaydını sahibi, admin veya hayvanı muayene eden hekim girebilir.</summary>
    public async Task<Sonuc<AsiKaydi>> AsiEkleAsync(KullaniciBaglami k, int hayvanId, AsiKaydi asi)
    {
        var hayvan = await GorunurHayvanlar(k).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null) return Sonuc<AsiKaydi>.Bulunamadi("Evcil hayvan bulunamadı.");

        var hata = AsiDogrula(asi, hayvan);
        if (hata is not null) return Sonuc<AsiKaydi>.Gecersiz(hata);

        asi.Id = 0;
        asi.EvcilHayvanId = hayvan.Id;
        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        return Sonuc<AsiKaydi>.Tamam(asi);
    }

    public async Task<Sonuc> AsiGuncelleAsync(KullaniciBaglami k, int asiId, AsiKaydi yeni)
    {
        var asi = await AsiGetirAsync(k, asiId);
        if (asi is null) return Sonuc.Bulunamadi("Aşı kaydı bulunamadı.");

        var hata = AsiDogrula(yeni, asi.EvcilHayvan!);
        if (hata is not null) return Sonuc.Gecersiz(hata);

        asi.AsiAdi = yeni.AsiAdi.Trim();
        asi.YapilmaTarihi = yeni.YapilmaTarihi;
        asi.SonrakiDozTarihi = yeni.SonrakiDozTarihi;
        asi.Notlar = yeni.Notlar?.Trim();
        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    public async Task<Sonuc> AsiSilAsync(KullaniciBaglami k, int asiId)
    {
        var asi = await AsiGetirAsync(k, asiId);
        if (asi is null) return Sonuc.Bulunamadi("Aşı kaydı bulunamadı.");
        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        return Sonuc.Tamam();
    }

    // ------------------------------------------------------------------ Aşı takvimi

    /// <summary>Bir hayvanın geçmiş aşılarını, yaklaşan ve geciken dozlarını döner.</summary>
    public async Task<Sonuc<AsiTakvimi>> AsiTakvimiAsync(KullaniciBaglami k, int hayvanId)
    {
        var hayvan = await GetirAsync(k, hayvanId);
        return hayvan is null
            ? Sonuc<AsiTakvimi>.Bulunamadi("Evcil hayvan bulunamadı.")
            : Sonuc<AsiTakvimi>.Tamam(TakvimOlustur(hayvan));
    }

    /// <summary>
    /// MCP aracı için: hayvanı ADIYLA bulur ("Pamuk'un aşısı ne zaman?"). Arama yalnızca
    /// kullanıcının görebildiği hayvanlar arasında, Türkçe büyük/küçük harf duyarsız yapılır.
    /// </summary>
    public async Task<Sonuc<AsiTakvimi>> AsiTakvimiAdIleAsync(KullaniciBaglami k, string hayvanAdi)
    {
        var aranan = (hayvanAdi ?? "").Trim();
        if (aranan.Length == 0) return Sonuc<AsiTakvimi>.Gecersiz("Hayvan adı boş olamaz.");

        // SQLite'ın lower() fonksiyonu Türkçe harfleri (İ/ı, Ş/ş) doğru çevirmediği için
        // karşılaştırma bellekte tr-TR kültürüyle yapılır; liste zaten kullanıcının hayvanlarıyla sınırlı.
        var hayvanlar = await GorunurHayvanlar(k).Include(h => h.AsiKayitlari).ToListAsync();
        var eslesenler = hayvanlar
            .Where(h => string.Compare(h.Ad, aranan, Tr, CompareOptions.IgnoreCase) == 0)
            .ToList();

        if (eslesenler.Count == 0)
        {
            return Sonuc<AsiTakvimi>.Bulunamadi(hayvanlar.Count == 0
                ? "Kayıtlı evcil hayvanınız yok."
                : $"'{aranan}' adında bir hayvan bulunamadı. Hayvanlarınız: {string.Join(", ", hayvanlar.Select(h => h.Ad))}.");
        }
        if (eslesenler.Count > 1)
            return Sonuc<AsiTakvimi>.Gecersiz($"'{aranan}' adında {eslesenler.Count} hayvan var; lütfen hayvan id'si ile sorgulayın.");

        return Sonuc<AsiTakvimi>.Tamam(TakvimOlustur(eslesenler[0]));
    }

    private AsiTakvimi TakvimOlustur(EvcilHayvan hayvan)
    {
        var bugun = saat.Bugun;
        var sinir = bugun.AddDays(YaklasanGunSayisi);
        static AsiBilgisi Donustur(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, a.Notlar);

        var gecmis = hayvan.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).Select(Donustur).ToList();
        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= sinir)
            .OrderBy(a => a.SonrakiDozTarihi).Select(Donustur).ToList();
        var geciken = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi < bugun)
            .OrderBy(a => a.SonrakiDozTarihi).Select(Donustur).ToList();

        return new AsiTakvimi(hayvan.Id, hayvan.Ad, gecmis, yaklasan, geciken);
    }

    // ------------------------------------------------------------------ Yardımcılar

    /// <summary>Hayvan bilgilerini sadece sahibi veya admin değiştirebilir (veteriner değiştiremez).</summary>
    private Task<EvcilHayvan?> DuzenlenebilirHayvanAsync(KullaniciBaglami k, int id) =>
        db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && (k.AdminMi || h.SahipId == k.Id));

    /// <summary>Kullanıcının görebildiği bir hayvana ait aşı kaydını döner (yoksa null → 404).</summary>
    public async Task<AsiKaydi?> AsiGetirAsync(KullaniciBaglami k, int asiId)
    {
        var gorunurIdler = GorunurHayvanlar(k).Select(h => h.Id);
        return await db.AsiKayitlari.Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId && gorunurIdler.Contains(a.EvcilHayvanId));
    }

    private string? HayvanDogrula(EvcilHayvan h)
    {
        if (string.IsNullOrWhiteSpace(h.Ad)) return "Hayvanın adı zorunludur.";
        if (h.DogumTarihi > saat.Bugun) return "Doğum tarihi gelecekte olamaz.";
        if (h.DogumTarihi < saat.Bugun.AddYears(-60)) return "Doğum tarihi çok eski görünüyor.";
        if (h.Kilo <= 0) return "Kilo sıfırdan büyük olmalıdır.";
        return null;
    }

    private string? AsiDogrula(AsiKaydi a, EvcilHayvan hayvan)
    {
        if (string.IsNullOrWhiteSpace(a.AsiAdi)) return "Aşı adı zorunludur.";
        if (a.YapilmaTarihi > saat.Bugun) return "Aşının yapıldığı tarih gelecekte olamaz.";
        if (a.YapilmaTarihi < hayvan.DogumTarihi) return "Aşı tarihi hayvanın doğum tarihinden önce olamaz.";
        if (a.SonrakiDozTarihi is not null && a.SonrakiDozTarihi <= a.YapilmaTarihi)
            return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
        return null;
    }
}
