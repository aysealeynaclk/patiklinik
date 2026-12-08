using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinik.Services;

public static class Yardimcilar
{
    /// <summary>Enum değerinin [Display(Name=...)] adını döner (ör. HayvanTuru.Kopek → "Köpek").</summary>
    public static string GorunenAd(this Enum deger) =>
        deger.GetType().GetMember(deger.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();

    /// <summary>Randevu durumunun Bootstrap rozet sınıfı.</summary>
    public static string RozetSinifi(this Models.RandevuDurumu durum) => durum switch
    {
        Models.RandevuDurumu.Bekliyor => "text-bg-warning",
        Models.RandevuDurumu.Onaylandi => "text-bg-success",
        Models.RandevuDurumu.Tamamlandi => "text-bg-primary",
        Models.RandevuDurumu.Reddedildi => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    /// <summary>Doğum tarihinden "2 yaş 3 ay" / "5 aylık" gibi okunur yaş metni üretir.</summary>
    public static string YasMetni(DateOnly dogum, DateOnly bugun)
    {
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month - (bugun.Day < dogum.Day ? 1 : 0);
        if (ay < 1) return "1 aylıktan küçük";
        if (ay < 12) return $"{ay} aylık";
        return ay % 12 == 0 ? $"{ay / 12} yaş" : $"{ay / 12} yaş {ay % 12} ay";
    }
}

/// <summary>
/// Evcil hayvan fotoğraflarını wwwroot/uploads/hayvanlar altına kaydeder.
/// Güvenlik: sadece jpg/png/webp, en fazla 2 MB; dosya adı rastgele (GUID) verilir,
/// kullanıcının gönderdiği ad hiç kullanılmaz.
/// </summary>
public class FotografServisi(IWebHostEnvironment ortam)
{
    public const long EnBuyukBoyut = 2 * 1024 * 1024;
    private static readonly Dictionary<string, string> IzinliTurler = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".webp"] = "image/webp"
    };

    public string? Dogrula(IFormFile? dosya)
    {
        if (dosya is null || dosya.Length == 0) return null;
        if (dosya.Length > EnBuyukBoyut) return "Fotoğraf en fazla 2 MB olabilir.";
        var uzanti = Path.GetExtension(dosya.FileName);
        if (!IzinliTurler.TryGetValue(uzanti, out var mime) || !string.Equals(dosya.ContentType, mime, StringComparison.OrdinalIgnoreCase))
            return "Sadece JPG, PNG veya WEBP fotoğraf yükleyebilirsiniz.";
        return null;
    }

    /// <summary>Dosyayı kaydeder ve tarayıcıdan erişilecek yolu döner (ör. /uploads/hayvanlar/abc.jpg).</summary>
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);
        var ad = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var akis = File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return $"/uploads/hayvanlar/{ad}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/hayvanlar/")) return;
        var tam = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(tam)) File.Delete(tam);
    }
}
