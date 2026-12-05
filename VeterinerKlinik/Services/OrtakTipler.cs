using System.Security.Claims;
using VeterinerKlinik.Data;

namespace VeterinerKlinik.Services;

/// <summary>
/// Servis metotlarının ortak dönüş tipi. İş kuralı ihlalinde exception fırlatmak yerine
/// anlaşılır bir hata mesajı döneriz; MVC bunu ekranda, API 400 cevabında, MCP aracı
/// ise yapay zekâya açıklama olarak gösterir.
/// </summary>
public record Sonuc(bool Basarili, string? Hata, HataTuru HataTuru = HataTuru.Yok)
{
    public static Sonuc Tamam() => new(true, null);
    public static Sonuc Gecersiz(string hata) => new(false, hata, HataTuru.Gecersiz);
    public static Sonuc Bulunamadi(string hata) => new(false, hata, HataTuru.Bulunamadi);
    public static Sonuc YetkiYok(string hata) => new(false, hata, HataTuru.YetkiYok);
}

public record Sonuc<T>(bool Basarili, T? Veri, string? Hata, HataTuru HataTuru = HataTuru.Yok)
{
    public static Sonuc<T> Tamam(T veri) => new(true, veri, null);
    public static Sonuc<T> Gecersiz(string hata) => new(false, default, hata, HataTuru.Gecersiz);
    public static Sonuc<T> Bulunamadi(string hata) => new(false, default, hata, HataTuru.Bulunamadi);
    public static Sonuc<T> YetkiYok(string hata) => new(false, default, hata, HataTuru.YetkiYok);
}

/// <summary>API'nin doğru HTTP kodunu seçebilmesi için hatanın türü (400 / 404 / 403).</summary>
public enum HataTuru { Yok, Gecersiz, Bulunamadi, YetkiYok }

/// <summary>
/// İşlemi yapan kullanıcı. MVC, REST API ve MCP üçü de oturumdaki ClaimsPrincipal'dan
/// bunu üretip servise verir; böylece "kim neyi görebilir" kuralı tek yerde uygulanır.
/// </summary>
public record KullaniciBaglami(string Id, bool AdminMi, bool VeterinerMi)
{
    public static KullaniciBaglami Olustur(ClaimsPrincipal user) => new(
        user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Oturum açmış kullanıcı bulunamadı."),
        user.IsInRole(Roller.Admin),
        user.IsInRole(Roller.Veteriner));
}

/// <summary>
/// Klinik Türkiye saatine göre çalışır. Sunucu hangi saat diliminde olursa olsun
/// "şu an" İstanbul saatine çevrilir. TimeProvider enjekte edildiği için testlerde
/// sabit bir zaman verilebilir.
/// </summary>
public class KlinikSaati(TimeProvider zaman)
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateTime Simdi => TimeZoneInfo.ConvertTime(zaman.GetUtcNow(), Istanbul).DateTime;
    public DateOnly Bugun => DateOnly.FromDateTime(Simdi);
}
