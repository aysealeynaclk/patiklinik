using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

/// <summary>
/// Tüm API controller'larının ortak tabanı. [ApiController] sayesinde model doğrulama hataları
/// otomatik olarak 400 + ProblemDetails döner. Servis katmanının Sonuc tipini doğru HTTP koduna çevirir:
/// Gecersiz → 400, Bulunamadi → 404, YetkiYok → 403.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiTemel : ControllerBase
{
    protected KullaniciBaglami Ben => KullaniciBaglami.Olustur(User);

    protected ActionResult Hata(Sonuc s) => Hata(s.HataTuru, s.Hata);
    protected ActionResult Hata<T>(Sonuc<T> s) => Hata(s.HataTuru, s.Hata);

    protected ActionResult Hata(HataTuru tur, string? mesaj) => tur switch
    {
        HataTuru.Bulunamadi => Problem(mesaj, statusCode: StatusCodes.Status404NotFound, title: "Bulunamadı"),
        HataTuru.YetkiYok => Problem(mesaj, statusCode: StatusCodes.Status403Forbidden, title: "Yetkiniz yok"),
        _ => Problem(mesaj, statusCode: StatusCodes.Status400BadRequest, title: "Geçersiz istek")
    };

    protected ActionResult BulunamadiCevabi(string mesaj) => Hata(HataTuru.Bulunamadi, mesaj);

    // ---------------------------------------------------------------- Entity → DTO dönüşümleri

    protected static HizmetDto HizmetDtoOlustur(Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);

    protected static RandevuDto RandevuDtoOlustur(Randevu r) => new(
        r.Id, r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum, r.Durum.GorunenAd(),
        r.EvcilHayvanId, r.EvcilHayvan?.Ad,
        r.VeterinerId, r.Veteriner?.Kullanici is { } k ? $"{r.Veteriner.Unvan} {k.AdSoyad}" : null,
        r.HizmetId, r.Hizmet?.Ad, r.SahipNotu, r.RedNedeni,
        r.MuayeneNotu is { } n ? new MuayeneNotuDto(n.Bulgular, n.Tedavi, n.Kilo, n.OlusturmaZamani) : null);
}
