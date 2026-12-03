using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

/// <summary>
/// Proje tek klinik üzerine kurulu (ödevde kabul ediliyor). Bu tablo kliniğin
/// genel bilgilerini ve çalışma saatlerini tutar; tek bir kayıt içerir.
/// </summary>
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    [Display(Name = "Cumartesi açık mı?")]
    public bool CumartesiAcik { get; set; } = true;

    [Display(Name = "Pazar açık mı?")]
    public bool PazarAcik { get; set; }
}
