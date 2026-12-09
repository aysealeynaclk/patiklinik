using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// API veritabanı varlıklarını (entity) DOĞRUDAN döndürmez; sadece bu DTO'ları döndürür.
// Böylece şifre özeti, SahipId gibi iç alanlar dışarı sızmaz ve döngüsel ilişkiler JSON'u bozmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string Unvan, string? Biyografi,
    IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string VeterinerAdi, int BosSaatSayisi,
    string? IlkBosSaat, IReadOnlyList<string> BosSaatler);

public record UygunHekimlerCevabi(string Tarih, string Gun, HizmetDto Hizmet, IReadOnlyList<UygunHekimDto> Hekimler);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, string? Cinsiyet,
    DateOnly DogumTarihi, string Yas, decimal Kilo, string? FotografYolu, string? SahipAdi);

public record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi,
    int? KalanGun, string Durum, string? Notlar);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, int ToplamAsi,
    IReadOnlyList<AsiDto> Geciken, IReadOnlyList<AsiDto> Yaklasan, IReadOnlyList<AsiDto> Gecmis);

public record RandevuDto(int Id, DateTime BaslangicZamani, DateTime BitisZamani, int SureDakika,
    decimal Ucret, RandevuDurumu Durum, string DurumAdi, int EvcilHayvanId, string? EvcilHayvanAdi,
    int VeterinerId, string? VeterinerAdi, int HizmetId, string? HizmetAdi, string? SahipNotu,
    string? RedNedeni, MuayeneNotuDto? MuayeneNotu);

public record MuayeneNotuDto(string Bulgular, string? Tedavi, decimal? Kilo, DateTime OlusturmaZamani);

public record HizmetOzetiDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int Bekleyen,
    int Onaylanan, int Tamamlanan, int IptalVeyaRed, decimal Ciro, decimal OrtalamaUcret);

public record HizmetRaporuCevabi(DateOnly Baslangic, DateOnly Bitis, int ToplamRandevu,
    decimal ToplamCiro, IReadOnlyList<HizmetOzetiDto> Hizmetler);

// ---------------------------------------------------------------- İstek modelleri

public class GirisIstegi
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

public record GirisCevabi(string Id, string AdSoyad, string Email, IReadOnlyList<string> Roller);

public class RandevuOlusturDto
{
    [Required(ErrorMessage = "evcilHayvanId zorunludur.")] public int? EvcilHayvanId { get; set; }
    [Required(ErrorMessage = "hizmetId zorunludur.")] public int? HizmetId { get; set; }
    [Required(ErrorMessage = "veterinerId zorunludur.")] public int? VeterinerId { get; set; }

    /// <summary>Klinik yerel saati (İstanbul), ör. "2026-12-10T10:30".</summary>
    [Required(ErrorMessage = "baslangicZamani zorunludur.")] public DateTime? BaslangicZamani { get; set; }

    [StringLength(500)] public string? SahipNotu { get; set; }
}

public class RandevuKararDto
{
    /// <summary>"Onayla" veya "Reddet". Metin olarak alınır ki hatalı değerde anlaşılır bir mesaj dönebilelim.</summary>
    [Required(ErrorMessage = "karar zorunludur (Onayla / Reddet).")]
    [RegularExpression("(?i)^(onayla|reddet)$", ErrorMessage = "karar sadece 'Onayla' veya 'Reddet' olabilir.")]
    public string? Karar { get; set; }

    public OnayKarari KararDegeri() => Enum.Parse<OnayKarari>(Karar!, ignoreCase: true);
    [StringLength(500)] public string? RedNedeni { get; set; }
}
