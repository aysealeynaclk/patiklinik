using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Areas.Admin.Models;

/// <summary>
/// Veteriner ekleme/düzenleme formu. Hem kullanıcı hesabı (ad, e-posta, şifre) hem de
/// veteriner bilgileri (unvan, uzmanlıklar, hizmetler) tek formda alınır.
/// </summary>
public class VeterinerFormModeli
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    /// <summary>Yeni hekimde zorunlu; düzenlemede boş bırakılırsa şifre değişmez.</summary>
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(50)]
    public string Unvan { get; set; } = "Vet. Hek.";

    [StringLength(1000)]
    [Display(Name = "Hakkında")]
    public string? Biyografi { get; set; }

    public bool Aktif { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> UzmanlikIdleri { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> HizmetIdleri { get; set; } = [];

    // Formu çizmek için seçenek listeleri (kullanıcıdan gelmez, doğrulanmaz).
    [ValidateNever] public List<SelectListItem> TumUzmanliklar { get; set; } = [];
    [ValidateNever] public List<SelectListItem> TumHizmetler { get; set; } = [];
}

/// <summary>Veteriner detay sayfasındaki "müsaitlik ekle" formu.</summary>
public class MusaitlikFormModeli
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? BaslangicSaati { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? BitisSaati { get; set; } = new(17, 0);
}
