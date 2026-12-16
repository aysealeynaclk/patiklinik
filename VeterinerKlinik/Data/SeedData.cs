using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

/// <summary>
/// Uygulama her açıldığında çalışır: bekleyen migration'ları uygular, rolleri ve
/// ödevde istenen admin hesabını oluşturur. Ayrıca sunum/test için örnek veteriner
/// ve üye verisi ekler (sadece yoksa). Sabit veriler (hizmetler, uzmanlıklar, klinik)
/// ApplicationDbContext içinde HasData ile migration'a gömülüdür.
/// </summary>
public static class SeedData
{
    public const string AdminEmail = "b231210303@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    // Örnek (demo) hesapların şifreleri — sadece yerel test/sunum içindir.
    public const string DemoVeterinerSifre = "vet123";
    public const string DemoUyeSifre = "uye123";
    public const string DemoUyeEmail = "ornek.uye@patiklinik.test";

    public static async Task CalistirAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        await KullaniciOlusturAsync(userManager, AdminEmail, AdminSifre, "Sistem", "Yöneticisi", Roller.Admin);

        await OrnekVeterinerleriEkleAsync(db, userManager);
        await OrnekUyeVeHayvanlariEkleAsync(db, userManager);
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager, string email, string sifre,
        string ad, string soyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };
            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException($"{email} oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
            await userManager.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }

    private static async Task OrnekVeterinerleriEkleAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        var uzmanliklar = await db.UzmanlikAlanlari.ToDictionaryAsync(u => u.Id);
        var hizmetler = await db.Hizmetler.ToDictionaryAsync(h => h.Id);

        // (e-posta, ad, soyad, uzmanlık id'leri, hizmet id'leri, çalışma günleri, başlangıç, bitiş)
        var ornekler = new[]
        {
            ("elif.yilmaz@patiklinik.test", "Elif", "Yılmaz", new[] { 1, 3 }, new[] { 1, 2, 3 },
                new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
                new TimeOnly(9, 0), new TimeOnly(17, 0)),
            ("mert.kaya@patiklinik.test", "Mert", "Kaya", new[] { 1, 4, 5 }, new[] { 1, 2, 4, 5, 6 },
                new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday },
                new TimeOnly(10, 0), new TimeOnly(18, 0)),
            ("zeynep.demir@patiklinik.test", "Zeynep", "Demir", new[] { 2 }, new[] { 1, 2, 7 },
                new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday },
                new TimeOnly(9, 0), new TimeOnly(14, 0)),
        };
        var ekOrnekler = new[]
        {
            ("can.arslan@patiklinik.test", "Can", "Arslan", new[] { 1, 3 }, new[] { 1, 3, 4 },
                new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                new TimeOnly(10, 0), new TimeOnly(18, 0)),
            ("selin.aydin@patiklinik.test", "Selin", "Aydın", new[] { 1, 4 }, new[] { 1, 2, 5, 6 },
                new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday },
                new TimeOnly(9, 0), new TimeOnly(17, 0)),
            ("deniz.sahin@patiklinik.test", "Deniz", "Şahin", new[] { 2, 3 }, new[] { 1, 3, 7 },
                new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
                new TimeOnly(9, 0), new TimeOnly(18, 0)),
            ("burak.cetin@patiklinik.test", "Burak", "Çetin", new[] { 1, 5 }, new[] { 1, 2, 4, 5 },
                new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday },
                new TimeOnly(9, 0), new TimeOnly(16, 0)),
        };

        // Ek hekimler daha önce kurulmuş veritabanına da bir kez eklenir. Gruptan biri bile kayıtlıysa
        // grup atlanır; böylece admin'in sildiği bir hekim uygulama yeniden açılınca geri gelmez.
        var ekEpostalar = ekOrnekler.Select(o => o.Item1).ToList();
        var ilkKurulum = !await db.Veterinerler.AnyAsync();
        var ekGerekli = !await db.Users.AnyAsync(u => ekEpostalar.Contains(u.Email!));

        foreach (var (email, ad, soyad, uzmIds, hizIds, gunler, bas, bit) in
                 (ilkKurulum ? ornekler : []).Concat(ekGerekli ? ekOrnekler : []))
        {
            var kullanici = await KullaniciOlusturAsync(userManager, email, DemoVeterinerSifre, ad, soyad, Roller.Veteriner);
            db.Veterinerler.Add(new Veteriner
            {
                KullaniciId = kullanici.Id,
                Unvan = "Vet. Hek.",
                UzmanlikAlanlari = uzmIds.Select(id => uzmanliklar[id]).ToList(),
                Hizmetler = hizIds.Select(id => hizmetler[id]).ToList(),
                Musaitlikler = gunler.Select(g => new VeterinerMusaitlik
                {
                    Gun = g, BaslangicSaati = bas, BitisSaati = bit
                }).ToList()
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task OrnekUyeVeHayvanlariEkleAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        var uye = await KullaniciOlusturAsync(userManager, DemoUyeEmail, DemoUyeSifre, "Ayşe", "Örnek", Roller.Uye);
        if (await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uye.Id)) return;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        db.EvcilHayvanlar.AddRange(
            new EvcilHayvan
            {
                SahipId = uye.Id, Ad = "Pamuk", Tur = HayvanTuru.Kedi, Irk = "Van Kedisi",
                Cinsiyet = Cinsiyet.Disi, DogumTarihi = bugun.AddYears(-2).AddMonths(-3), Kilo = 4.2m,
                AsiKayitlari =
                [
                    new AsiKaydi { AsiAdi = "Karma (FVRCP)", YapilmaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) },
                    new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) },
                    new AsiKaydi { AsiAdi = "İç Parazit", YapilmaTarihi = bugun.AddMonths(-2), SonrakiDozTarihi = bugun.AddMonths(1) }
                ]
            },
            new EvcilHayvan
            {
                SahipId = uye.Id, Ad = "Karabaş", Tur = HayvanTuru.Kopek, Irk = "Golden Retriever",
                Cinsiyet = Cinsiyet.Erkek, DogumTarihi = bugun.AddYears(-4), Kilo = 31.5m,
                AsiKayitlari =
                [
                    new AsiKaydi { AsiAdi = "Karma (DHPPi+L)", YapilmaTarihi = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9) },
                    new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-13), SonrakiDozTarihi = bugun.AddMonths(-1), Notlar = "Dozu gecikti." }
                ]
            });

        await db.SaveChangesAsync();
    }
}
