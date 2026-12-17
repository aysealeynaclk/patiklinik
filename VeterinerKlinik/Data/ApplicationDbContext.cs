using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

/// <summary>
/// Veritabanı bağlamı. IdentityDbContext'ten türediği için kullanıcı/rol tabloları
/// otomatik oluşur; klinik varlıkları da DbSet olarak burada tanımlanır.
/// Tablolar Code First ile, migration'lar üzerinden oluşturulur.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // SQLite decimal'i metin olarak saklar ve SQL tarafında SUM/ORDER BY yapamaz.
        // Para ve kilo alanlarını double olarak saklayınca ciro raporu (SUM) veritabanında hesaplanabilir.
        builder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // Identity tabloları için şart

        // --- Veteriner ---
        b.Entity<Veteriner>(e =>
        {
            e.HasOne(v => v.Kullanici).WithMany()
                .HasForeignKey(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(v => v.KullaniciId).IsUnique(); // bir kullanıcı en fazla bir veteriner kaydına bağlanır

            // Çoka-çok ilişkiler: EF ara tabloları (VeterinerUzmanlik, VeterinerHizmet) kendisi oluşturur.
            e.HasMany(v => v.UzmanlikAlanlari).WithMany(u => u.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
            e.HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        b.Entity<VeterinerMusaitlik>(e =>
        {
            e.HasOne(m => m.Veteriner).WithMany(v => v.Musaitlikler)
                .HasForeignKey(m => m.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => new { m.VeterinerId, m.Gun });
        });

        b.Entity<UzmanlikAlani>().HasIndex(u => u.Ad).IsUnique();
        b.Entity<Hizmet>().HasIndex(h => h.Ad).IsUnique();

        // --- Evcil hayvan ve aşı ---
        b.Entity<EvcilHayvan>(e =>
        {
            e.HasOne(h => h.Sahip).WithMany()
                .HasForeignKey(h => h.SahipId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(h => h.SahipId);
        });

        b.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan).WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade); // hayvan silinirse aşı kayıtları da silinir

        // --- Randevu ---
        // Randevu geçmişi kaybolmasın diye hayvan/hekim/hizmet silinirken randevusu varsa silme engellenir (Restrict).
        b.Entity<Randevu>(e =>
        {
            e.HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // Çakışma sorgusu "hekimin o günkü randevuları" üzerinden çalışır; bu indeks onu hızlandırır.
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });

        b.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // --- Sabit başlangıç verileri (her ortamda aynı) ---
        b.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "PatiKlinik Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0),
            CumartesiAcik = true,
            PazarAcik = false
        });

        b.Entity<UzmanlikAlani>().HasData(
            new UzmanlikAlani { Id = 1, Ad = "Küçük Hayvan Hekimliği" },
            new UzmanlikAlani { Id = 2, Ad = "Egzotik Hayvanlar" },
            new UzmanlikAlani { Id = 3, Ad = "Cerrahi" },
            new UzmanlikAlani { Id = 4, Ad = "Dermatoloji" },
            new UzmanlikAlani { Id = 5, Ad = "Diş Hekimliği" });

        b.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü ve fiziki muayene." },
            new Hizmet { Id = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500, Aciklama = "Karma, kuduz ve diğer koruyucu aşılar; iç-dış parazit uygulaması." },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 6000, Aciklama = "Genel anestezi altında kısırlaştırma operasyonu." },
            new Hizmet { Id = 4, Ad = "Diş Taşı Temizliği", SureDakika = 60, Ucret = 2500, Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı." },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900, Aciklama = "Tüy kesimi, banyo, tırnak ve kulak bakımı." },
            new Hizmet { Id = 6, Ad = "Dermatoloji Muayenesi", SureDakika = 30, Ucret = 1000, Aciklama = "Deri ve tüy hastalıklarının teşhis ve tedavisi." },
            new Hizmet { Id = 7, Ad = "Egzotik Hayvan Muayenesi", SureDakika = 40, Ucret = 1100, Aciklama = "Kuş, sürüngen ve kemirgenler için muayene." });
    }
}
