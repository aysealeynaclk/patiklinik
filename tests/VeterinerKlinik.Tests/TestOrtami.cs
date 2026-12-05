using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Tests;

/// <summary>Testlerde "şu an"ı sabitlemek için sahte saat.</summary>
public class SabitSaat(DateTimeOffset utc) : TimeProvider
{
    public DateTimeOffset Zaman { get; set; } = utc;
    public override DateTimeOffset GetUtcNow() => Zaman;
}

/// <summary>
/// Her test için bellekte (in-memory) gerçek bir SQLite veritabanı kurar.
/// "Şu an" = 7 Aralık 2026 Pazartesi 08:00 (İstanbul). Örnek veri:
///  - Dr. Elif: Pazartesi 09:00-17:00 çalışır, Genel Muayene (30 dk) ve Kısırlaştırma (120 dk) verir.
///  - Dr. Mert: Pazartesi 09:00-17:00 çalışır, Genel Muayene verir.
///  - Ayşe (üye): Pamuk (kedi). Ali (üye): Boncuk (köpek).
/// </summary>
public sealed class TestOrtami : IDisposable
{
    public static readonly DateOnly Pazartesi = new(2026, 12, 7);
    public const int GenelMuayene = 1;   // HasData: 30 dk, 750 TL
    public const int Kisirlastirma = 3;  // HasData: 120 dk

    private readonly SqliteConnection _baglanti;
    public ApplicationDbContext Db { get; }
    public SabitSaat Saat { get; }
    public RandevuServisi Randevular { get; }
    public EvcilHayvanServisi Hayvanlar { get; }

    public KullaniciBaglami Ayse { get; } = new("ayse", false, false);
    public KullaniciBaglami Ali { get; } = new("ali", false, false);
    public KullaniciBaglami DrElif { get; } = new("elif", false, true);
    public KullaniciBaglami DrMert { get; } = new("mert", false, true);
    public KullaniciBaglami Admin { get; } = new("admin", true, false);

    public int ElifId { get; }
    public int MertId { get; }
    public int PamukId { get; }
    public int BoncukId { get; }

    public TestOrtami()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        Db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_baglanti).Options);
        Db.Database.EnsureCreated(); // HasData: klinik (09-18), hizmetler, uzmanlıklar

        // İstanbul UTC+3: 08:00 yerel = 05:00 UTC
        Saat = new SabitSaat(new DateTimeOffset(2026, 12, 7, 5, 0, 0, TimeSpan.Zero));
        var klinikSaati = new KlinikSaati(Saat);
        Randevular = new RandevuServisi(Db, klinikSaati);
        Hayvanlar = new EvcilHayvanServisi(Db, klinikSaati);

        foreach (var (id, ad) in new[] { ("ayse", "Ayşe"), ("ali", "Ali"), ("elif", "Elif"), ("mert", "Mert"), ("admin", "Admin") })
            Db.Users.Add(new ApplicationUser { Id = id, UserName = id, Email = $"{id}@test", Ad = ad, Soyad = "Test" });

        var muayene = Db.Hizmetler.Find(GenelMuayene)!;
        var kisir = Db.Hizmetler.Find(Kisirlastirma)!;
        var pazartesi = new VeterinerMusaitlik { Gun = DayOfWeek.Monday, BaslangicSaati = new(9, 0), BitisSaati = new(17, 0) };

        var elif = new Veteriner { KullaniciId = "elif", Hizmetler = [muayene, kisir], Musaitlikler = [pazartesi] };
        var mert = new Veteriner
        {
            KullaniciId = "mert", Hizmetler = [muayene],
            Musaitlikler = [new VeterinerMusaitlik { Gun = DayOfWeek.Monday, BaslangicSaati = new(9, 0), BitisSaati = new(17, 0) }]
        };
        var pamuk = new EvcilHayvan
        {
            SahipId = "ayse", Ad = "Pamuk", Tur = HayvanTuru.Kedi, DogumTarihi = new(2024, 5, 1), Kilo = 4,
            AsiKayitlari =
            [
                new AsiKaydi { AsiAdi = "Karma", YapilmaTarihi = new(2026, 1, 10), SonrakiDozTarihi = new(2026, 12, 20) },
                new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = new(2025, 11, 1), SonrakiDozTarihi = new(2026, 11, 1) },
                new AsiKaydi { AsiAdi = "Parazit", YapilmaTarihi = new(2026, 6, 1), SonrakiDozTarihi = new(2027, 6, 1) }
            ]
        };
        var boncuk = new EvcilHayvan { SahipId = "ali", Ad = "Boncuk", Tur = HayvanTuru.Kopek, DogumTarihi = new(2023, 1, 1), Kilo = 20 };

        Db.AddRange(elif, mert, pamuk, boncuk);
        Db.SaveChanges();
        (ElifId, MertId, PamukId, BoncukId) = (elif.Id, mert.Id, pamuk.Id, boncuk.Id);
        Db.ChangeTracker.Clear();
    }

    public static DateTime Saatte(int saat, int dakika = 0) => Pazartesi.ToDateTime(new TimeOnly(saat, dakika));

    public void Dispose()
    {
        Db.Dispose();
        _baglanti.Dispose();
    }
}
