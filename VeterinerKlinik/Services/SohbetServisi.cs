using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

/// <summary>Cevabın altında gösterilen sayfa bağlantısı. Adres "~/" ile başlar.</summary>
public record SohbetBaglantisi(string Metin, string Adres);

/// <param name="Metin">Cevap (düz metin, satırlar \n ile ayrılır).</param>
/// <param name="Oneriler">Tek tıkla sorulabilecek hazır sorular.</param>
/// <param name="Baglanti">İlgili sayfa (varsa).</param>
public record SohbetCevabi(string Metin, IReadOnlyList<string> Oneriler, SohbetBaglantisi? Baglanti = null);

/// <summary>
/// Sitenin sağ alt köşesindeki sohbet asistanı. Kural tabanlıdır: sorudaki anahtar kelimelerden
/// konuyu, hayvanı, hizmeti ve tarihi bulur; cevabı diğer sayfalarla aynı servislerden üretir.
/// Dış bir yapay zekâ servisine bağlanmaz, veri yazmaz (randevu için forma yönlendirir).
/// Dil modeli kullanan asistanlar klinik verisine MCP araçlarıyla erişir (Mcp/KlinikAraclari.cs).
/// </summary>
public partial class SohbetServisi(
    ApplicationDbContext db, RandevuServisi randevular, EvcilHayvanServisi hayvanlar, KlinikSaati saat)
{
    public const int EnUzunSoru = 300;
    private const int AranacakGun = 14;
    private const int EnCokKayit = 10;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly string[] GenelOneriler =
        ["Hayvanlarım neler?", "Yaklaşan aşılar neler?", "Randevularımı göster", "Hizmetler ve ücretler", "Muayene için boş saat var mı?"];
    private static readonly string[] MisafirOnerileri =
        ["Hizmetler ve ücretler", "Hekimler kimler?", "Muayene için boş saat var mı?", "Klinik ne zaman açık?"];

    /// <param name="k">Oturum açmamış ziyaretçi için null; kişisel sorularda giriş istenir.</param>
    /// <param name="soru">Kullanıcının yazdığı cümle; boşsa karşılama mesajı döner.</param>
    public async Task<SohbetCevabi> CevaplaAsync(KullaniciBaglami? k, string? soru)
    {
        var kelimeler = Kelimeler(soru);
        if (kelimeler.Length == 0) return Yardim(k, "Merhaba! Size nasıl yardımcı olabilirim?");

        bool Gecer(params string[] kokler) => kelimeler.Any(w => kokler.Any(w.StartsWith));
        bool Aynen(params string[] sozler) => kelimeler.Any(sozler.Contains);

        // Konu sırası önemlidir: en belirgin ifadeler önce denenir.
        var randevu = Gecer("randevu");
        var almak = Aynen("al") || Gecer("alm", "alab", "alay", "alir", "olustur", "ayarla");
        var bosSaat = Gecer("bos", "uygun", "musait");
        var hekim = Gecer("hekim", "veteriner", "doktor");

        if (Gecer("iptal")) return RandevuIptali(k);
        if (Gecer("randevum", "randevular") && !almak && !bosSaat) return await RandevularAsync(k);
        if ((Gecer("ucret", "fiyat", "hizmet", "kadar") || Aynen("para")) && !bosSaat) return await HizmetlerAsync(k, kelimeler);
        if (randevu && almak) return await RandevuAlAsync(k, kelimeler);
        if (bosSaat) return await BosSaatlerAsync(k, kelimeler, soru!);
        if (!hekim && Gecer("acik", "kapali", "acili", "kapani", "calisma", "adres", "telefon", "nerede", "nerde", "iletisim", "konum"))
            return await KlinikAsync(k);
        if (randevu) return await RandevularAsync(k);

        var hayvanim = k is null ? null : await HayvanBulAsync(k, kelimeler);
        if (Gecer("asi", "doz", "kuduz", "karma", "parazit")) return await AsilarAsync(k, hayvanim);
        if (hayvanim is not null) return HayvanBilgisi(hayvanim);
        if (Gecer("hayvan", "kedi", "kope", "dostum")) return await HayvanlarAsync(k);
        if (hekim) return await HekimlerAsync(k);
        if (Gecer("saat")) return await BosSaatlerAsync(k, kelimeler, soru!);
        if (Gecer("tesekkur", "sagol", "eyvallah")) return Yardim(k, "Rica ederim! Başka bir sorunuz var mı?");
        if (Gecer("merhaba", "selam", "gunaydin", "iyi", "nasil")) return Yardim(k, "Merhaba! Size nasıl yardımcı olabilirim?");

        return Yardim(k, "Bunu anlayamadım. Hayvanlarınız, aşılar, randevular, hizmetler, hekimler ve boş saatler hakkında soru sorabilirsiniz.");
    }

    // ------------------------------------------------------------------ Kişisel konular (giriş gerekir)

    private async Task<SohbetCevabi> HayvanlarAsync(KullaniciBaglami? k)
    {
        if (k is null) return GirisGerekli();
        var liste = await hayvanlar.GorunurHayvanlar(k).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        if (liste.Count == 0) return HayvanYok(k);

        return new($"Kayıtlı {liste.Count} hayvan var:\n" + Satirlar(liste, HayvanSatiri),
            liste.Take(3).Select(h => $"{h.Ad} için aşı zamanı ne zaman?").ToList(),
            new("Hayvanlar sayfası", "~/EvcilHayvanlar"));
    }

    private SohbetCevabi HayvanBilgisi(EvcilHayvan h) => new(
        HayvanSatiri(h), [$"{h.Ad} için aşı zamanı ne zaman?", "Randevularımı göster"],
        new($"{h.Ad} sayfası", $"~/EvcilHayvanlar/Details/{h.Id}"));

    private string HayvanSatiri(EvcilHayvan h) =>
        $"• {h.Ad}: {h.Tur.GorunenAd()}{(h.Irk is null ? "" : $" ({h.Irk})")}, " +
        $"{Yardimcilar.YasMetni(h.DogumTarihi, saat.Bugun)}, {h.Kilo.ToString("0.##", Tr)} kg";

    private async Task<SohbetCevabi> AsilarAsync(KullaniciBaglami? k, EvcilHayvan? tek)
    {
        if (k is null) return GirisGerekli();
        var liste = tek is not null ? [tek] : await hayvanlar.GorunurHayvanlar(k).AsNoTracking()
            .OrderBy(h => h.Ad).Take(EnCokKayit).ToListAsync();
        if (liste.Count == 0) return HayvanYok(k);

        var satirlar = new List<string>();
        foreach (var h in liste)
        {
            var t = (await hayvanlar.AsiTakvimiAsync(k, h.Id)).Veri;
            if (t is null) continue;
            satirlar.AddRange(t.Geciken.Select(a => $"• {h.Ad}: {a.AsiAdi} dozu gecikmiş ({a.SonrakiDozTarihi:dd.MM.yyyy})."));
            satirlar.AddRange(t.Yaklasan.Select(a =>
                $"• {h.Ad}: {a.AsiAdi}, {a.SonrakiDozTarihi:dd.MM.yyyy} ({KalanGun(a.SonrakiDozTarihi!.Value)})."));
            if (t.Geciken.Count + t.Yaklasan.Count == 0)
                satirlar.Add($"• {h.Ad}: {EvcilHayvanServisi.YaklasanGunSayisi} gün içinde yapılacak aşı yok.");
        }
        return new("Aşı durumu:\n" + string.Join("\n", satirlar), ["Aşı için boş saat var mı?", "Randevularımı göster"],
            tek is null ? new("Hayvanlar sayfası", "~/EvcilHayvanlar") : new($"{tek.Ad} aşı kartı", $"~/EvcilHayvanlar/Details/{tek.Id}"));
    }

    private async Task<SohbetCevabi> RandevularAsync(KullaniciBaglami? k)
    {
        if (k is null) return GirisGerekli();
        var bugunBasi = saat.Bugun.ToDateTime(TimeOnly.MinValue);
        var liste = await randevular.GorunurRandevular(k).AsNoTracking()
            .Where(r => r.BaslangicZamani >= bugunBasi).OrderBy(r => r.BaslangicZamani).ToListAsync();
        if (liste.Count == 0)
            return new("Yaklaşan randevu yok.", ["Muayene için boş saat var mı?", "Hizmetler ve ücretler"], RandevuFormu(k));

        return new("Yaklaşan randevular:\n" + Satirlar(liste, r =>
                $"• {r.BaslangicZamani.ToString("d MMMM dddd HH:mm", Tr)}: {r.EvcilHayvan?.Ad}, {r.Hizmet?.Ad}, " +
                $"{HekimAdi(r.Veteriner!)} ({r.Durum.GorunenAd()})"),
            ["Muayene için boş saat var mı?"], new("Randevular sayfası", "~/Randevular"));
    }

    private static SohbetCevabi RandevuIptali(KullaniciBaglami? k) => k is null
        ? GirisGerekli()
        : new("Randevuyu ben iptal edemem. Randevular sayfasında randevunuzu açıp oradan iptal edebilirsiniz.",
            ["Randevularımı göster"], new("Randevular sayfası", "~/Randevular"));

    private async Task<SohbetCevabi> RandevuAlAsync(KullaniciBaglami? k, string[] kelimeler)
    {
        if (k is null) return GirisGerekli();
        var hizmet = await HizmetBulAsync(kelimeler);
        var form = RandevuFormu(k, hizmet, await HayvanBulAsync(k, kelimeler));
        return new(form is null
                ? "Randevuyu hayvan sahipleri alabilir; size gelen talepler Hekim Paneli'nde görünür."
                : "Randevu formunu hazırladım. Formda önce hekimi, sonra saati seçebilirsiniz.",
            [$"{hizmet?.Ad ?? "Muayene"} için boş saat var mı?"], form);
    }

    // ------------------------------------------------------------------ Herkese açık konular

    private async Task<SohbetCevabi> HizmetlerAsync(KullaniciBaglami? k, string[] kelimeler)
    {
        static string Satir(Hizmet h) => $"• {h.Ad}: {h.SureDakika} dk, {h.Ucret.ToString("N0", Tr)} TL";
        if (await HizmetBulAsync(kelimeler) is { } tek)
            return new(Satir(tek), [$"{tek.Ad} için boş saat var mı?", "Hizmetler ve ücretler"], RandevuFormu(k, tek));

        var liste = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync();
        return new("Hizmetlerimiz:\n" + string.Join("\n", liste.Select(Satir)),
            ["Muayene için boş saat var mı?", "Hekimler kimler?"], RandevuFormu(k));
    }

    private async Task<SohbetCevabi> HekimlerAsync(KullaniciBaglami? k)
    {
        var liste = await db.Veterinerler.AsNoTracking().Where(v => v.Aktif).OrderBy(v => v.Id)
            .Include(v => v.Kullanici).Include(v => v.UzmanlikAlanlari).Include(v => v.Musaitlikler)
            .AsSplitQuery().ToListAsync();
        return new("Hekimlerimiz:\n" + string.Join("\n", liste.Select(v =>
            {
                // Hafta Pazartesi başlar (DayOfWeek'te Pazar = 0).
                var gunler = v.Musaitlikler.Select(m => m.Gun).Distinct().OrderBy(g => ((int)g + 6) % 7).Select(RandevuServisi.GunAdi);
                return $"• {HekimAdi(v)}: {string.Join(", ", v.UzmanlikAlanlari.Select(u => u.Ad))} ({string.Join(", ", gunler)})";
            })),
            ["Muayene için boş saat var mı?", "Hizmetler ve ücretler"], RandevuFormu(k));
    }

    private async Task<SohbetCevabi> KlinikAsync(KullaniciBaglami? k)
    {
        var klinik = await db.Klinikler.AsNoTracking().FirstOrDefaultAsync() ?? new Klinik();
        var gunler = (klinik.CumartesiAcik, klinik.PazarAcik) switch
        {
            (true, true) => "Her gün",
            (true, false) => "Pazartesi-Cumartesi",
            (false, true) => "Cumartesi hariç her gün",
            _ => "Pazartesi-Cuma"
        };
        return new($"{klinik.Ad}\n• {gunler} {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}\n• Adres: {klinik.Adres}\n• Telefon: {klinik.Telefon}",
            ["Hekimler kimler?", "Muayene için boş saat var mı?"], RandevuFormu(k));
    }

    private async Task<SohbetCevabi> BosSaatlerAsync(KullaniciBaglami? k, string[] kelimeler, string soru)
    {
        var istenen = TarihBul(soru, kelimeler);
        var hizmet = await HizmetBulAsync(kelimeler);
        if (hizmet is null)
        {
            var adlar = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Id).Select(h => h.Ad).ToListAsync();
            var gun = istenen is { } g ? $" {g:dd.MM.yyyy}" : "";
            return new("Hangi hizmet için bakayım?", adlar.Select(a => $"{a} için{gun} boş saat var mı?").ToList());
        }

        var metin = "";
        if (istenen is { } tarih)
        {
            var sonuc = await randevular.UygunSaatleriGetirAsync(hizmet.Id, tarih);
            if (!sonuc.Basarili) return Yardim(k, sonuc.Hata!);
            if (sonuc.Veri!.Count > 0) return BosSaatCevabi(k, hizmet, tarih, sonuc.Veri);
            metin = $"{GunMetni(tarih)} günü {hizmet.Ad} için boş saat yok.\n";
        }

        // Gün söylenmediyse ya da o gün doluysa en yakın boş gün aranır.
        var baslangic = istenen ?? saat.Bugun;
        for (var i = istenen is null ? 0 : 1; i <= AranacakGun; i++)
        {
            var t = baslangic.AddDays(i);
            var sonuc = await randevular.UygunSaatleriGetirAsync(hizmet.Id, t);
            if (sonuc.Basarili && sonuc.Veri!.Count > 0)
                return BosSaatCevabi(k, hizmet, t, sonuc.Veri, metin + "En yakın boş gün: ");
        }
        return new(metin + $"Sonraki {AranacakGun} gün içinde {hizmet.Ad} için boş saat bulamadım.", ["Hizmetler ve ücretler"]);
    }

    private static SohbetCevabi BosSaatCevabi(
        KullaniciBaglami? k, Hizmet hizmet, DateOnly tarih, IReadOnlyList<UygunHekim> hekimler, string on = "")
    {
        const int enCokSaat = 5;
        var satirlar = hekimler.Select(h =>
        {
            var fazla = h.BosSaatler.Count - enCokSaat;
            return $"• {h.VeterinerAdi}: {string.Join(", ", h.BosSaatler.Take(enCokSaat).Select(s => s.ToString("HH:mm")))}" +
                   (fazla > 0 ? $" ve {fazla} saat daha" : "");
        });
        return new($"{on}{GunMetni(tarih)}\n{hizmet.Ad} ({hizmet.SureDakika} dk) için boş saatler:\n{string.Join("\n", satirlar)}",
            [$"{hizmet.Ad} için {tarih.AddDays(1):dd.MM.yyyy} boş saat var mı?"], RandevuFormu(k, hizmet));
    }

    // ------------------------------------------------------------------ Soruyu çözümleme

    /// <summary>Küçük harfe çevirir, Türkçe harfleri sadeleştirir (aşı = asi) ve kelimelere böler. "Pamuk'un" → pamuk, un.</summary>
    private static string[] Kelimeler(string? metin) =>
        KelimeDeseni().Matches(Sadelestir(metin ?? "")).Select(m => m.Value).ToArray();

    private static string Sadelestir(string metin) => string.Concat(metin.ToLower(Tr).Select(c => c switch
    {
        'ş' => 's', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ü' => 'u', 'ç' => 'c', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => c
    }));

    /// <summary>Soruda adı geçen hayvan; arama yalnızca kullanıcının görebildiği hayvanlarda yapılır.</summary>
    private async Task<EvcilHayvan?> HayvanBulAsync(KullaniciBaglami k, string[] kelimeler)
    {
        var cumle = $" {string.Join(' ', kelimeler)} ";
        var liste = await hayvanlar.GorunurHayvanlar(k).AsNoTracking().ToListAsync();
        return liste.Where(h =>
        {
            var ad = string.Join(' ', Kelimeler(h.Ad));
            if (ad.Length == 0) return false;
            if (cumle.Contains($" {ad} ")) return true;
            // Kesme işaretsiz ekler ("pamukun", "pamuğun"); kısa adlarda yanlış eşleşmesin diye en az 4 harf.
            return ad.Length >= 4 && (cumle.Contains($" {ad}") || (ad[^1] == 'k' && cumle.Contains($" {ad[..^1]}g")));
        }).OrderByDescending(h => h.Ad.Length).FirstOrDefault();
    }

    /// <summary>Hizmet adındaki kelimelerle en çok örtüşen aktif hizmet ("diş temizliği" → Diş Taşı Temizliği).</summary>
    private async Task<Hizmet?> HizmetBulAsync(string[] kelimeler)
    {
        // Uzun kelimede ilk 5 harf yeter (ekler değişir); kısa kelimede yalnızca kendisi veya "-nın" ekli hali.
        bool Gecer(string ad) => kelimeler.Any(w =>
            ad.Length >= 5 ? w.StartsWith(ad[..5]) : w == ad || w.StartsWith(ad + "n"));

        var liste = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Id).ToListAsync();
        return liste
            .Select(h => (Hizmet: h, Puan: Kelimeler(h.Ad).Where(a => a is not ("hayvan" or "ve")).Count(Gecer)))
            .Where(x => x.Puan > 0)
            .OrderByDescending(x => x.Puan).ThenBy(x => x.Hizmet.Id)
            .Select(x => x.Hizmet).FirstOrDefault();
    }

    /// <summary>"bugün", "yarın", "cuma", "17.12.2026", "17 aralık" → tarih. Bulamazsa null.</summary>
    private DateOnly? TarihBul(string soru, string[] kelimeler)
    {
        var bugun = saat.Bugun;
        var m = TarihDeseni().Match(soru);
        if (m.Success)
        {
            var yil = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : bugun.Year;
            return TarihYap(yil, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value), m.Groups[3].Success);
        }
        for (var i = 0; i + 1 < kelimeler.Length; i++)
        {
            var ay = Array.FindIndex(Aylar, a => kelimeler[i + 1].StartsWith(a)) + 1;
            if (ay > 0 && int.TryParse(kelimeler[i], out var gun)) return TarihYap(bugun.Year, ay, gun, false);
        }
        foreach (var w in kelimeler)
        {
            if (w.StartsWith("bugun")) return bugun;
            if (w.StartsWith("yarin")) return bugun.AddDays(1);
            // Uzun ad önce: "cumartesi" "cuma" ile, "pazartesi" "pazar" ile karışmasın.
            foreach (var (ad, gun) in Gunler)
                if (w.StartsWith(ad)) return bugun.AddDays(((int)gun - (int)bugun.DayOfWeek + 7) % 7);
        }
        return null;

        DateOnly? TarihYap(int yil, int ay, int gun, bool yilVerildi)
        {
            if (yil is < 2000 or > 2100 || ay is < 1 or > 12 || gun < 1 || gun > DateTime.DaysInMonth(yil, ay)) return null;
            var t = new DateOnly(yil, ay, gun);
            if (yilVerildi || t >= bugun) return t;
            return t.AddYears(1); // aralık ayında yazılan "5 ocak" gelecek yıldır
        }
    }

    private static readonly string[] Aylar =
        ["ocak", "subat", "mart", "nisan", "mayis", "haziran", "temmuz", "agustos", "eylul", "ekim", "kasim", "aralik"];
    private static readonly (string Ad, DayOfWeek Gun)[] Gunler =
    [
        ("pazartesi", DayOfWeek.Monday), ("sali", DayOfWeek.Tuesday), ("carsamba", DayOfWeek.Wednesday),
        ("persembe", DayOfWeek.Thursday), ("cumartesi", DayOfWeek.Saturday), ("cuma", DayOfWeek.Friday), ("pazar", DayOfWeek.Sunday)
    ];

    [GeneratedRegex("[a-z0-9]+")] private static partial Regex KelimeDeseni();
    [GeneratedRegex(@"\b(\d{1,2})\.(\d{1,2})(?:\.(\d{4}))?\b")] private static partial Regex TarihDeseni();

    // ------------------------------------------------------------------ Yardımcılar

    private static SohbetCevabi Yardim(KullaniciBaglami? k, string metin) => new(metin, k is null ? MisafirOnerileri : GenelOneriler);

    private static SohbetCevabi GirisGerekli() => new(
        "Hayvanlarınızı ve randevularınızı görebilmem için giriş yapmanız gerekiyor.", MisafirOnerileri, new("Giriş yap", "~/Hesap/Giris"));

    private static SohbetCevabi HayvanYok(KullaniciBaglami k) => new(
        "Kayıtlı evcil hayvan yok.", ["Hizmetler ve ücretler", "Hekimler kimler?"],
        k.VeterinerMi ? null : new("Hayvan ekle", "~/EvcilHayvanlar/Create"));

    /// <summary>Randevu formunun bağlantısı; formu açamayan veteriner için null.</summary>
    private static SohbetBaglantisi? RandevuFormu(KullaniciBaglami? k, Hizmet? hizmet = null, EvcilHayvan? hayvan = null)
    {
        if (k is { VeterinerMi: true, AdminMi: false }) return null;
        var sorgu = new List<string>();
        if (hizmet is not null) sorgu.Add($"hizmetId={hizmet.Id}");
        if (hayvan is not null) sorgu.Add($"hayvanId={hayvan.Id}");
        return new("Randevu al", "~/Randevular/Create" + (sorgu.Count > 0 ? "?" + string.Join('&', sorgu) : ""));
    }

    private static string Satirlar<T>(List<T> liste, Func<T, string> satir) =>
        string.Join("\n", liste.Take(EnCokKayit).Select(satir)) +
        (liste.Count > EnCokKayit ? $"\n… ve {liste.Count - EnCokKayit} kayıt daha." : "");

    private static string HekimAdi(Veteriner v) => $"{v.Unvan} {v.Kullanici?.AdSoyad}";
    private static string GunMetni(DateOnly t) => t.ToString("d MMMM dddd", Tr);

    private string KalanGun(DateOnly t) => (t.DayNumber - saat.Bugun.DayNumber) switch
    {
        0 => "bugün",
        1 => "yarın",
        var g => $"{g} gün sonra"
    };
}
