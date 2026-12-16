using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Servislerin dışarıya verdiği sade veri tipleri. Entity'leri doğrudan döndürmek yerine
// bunları kullanmak döngüsel ilişkileri ve gereksiz alanları (ör. kullanıcı şifre özeti) önler.
// REST API ve MCP araçları da bu tipleri (veya bunlardan türetilen DTO'ları) döndürür.

/// <summary>Bir hekimin belirli bir gün için boş başlangıç saatleri.</summary>
public record UygunHekim(int VeterinerId, string VeterinerAdi, IReadOnlyList<DateTime> BosSaatler);

/// <summary>
/// Bir hekimin belirli bir gündeki bütün başlangıç saatleri; dolu olanlar nedeniyle birlikte gelir.
/// Hekim o gün çalışmıyorsa Calisiyor=false ve Saatler boştur.
/// </summary>
public record HekimGunu(
    int VeterinerId, string VeterinerAdi, IReadOnlyList<string> Uzmanliklar, bool Calisiyor, IReadOnlyList<SaatDurumu> Saatler);

/// <summary>Tek bir başlangıç saati. DoluNedeni null ise saat boştur.</summary>
public record SaatDurumu(DateTime Baslangic, string? DoluNedeni);

public record RandevuOlusturIstegi(
    int EvcilHayvanId,
    int HizmetId,
    int VeterinerId,
    DateTime BaslangicZamani,
    string? SahipNotu = null);

public record AsiBilgisi(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? Notlar);

/// <summary>Bir hayvanın aşı geçmişi ve yaklaşan / geciken dozları.</summary>
public record AsiTakvimi(
    int EvcilHayvanId,
    string HayvanAdi,
    IReadOnlyList<AsiBilgisi> Gecmis,
    IReadOnlyList<AsiBilgisi> Yaklasan,
    IReadOnlyList<AsiBilgisi> Geciken);

public record MuayeneNotuIstegi(string Bulgular, string? Tedavi, decimal? Kilo);

/// <summary>Randevu onay/red işlemi için hedef durum.</summary>
public enum OnayKarari { Onayla, Reddet }
