using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

/// <summary>Hekimin onaylı randevu için girdiği muayene notu formu.</summary>
public class MuayeneNotuFormModeli
{
    [Required(ErrorMessage = "Bulgular / teşhis zorunludur.")]
    [StringLength(2000, ErrorMessage = "En fazla 2000 karakter.")]
    [Display(Name = "Bulgular / Teşhis")]
    public string Bulgular { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "En fazla 2000 karakter.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Muayene Kilosu (kg)")]
    public decimal? Kilo { get; set; }
}
