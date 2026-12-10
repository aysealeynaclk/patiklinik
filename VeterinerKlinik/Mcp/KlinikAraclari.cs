using System.ComponentModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

/// <summary>
/// Yapay zekâ asistanının çağırabildiği MCP araçları.
/// - Her araç MVC ve REST API ile AYNI servis katmanını (RandevuServisi, EvcilHayvanServisi) kullanır;
///   iş kuralları (çakışma, müsaitlik, sahiplik) burada tekrar yazılmaz.
/// - Kullanıcı, isteğin Bearer anahtarından bulunur (McpAnahtariDogrulayici). GorunurHayvanlar /
///   GorunurRandevular sorguları sayesinde araçlar SADECE o kullanıcının verisini döndürür.
/// - Hatalar McpException ile anlaşılır Türkçe mesaj olarak istemciye iletilir.
/// </summary>
[McpServerToolType]
public class KlinikAraclari(
    IHttpContextAccessor http,
    RandevuServisi randevular,
    EvcilHayvanServisi hayvanlar,
    ApplicationDbContext db,
    KlinikSaati saat)
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private KullaniciBaglami Ben =>
        KullaniciBaglami.Olustur(http.HttpContext?.User ?? throw new McpException("Oturum bulunamadı."));

    // ------------------------------------------------------------------ Okuma araçları

    [McpServerTool(Name = "hayvanlarim", Title = "Evcil hayvanlarım", ReadOnly = true, Destructive = false)]
    [Description("Kullanıcının kayıtlı evcil hayvanlarını (id, ad, tür, ırk, yaş, kilo) listeler. Diğer araçlarda hayvan adı veya id'si gerektiğinde önce bunu kullan.")]
    public async Task<object> Hayvanlarim()
    {
        var bugun = saat.Bugun;
        var liste = await hayvanlar.GorunurHayvanlar(Ben).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return new
        {
            adet = liste.Count,
            hayvanlar = liste.Select(h => new
            {
                h.Id, h.Ad, tur = h.Tur.GorunenAd(), h.Irk,
                yas = Yardimcilar.YasMetni(h.DogumTarihi, bugun), kiloKg = h.Kilo
            })
        };
    }

    [McpServerTool(Name = "hizmetler", Title = "Klinik hizmetleri", ReadOnly = true, Destructive = false)]
    [Description("Klinikte verilen aktif hizmetleri (id, ad, süre, ücret) ve her hizmeti veren veteriner hekimleri listeler.")]
    public async Task<object> Hizmetler()
    {
        var liste = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Ad)
            .Select(h => new
            {
                h.Id, h.Ad, h.SureDakika, ucretTL = h.Ucret,
                hekimler = h.Veterinerler.Where(v => v.Aktif)
                    .Select(v => new { v.Id, ad = v.Unvan + " " + v.Kullanici!.Ad + " " + v.Kullanici.Soyad })
                    .ToList()
            })
            .ToListAsync();
        return liste;
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun randevu saatleri", ReadOnly = true, Destructive = false)]
    [Description("Seçilen hizmet ve gün için her veteriner hekimin boş başlangıç saatlerini döner. Hekimin çalışma saatleri, kliniğin açık olduğu günler, mevcut randevular ve hizmet süresi hesaba katılır.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet adı (ör. 'Genel Muayene', 'aşı') veya hizmet id'si.")] string hizmet,
        [Description("Tarih: 'YYYY-AA-GG' biçiminde (ör. 2026-12-11) ya da 'bugün' / 'yarın'.")] string tarih,
        [Description("İsteğe bağlı: sadece bu hekimin saatleri (veteriner id).")] int? veterinerId = null)
    {
        var h = await HizmetBulAsync(hizmet);
        var gun = TarihCoz(tarih);
        var sonuc = await randevular.UygunSaatleriGetirAsync(h.Id, gun, veterinerId);
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);

        var hekimler = sonuc.Veri!;
        return new
        {
            tarih = gun.ToString("yyyy-MM-dd"),
            gun = RandevuServisi.GunAdi(gun.DayOfWeek),
            hizmet = new { h.Id, h.Ad, h.SureDakika, ucretTL = h.Ucret },
            mesaj = hekimler.Count == 0 ? $"{gun:dd.MM.yyyy} {RandevuServisi.GunAdi(gun.DayOfWeek)} günü bu hizmet için boş saat yok; başka bir gün deneyin." : null,
            hekimler = hekimler.Select(v => new
            {
                veterinerId = v.VeterinerId, v.VeterinerAdi,
                bosSaatler = v.BosSaatler.Select(s => s.ToString("HH:mm"))
            })
        };
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, Destructive = false)]
    [Description("Kullanıcının evcil hayvanının aşı geçmişini, 60 gün içinde yaklaşan ve gecikmiş dozlarını döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<object> AsiTakvimi(
        [Description("Evcil hayvanın adı (büyük/küçük harf duyarsız), ör. 'Pamuk'.")] string hayvanAdi)
    {
        var sonuc = await hayvanlar.AsiTakvimiAdIleAsync(Ben, hayvanAdi);
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);

        var t = sonuc.Veri!;
        var bugun = saat.Bugun;
        object Donustur(AsiBilgisi a) => new
        {
            a.AsiAdi,
            yapildi = a.YapilmaTarihi.ToString("yyyy-MM-dd"),
            sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
            kalanGun = a.SonrakiDozTarihi is { } d ? d.DayNumber - bugun.DayNumber : (int?)null,
            a.Notlar
        };
        var enYakin = t.Geciken.Concat(t.Yaklasan).OrderBy(a => a.SonrakiDozTarihi).FirstOrDefault();
        return new
        {
            hayvan = t.HayvanAdi,
            bugun = bugun.ToString("yyyy-MM-dd"),
            ozet = enYakin is null
                ? "Yakın tarihte (60 gün içinde) yapılması gereken aşı yok."
                : enYakin.SonrakiDozTarihi < bugun
                    ? $"{enYakin.AsiAdi} aşısının dozu {enYakin.SonrakiDozTarihi:dd.MM.yyyy} tarihinde GECİKMİŞ."
                    : $"Bir sonraki aşı: {enYakin.AsiAdi}, {enYakin.SonrakiDozTarihi:dd.MM.yyyy} ({enYakin.SonrakiDozTarihi!.Value.DayNumber - bugun.DayNumber} gün sonra).",
            geciken = t.Geciken.Select(Donustur),
            yaklasan = t.Yaklasan.Select(Donustur),
            gecmis = t.Gecmis.Select(Donustur)
        };
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true, Destructive = false)]
    [Description("Kullanıcının bugünden itibaren yaklaşan randevularını (durumuyla birlikte) listeler.")]
    public async Task<object> Randevularim()
    {
        var bugunBasi = saat.Bugun.ToDateTime(TimeOnly.MinValue);
        var liste = await randevular.GorunurRandevular(Ben).AsNoTracking()
            .Where(r => r.BaslangicZamani >= bugunBasi)
            .OrderBy(r => r.BaslangicZamani).Take(20).ToListAsync();
        return liste.Select(RandevuOzeti);
    }

    // ------------------------------------------------------------------ Yazma aracı

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description("Kullanıcının evcil hayvanı için randevu talebi oluşturur (durum: Bekliyor, hekim onaylayınca kesinleşir). " +
                 "Önce uygun_saatler ile boş saatleri kontrol et. Hekim belirtilmezse o saatte boş olan ilk hekim seçilir. " +
                 "Saat dolu ise neden uygun olmadığı döner.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvanın adı, ör. 'Karabaş'.")] string hayvanAdi,
        [Description("Hizmet adı veya id'si, ör. 'Genel Muayene'.")] string hizmet,
        [Description("Tarih: 'YYYY-AA-GG', 'bugün' veya 'yarın'.")] string tarih,
        [Description("Başlangıç saati 'SS:dd' biçiminde, ör. '10:30'.")] string saatMetni,
        [Description("İsteğe bağlı veteriner id'si (uygun_saatler sonucundan).")] int? veterinerId = null,
        [Description("İsteğe bağlı: hekime iletilecek not (ör. şikâyet).")] string? not = null)
    {
        var ben = Ben;
        var hayvan = await HayvanBulAsync(ben, hayvanAdi);
        var h = await HizmetBulAsync(hizmet);
        var gun = TarihCoz(tarih);
        if (!TimeOnly.TryParseExact(saatMetni.Trim(), ["HH:mm", "H:mm", "HH.mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var bas))
            throw new McpException("Saat 'SS:dd' biçiminde olmalıdır, ör. 10:30.");

        if (veterinerId is null)
        {
            // Hekim seçilmediyse o saatte boş olan ilk hekimi bul (aynı servis hesabıyla).
            var uygun = await randevular.UygunSaatleriGetirAsync(h.Id, gun);
            if (!uygun.Basarili) throw new McpException(uygun.Hata!);
            var baslangicZ = gun.ToDateTime(bas);
            veterinerId = uygun.Veri!.FirstOrDefault(v => v.BosSaatler.Contains(baslangicZ))?.VeterinerId
                ?? throw new McpException(
                    $"{gun:dd.MM.yyyy} {bas:HH\\:mm} için '{h.Ad}' hizmetinde boş hekim yok. " +
                    "uygun_saatler aracıyla boş saatleri görebilirsiniz.");
        }

        var sonuc = await randevular.OlusturAsync(ben,
            new RandevuOlusturIstegi(hayvan.Id, h.Id, veterinerId.Value, gun.ToDateTime(bas), not));
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);

        var r = await randevular.GetirAsync(ben, sonuc.Veri!.Id);
        return new
        {
            mesaj = "Randevu talebiniz oluşturuldu. Hekim onayladığında durumu 'Onaylandı' olacak.",
            randevu = RandevuOzeti(r!)
        };
    }

    // ------------------------------------------------------------------ Yardımcılar

    private static object RandevuOzeti(Randevu r) => new
    {
        r.Id,
        tarih = r.BaslangicZamani.ToString("yyyy-MM-dd"),
        saat = $"{r.BaslangicZamani:HH\\:mm}-{r.BitisZamani:HH\\:mm}",
        hayvan = r.EvcilHayvan?.Ad,
        hizmet = r.Hizmet?.Ad,
        hekim = r.Veteriner?.Kullanici is { } k ? $"{r.Veteriner.Unvan} {k.AdSoyad}" : null,
        ucretTL = r.Ucret,
        durum = r.Durum.GorunenAd(),
        r.RedNedeni
    };

    private async Task<Hizmet> HizmetBulAsync(string metin)
    {
        var aktifler = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).ToListAsync();
        if (int.TryParse(metin, out var id))
            return aktifler.FirstOrDefault(h => h.Id == id) ?? throw new McpException($"{id} numaralı aktif hizmet yok.");

        // Türkçe büyük/küçük harf duyarsız: önce tam eşleşme, sonra "içerir".
        var aranan = metin.Trim();
        var eslesen = aktifler.Where(h => string.Compare(h.Ad, aranan, Tr, CompareOptions.IgnoreCase) == 0).ToList();
        if (eslesen.Count == 0)
            eslesen = aktifler.Where(h => Tr.CompareInfo.IndexOf(h.Ad, aranan, CompareOptions.IgnoreCase) >= 0).ToList();

        return eslesen.Count switch
        {
            1 => eslesen[0],
            0 => throw new McpException($"'{aranan}' adında hizmet bulunamadı. Hizmetler: {string.Join(", ", aktifler.Select(h => h.Ad))}."),
            _ => throw new McpException($"'{aranan}' birden fazla hizmetle eşleşti: {string.Join(", ", eslesen.Select(h => h.Ad))}. Lütfen tam adını yazın.")
        };
    }

    private async Task<EvcilHayvan> HayvanBulAsync(KullaniciBaglami ben, string ad)
    {
        var liste = await hayvanlar.GorunurHayvanlar(ben).AsNoTracking().ToListAsync();
        var eslesen = liste.Where(h => string.Compare(h.Ad, ad.Trim(), Tr, CompareOptions.IgnoreCase) == 0).ToList();
        return eslesen.Count switch
        {
            1 => eslesen[0],
            0 => throw new McpException(liste.Count == 0
                ? "Kayıtlı evcil hayvanınız yok."
                : $"'{ad}' adında bir hayvanınız bulunamadı. Hayvanlarınız: {string.Join(", ", liste.Select(h => h.Ad))}."),
            _ => throw new McpException($"'{ad}' adında birden fazla hayvan var.")
        };
    }

    private DateOnly TarihCoz(string metin)
    {
        var m = metin.Trim().ToLower(Tr);
        if (m is "bugün" or "bugun") return saat.Bugun;
        if (m is "yarın" or "yarin") return saat.Bugun.AddDays(1);
        if (DateOnly.TryParseExact(m, ["yyyy-MM-dd", "dd.MM.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            return t;
        throw new McpException("Tarih 'YYYY-AA-GG' (ör. 2026-12-11), 'bugün' veya 'yarın' olmalıdır.");
    }
}
