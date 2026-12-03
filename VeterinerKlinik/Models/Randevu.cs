using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

/// <summary>
/// Randevu. Hizmetin süresi ve ücreti randevu oluşturulurken kopyalanır (SureDakika, Ucret);
/// böylece hizmetin fiyatı sonradan değişse bile geçmiş randevular ve ciro raporu doğru kalır.
/// BitisZamani = BaslangicZamani + SureDakika; çakışma kontrolü bu aralık üzerinden yapılır.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }
}

/// <summary>Tamamlanan randevu için hekimin girdiği muayene notu (randevu ile bire-bir).</summary>
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [Required(ErrorMessage = "Bulgular zorunludur.")]
    [StringLength(2000)]
    [Display(Name = "Bulgular / Teşhis")]
    public string Bulgular { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [Range(0.01, 200)]
    [Display(Name = "Muayene Kilosu (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Kayıt Zamanı")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}
