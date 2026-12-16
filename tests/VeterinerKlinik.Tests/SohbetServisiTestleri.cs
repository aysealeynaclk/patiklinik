using VeterinerKlinik.Services;
using static VeterinerKlinik.Tests.TestOrtami;

namespace VeterinerKlinik.Tests;

public class SohbetServisiTestleri : IDisposable
{
    private readonly TestOrtami o = new();
    private readonly SohbetServisi sohbet;

    public SohbetServisiTestleri() =>
        sohbet = new SohbetServisi(o.Db, o.Randevular, o.Hayvanlar, new KlinikSaati(o.Saat));

    public void Dispose() => o.Dispose();

    [Theory]
    [InlineData("Pamuk'un bir sonraki aşısı ne zaman?")]
    [InlineData("pamugun asisi ne zaman")]
    [InlineData("PAMUK AŞI")]
    public async Task Asi_sorusu_hayvan_adiyla_cevaplanir(string soru)
    {
        var c = await sohbet.CevaplaAsync(o.Ayse, soru);
        Assert.Contains("Karma, 20.12.2026 (13 gün sonra)", c.Metin);
        Assert.Contains("Kuduz dozu gecikmiş", c.Metin);
    }

    [Fact]
    public async Task Uye_baskasinin_hayvanini_ve_randevusunu_goremez()
    {
        await o.Randevular.OlusturAsync(o.Ayse, new(o.PamukId, GenelMuayene, o.ElifId, Saatte(10)));

        Assert.DoesNotContain("Karma", (await sohbet.CevaplaAsync(o.Ali, "Pamuk'un aşısı ne zaman?")).Metin);
        Assert.DoesNotContain("Pamuk", (await sohbet.CevaplaAsync(o.Ali, "hayvanlarım neler")).Metin);
        Assert.Equal("Yaklaşan randevu yok.", (await sohbet.CevaplaAsync(o.Ali, "randevularımı göster")).Metin);
        Assert.Contains("Pamuk", (await sohbet.CevaplaAsync(o.Ayse, "Randevum ne zaman?")).Metin);
    }

    [Theory]
    [InlineData("Hayvanlarım neler?")]
    [InlineData("Pamuk'un aşısı ne zaman?")]
    [InlineData("randevularımı göster")]
    [InlineData("randevu almak istiyorum")]
    public async Task Ziyaretciden_kisisel_sorularda_giris_istenir(string soru)
    {
        var c = await sohbet.CevaplaAsync(null, soru);
        Assert.Contains("giriş yapmanız", c.Metin);
        Assert.Equal("~/Hesap/Giris", c.Baglanti!.Adres);
    }

    [Fact]
    public async Task Bos_saatler_hizmet_ve_gune_gore_bulunur()
    {
        await o.Randevular.OlusturAsync(o.Ayse, new(o.PamukId, Kisirlastirma, o.ElifId, Saatte(9))); // Elif 09-11 dolu

        var bugun = (await sohbet.CevaplaAsync(null, "Bugün muayene için boş saat var mı?")).Metin;
        Assert.Contains("7 Aralık Pazartesi", bugun);
        Assert.Contains("Elif Test: 11:00", bugun);
        Assert.Contains("Mert Test: 09:00", bugun);

        // Salı kimse çalışmıyor: en yakın boş gün önerilir.
        var sali = (await sohbet.CevaplaAsync(null, "salı günü muayene için uygun saat")).Metin;
        Assert.Contains("8 Aralık Salı günü Genel Muayene için boş saat yok", sali);
        Assert.Contains("En yakın boş gün: 14 Aralık Pazartesi", sali);

        Assert.Equal("Hangi hizmet için bakayım?", (await sohbet.CevaplaAsync(null, "boş saat var mı")).Metin);
        Assert.Contains("Geçmiş bir tarih", (await sohbet.CevaplaAsync(null, "01.12.2026 muayene boş saat")).Metin);
        Assert.Contains("Hangi hizmet", (await sohbet.CevaplaAsync(null, "99.99.2026 boş saat")).Metin);
    }

    [Theory]
    [InlineData("Hizmetler ve ücretler", "Kısırlaştırma: 120 dk, 6.000 TL")]
    [InlineData("kısırlaştırma ne kadar", "6.000 TL")]
    [InlineData("diş temizliği fiyatı", "Diş Taşı Temizliği")]
    [InlineData("Aşının ücreti nedir", "Aşı Uygulaması")]
    [InlineData("Klinik ne zaman açık?", "Pazartesi-Cumartesi 09:00-18:00")]
    [InlineData("hekimler kimler", "Elif Test")]
    [InlineData("asdf qwer", "anlayamadım")]
    [InlineData("", "nasıl yardımcı")]
    [InlineData(null, "nasıl yardımcı")]
    public async Task Genel_sorular_cevaplanir(string? soru, string beklenen) =>
        Assert.Contains(beklenen, (await sohbet.CevaplaAsync(null, soru)).Metin);

    [Fact]
    public async Task Randevu_istegi_formu_hazirlar_ama_veri_yazmaz()
    {
        var c = await sohbet.CevaplaAsync(o.Ayse, "Yarın Pamuk için kısırlaştırma randevusu al");
        Assert.Equal($"~/Randevular/Create?hizmetId={Kisirlastirma}&hayvanId={o.PamukId}", c.Baglanti!.Adres);
        Assert.Empty(o.Db.Randevular);
        Assert.Null((await sohbet.CevaplaAsync(o.DrElif, "hizmetler")).Baglanti); // hekim randevu formunu açamaz
    }
}
