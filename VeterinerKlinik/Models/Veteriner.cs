using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

/// <summary>
/// Veteriner hekim. Giriş yapabilmesi için bir kullanıcı hesabına (ApplicationUser, "Veteriner" rolü) bağlıdır.
/// Uzmanlık alanları ve verebildiği hizmetler çoka-çok ilişkidir.
/// </summary>
public class Veteriner
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser? Kullanici { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Vet. Hek.";

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = [];
    public ICollection<Hizmet> Hizmetler { get; set; } = [];
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
}

/// <summary>Uzmanlık alanı: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...</summary>
public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}

/// <summary>
/// Hekimin haftalık müsaitlik aralığı (ör. Pazartesi 09:00-13:00).
/// Randevular yalnızca bu aralıklara alınabilir.
/// </summary>
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
