using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

/// <summary>Klinikte verilen hizmet (muayene, aşı, kısırlaştırma...). Süresi randevu çakışma hesabında kullanılır.</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<Veteriner> Veterinerler { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
}
