using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Tests;

public class EvcilHayvanServisiTestleri : IDisposable
{
    private readonly TestOrtami o = new();
    public void Dispose() => o.Dispose();

    [Fact]
    public async Task Asi_takvimi_gecmis_yaklasan_ve_geciken_dozlari_ayirir()
    {
        // Bugün 07.12.2026: Karma 20.12 (yaklaşan), Kuduz 01.11 (gecikmiş), Parazit 2027 (60 günden uzak).
        var takvim = (await o.Hayvanlar.AsiTakvimiAsync(o.Ayse, o.PamukId)).Veri!;

        Assert.Equal(3, takvim.Gecmis.Count);
        Assert.Equal("Karma", Assert.Single(takvim.Yaklasan).AsiAdi);
        Assert.Equal("Kuduz", Assert.Single(takvim.Geciken).AsiAdi);
    }

    [Fact]
    public async Task Asi_takvimi_hayvan_adiyla_turkce_harf_duyarsiz_bulunur()
    {
        var sonuc = await o.Hayvanlar.AsiTakvimiAdIleAsync(o.Ayse, "  PAMUK ");
        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal("Pamuk", sonuc.Veri!.HayvanAdi);
    }

    [Fact]
    public async Task Baska_uyenin_hayvani_adla_veya_idyle_bulunamaz()
    {
        var adla = await o.Hayvanlar.AsiTakvimiAdIleAsync(o.Ali, "Pamuk");
        Assert.Equal(HataTuru.Bulunamadi, adla.HataTuru);
        Assert.Contains("Boncuk", adla.Hata); // kendi hayvanlarını hatırlatır, Pamuk'u değil

        Assert.Null(await o.Hayvanlar.GetirAsync(o.Ali, o.PamukId));
        Assert.Equal(HataTuru.Bulunamadi, (await o.Hayvanlar.SilAsync(o.Ali, o.PamukId)).HataTuru);
    }

    [Fact]
    public async Task Veteriner_sadece_randevulu_hayvanlari_gorur()
    {
        Assert.Null(await o.Hayvanlar.GetirAsync(o.DrElif, o.PamukId));

        await o.Randevular.OlusturAsync(o.Ayse, new RandevuOlusturIstegi(
            o.PamukId, TestOrtami.GenelMuayene, o.ElifId, TestOrtami.Saatte(10)));

        Assert.NotNull(await o.Hayvanlar.GetirAsync(o.DrElif, o.PamukId));
        Assert.Null(await o.Hayvanlar.GetirAsync(o.DrMert, o.PamukId));
    }

    [Fact]
    public async Task Eklenen_hayvanin_sahibi_her_zaman_oturumdaki_uyedir()
    {
        var sonuc = await o.Hayvanlar.EkleAsync(o.Ali, new EvcilHayvan
        {
            SahipId = "ayse", // kötü niyetli istek: başkası adına kayıt
            Ad = "Tekir", Tur = HayvanTuru.Kedi, DogumTarihi = new(2025, 3, 1), Kilo = 3
        });

        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal("ali", sonuc.Veri!.SahipId);
    }

    [Fact]
    public async Task Gecersiz_asi_tarihleri_reddedilir()
    {
        var sonuc = await o.Hayvanlar.AsiEkleAsync(o.Ayse, o.PamukId, new AsiKaydi
        {
            AsiAdi = "Karma", YapilmaTarihi = new(2026, 12, 1), SonrakiDozTarihi = new(2026, 11, 1)
        });
        Assert.False(sonuc.Basarili);
        Assert.Contains("sonra olmalıdır", sonuc.Hata);
    }

    [Fact]
    public async Task Randevusu_olan_hayvan_silinemez()
    {
        await o.Randevular.OlusturAsync(o.Ayse, new RandevuOlusturIstegi(
            o.PamukId, TestOrtami.GenelMuayene, o.ElifId, TestOrtami.Saatte(10)));

        var sonuc = await o.Hayvanlar.SilAsync(o.Ayse, o.PamukId);
        Assert.False(sonuc.Basarili);
        Assert.Contains("randevular", sonuc.Hata);
    }
}
