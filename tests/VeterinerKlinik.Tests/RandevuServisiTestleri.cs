using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using static VeterinerKlinik.Tests.TestOrtami;

namespace VeterinerKlinik.Tests;

public class RandevuServisiTestleri : IDisposable
{
    private readonly TestOrtami o = new();
    public void Dispose() => o.Dispose();

    private Task<Sonuc<Randevu>> RandevuAl(KullaniciBaglami k, int hayvanId, int hizmetId, int veterinerId, DateTime zaman) =>
        o.Randevular.OlusturAsync(k, new RandevuOlusturIstegi(hayvanId, hizmetId, veterinerId, zaman));

    [Fact]
    public async Task Gecerli_randevu_Bekliyor_durumunda_olusur_ve_sure_ucret_kopyalanir()
    {
        var sonuc = await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10));

        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal(RandevuDurumu.Bekliyor, sonuc.Veri!.Durum);
        Assert.Equal(30, sonuc.Veri.SureDakika);
        Assert.Equal(750m, sonuc.Veri.Ucret);
        Assert.Equal(Saatte(10, 30), sonuc.Veri.BitisZamani);
    }

    [Fact]
    public async Task Hizmet_suresi_cakisma_hesabina_dahildir()
    {
        // 10:00'da 120 dk'lık kısırlaştırma → hekim 12:00'ye kadar dolu.
        Assert.True((await RandevuAl(o.Ayse, o.PamukId, Kisirlastirma, o.ElifId, Saatte(10))).Basarili);

        // 11:30 başlangıç saati olarak boş görünse de önceki randevunun içine düşer.
        var cakisan = await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.ElifId, Saatte(11, 30));
        Assert.False(cakisan.Basarili);
        Assert.Contains("başka bir randevusu var", cakisan.Hata);

        // 09:45 + 30 dk = 10:15 → yine çakışır (yeni randevunun süresi de dahil).
        Assert.False((await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.ElifId, Saatte(9, 45))).Basarili);

        // 12:00 tam bitişte başlayabilir; başka hekim aynı saatte müsaittir.
        Assert.True((await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.ElifId, Saatte(12))).Basarili);
        Assert.True((await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.MertId, Saatte(13))).Basarili);
    }

    [Fact]
    public async Task Musaitlik_disina_tasan_randevu_reddedilir()
    {
        // 16:00 + 120 dk = 18:00 → hekim 17:00'de çıkıyor.
        var sonuc = await RandevuAl(o.Ayse, o.PamukId, Kisirlastirma, o.ElifId, Saatte(16));
        Assert.False(sonuc.Basarili);
        Assert.Contains("müsait değil", sonuc.Hata);
    }

    [Fact]
    public async Task Hekimin_calismadigi_gune_randevu_alinamaz()
    {
        var sali = Saatte(10).AddDays(1);
        var sonuc = await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, sali);
        Assert.False(sonuc.Basarili);
        Assert.Contains("Salı", sonuc.Hata);
    }

    [Fact]
    public async Task Baskasinin_hayvani_icin_randevu_alinamaz()
    {
        var sonuc = await RandevuAl(o.Ali, o.PamukId, GenelMuayene, o.ElifId, Saatte(10));
        Assert.False(sonuc.Basarili);
        Assert.Equal(HataTuru.Bulunamadi, sonuc.HataTuru);
    }

    [Fact]
    public async Task Gecmis_zamana_ve_hekimin_vermedigi_hizmete_randevu_alinamaz()
    {
        Assert.Equal(HataTuru.Gecersiz, (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(7))).HataTuru);

        var sonuc = await RandevuAl(o.Ayse, o.PamukId, Kisirlastirma, o.MertId, Saatte(10));
        Assert.False(sonuc.Basarili);
        Assert.Contains("vermiyor", sonuc.Hata);
    }

    [Fact]
    public async Task Uygun_saatler_dolu_araliklari_ve_hizmet_suresini_dikkate_alir()
    {
        await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10)); // 10:00-10:30 dolu

        var sonuc = await o.Randevular.UygunSaatleriGetirAsync(GenelMuayene, Pazartesi, o.ElifId);
        var saatler = Assert.Single(sonuc.Veri!).BosSaatler;

        Assert.Equal(Saatte(9), saatler[0]);
        Assert.Contains(Saatte(9, 30), saatler);       // 09:30-10:00 sığar
        Assert.DoesNotContain(Saatte(9, 45), saatler); // 09:45-10:15 çakışır
        Assert.DoesNotContain(Saatte(10), saatler);
        Assert.DoesNotContain(Saatte(10, 15), saatler);
        Assert.Contains(Saatte(10, 30), saatler);
        Assert.Equal(Saatte(16, 30), saatler[^1]);     // son slot: 16:30-17:00
    }

    [Fact]
    public async Task Dolu_saatler_islem_suresince_kapali_ve_nedeniyle_listelenir()
    {
        await RandevuAl(o.Ayse, o.PamukId, Kisirlastirma, o.ElifId, Saatte(10)); // 10:00-12:00 dolu

        var gunler = (await o.Randevular.HekimGunleriniGetirAsync(GenelMuayene, Pazartesi)).Veri!;
        var elif = gunler.Single(h => h.VeterinerId == o.ElifId).Saatler.ToDictionary(s => s.Baslangic, s => s.DoluNedeni);

        Assert.Null(elif[Saatte(9, 30)]);
        Assert.Contains("yetişmez", elif[Saatte(9, 45)]);         // 30 dk'lık muayene 10:00'dan önce bitmez
        Assert.Contains("10:00-12:00", elif[Saatte(10)]);
        Assert.Contains("10:00-12:00", elif[Saatte(11, 45)]);     // işlem bitene kadar kapalı
        Assert.Null(elif[Saatte(12)]);
        // Kapanma yalnızca o hekim içindir.
        Assert.All(gunler.Single(h => h.VeterinerId == o.MertId).Saatler, s => Assert.Null(s.DoluNedeni));
    }

    [Fact]
    public async Task Calismayan_hekim_listede_calismiyor_olarak_gelir()
    {
        var sali = Pazartesi.AddDays(1);
        var gunler = (await o.Randevular.HekimGunleriniGetirAsync(GenelMuayene, sali)).Veri!;

        Assert.Equal(2, gunler.Count);
        Assert.All(gunler, h => { Assert.False(h.Calisiyor); Assert.Empty(h.Saatler); });
        Assert.Empty((await o.Randevular.UygunSaatleriGetirAsync(GenelMuayene, sali)).Veri!); // API/MCP listesi boş
    }

    [Fact]
    public async Task Reddedilen_randevu_saati_bosaltir()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        Assert.True((await o.Randevular.KararVerAsync(o.DrElif, r.Id, OnayKarari.Reddet, "Hekim izinli")).Basarili);

        var tekrar = await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.ElifId, Saatte(10));
        Assert.True(tekrar.Basarili, tekrar.Hata);
    }

    [Fact]
    public async Task Sadece_ilgili_hekim_veya_admin_onaylayabilir()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;

        Assert.Equal(HataTuru.YetkiYok, (await o.Randevular.KararVerAsync(o.DrMert, r.Id, OnayKarari.Onayla)).HataTuru);
        Assert.Equal(HataTuru.YetkiYok, (await o.Randevular.KararVerAsync(o.Ayse, r.Id, OnayKarari.Onayla)).HataTuru);
        Assert.True((await o.Randevular.KararVerAsync(o.DrElif, r.Id, OnayKarari.Onayla)).Basarili);

        // Onaylanmış randevu tekrar onaylanamaz.
        Assert.Equal(HataTuru.Gecersiz, (await o.Randevular.KararVerAsync(o.Admin, r.Id, OnayKarari.Onayla)).HataTuru);
    }

    [Fact]
    public async Task Muayene_notu_randevuyu_tamamlar_ve_kiloyu_gunceller()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        Assert.False((await o.Randevular.MuayeneNotuEkleAsync(o.DrElif, r.Id, new("Sağlıklı", null, null))).Basarili); // henüz onaylanmadı

        await o.Randevular.KararVerAsync(o.DrElif, r.Id, OnayKarari.Onayla);
        var sonuc = await o.Randevular.MuayeneNotuEkleAsync(o.DrElif, r.Id, new("Genel durum iyi", "Vitamin", 4.5m));

        Assert.True(sonuc.Basarili, sonuc.Hata);
        o.Db.ChangeTracker.Clear();
        Assert.Equal(RandevuDurumu.Tamamlandi, o.Db.Randevular.Find(r.Id)!.Durum);
        Assert.Equal(4.5m, o.Db.EvcilHayvanlar.Find(o.PamukId)!.Kilo);
    }

    [Fact]
    public async Task Her_kullanici_sadece_yetkili_oldugu_randevulari_gorur()
    {
        var ayseninki = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        var alininki = (await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.MertId, Saatte(10))).Veri!;

        Assert.Null(await o.Randevular.GetirAsync(o.Ali, ayseninki.Id));   // id değiştirme koruması
        Assert.NotNull(await o.Randevular.GetirAsync(o.Ayse, ayseninki.Id));
        Assert.Null(await o.Randevular.GetirAsync(o.DrElif, alininki.Id)); // başka hekimin randevusu
        Assert.Equal(2, o.Randevular.GorunurRandevular(o.Admin).Count());
    }

    private Task<Sonuc<Randevu>> Duzenle(KullaniciBaglami k, int id, int hayvanId, int hizmetId, int veterinerId, DateTime zaman) =>
        o.Randevular.GuncelleAsync(k, id, new RandevuOlusturIstegi(hayvanId, hizmetId, veterinerId, zaman, "yeni not"));

    [Fact]
    public async Task Bekleyen_randevu_duzenlenir_ve_kendisiyle_cakismaz()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;

        // 10:15, randevunun eski aralığının (10:00-10:30) içinde; yine de kabul edilmeli.
        var sonuc = await Duzenle(o.Ayse, r.Id, o.PamukId, GenelMuayene, o.ElifId, Saatte(10, 15));
        Assert.True(sonuc.Basarili, sonuc.Hata);

        // Hizmet değişince süre, bitiş ve ücret de değişir.
        Assert.True((await Duzenle(o.Ayse, r.Id, o.PamukId, Kisirlastirma, o.ElifId, Saatte(13))).Basarili);
        o.Db.ChangeTracker.Clear();
        var son = o.Db.Randevular.Find(r.Id)!;
        Assert.Equal(120, son.SureDakika);
        Assert.Equal(Saatte(15), son.BitisZamani);
        Assert.Equal(o.Db.Hizmetler.Find(Kisirlastirma)!.Ucret, son.Ucret);
        Assert.Equal("yeni not", son.SahipNotu);
        Assert.Equal(RandevuDurumu.Bekliyor, son.Durum);
    }

    [Fact]
    public async Task Duzenlemede_cakisma_ve_sahiplik_kontrol_edilir()
    {
        var ayseninki = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        await RandevuAl(o.Ali, o.BoncukId, GenelMuayene, o.ElifId, Saatte(11));

        var cakisan = await Duzenle(o.Ayse, ayseninki.Id, o.PamukId, GenelMuayene, o.ElifId, Saatte(11, 15));
        Assert.Contains("başka bir randevusu var", cakisan.Hata);

        // Başkasının randevusu ve kendi randevusuna başkasının hayvanını yazmak: ikisi de "bulunamadı".
        Assert.Equal(HataTuru.Bulunamadi, (await Duzenle(o.Ali, ayseninki.Id, o.BoncukId, GenelMuayene, o.ElifId, Saatte(14))).HataTuru);
        Assert.Equal(HataTuru.Bulunamadi, (await Duzenle(o.Ayse, ayseninki.Id, o.BoncukId, GenelMuayene, o.ElifId, Saatte(14))).HataTuru);
        Assert.Equal(HataTuru.Bulunamadi, (await Duzenle(o.DrElif, ayseninki.Id, o.PamukId, GenelMuayene, o.ElifId, Saatte(14))).HataTuru);

        o.Db.ChangeTracker.Clear();
        Assert.Equal(Saatte(10), o.Db.Randevular.Find(ayseninki.Id)!.BaslangicZamani); // hiçbiri kaydedilmedi
    }

    [Fact]
    public async Task Onaylanmis_randevu_duzenlenemez()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        await o.Randevular.KararVerAsync(o.DrElif, r.Id, OnayKarari.Onayla);

        Assert.Equal(HataTuru.Gecersiz, (await Duzenle(o.Ayse, r.Id, o.PamukId, GenelMuayene, o.ElifId, Saatte(12))).HataTuru);
    }

    [Fact]
    public async Task Duzenlenen_randevunun_kendi_saati_bos_listelenir()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;

        var sonuc = await o.Randevular.UygunSaatleriGetirAsync(GenelMuayene, Pazartesi, o.ElifId, r.Id);
        Assert.Contains(Saatte(10), Assert.Single(sonuc.Veri!).BosSaatler);
    }

    [Fact]
    public async Task Randevuyu_sadece_admin_siler_tamamlanan_silinemez()
    {
        var r = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        Assert.Equal(HataTuru.YetkiYok, (await o.Randevular.SilAsync(o.Ayse, r.Id)).HataTuru);
        Assert.Equal(HataTuru.YetkiYok, (await o.Randevular.SilAsync(o.DrElif, r.Id)).HataTuru);
        Assert.True((await o.Randevular.SilAsync(o.Admin, r.Id)).Basarili);
        Assert.Equal(HataTuru.Bulunamadi, (await o.Randevular.SilAsync(o.Admin, r.Id)).HataTuru);

        var t = (await RandevuAl(o.Ayse, o.PamukId, GenelMuayene, o.ElifId, Saatte(10))).Veri!;
        await o.Randevular.KararVerAsync(o.DrElif, t.Id, OnayKarari.Onayla);
        await o.Randevular.MuayeneNotuEkleAsync(o.DrElif, t.Id, new("Sağlıklı", null, null));
        Assert.Equal(HataTuru.Gecersiz, (await o.Randevular.SilAsync(o.Admin, t.Id)).HataTuru);
    }
}
