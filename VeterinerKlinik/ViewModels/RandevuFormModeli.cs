using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.ViewModels;

/// <summary>
/// Randevu alma formu. Kullanıcı önce hayvan, hizmet ve tarih seçer; boş saatler AJAX ile
/// gelir ve bir saate tıklanınca VeterinerId + BaslangicZamani gizli alanlara yazılır.
/// İsterse listede olmayan bir saati elle de deneyebilir; sunucu neden uygun olmadığını söyler.
/// </summary>
public class RandevuFormModeli
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir hekim ve saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekime notunuz (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    /// <summary>Düzenleme sayfasında randevunun id'si; yeni randevuda null. Formdan değil, adresten gelir.</summary>
    [BindNever, ValidateNever] public int? DuzenlenenId { get; set; }

    [ValidateNever] public List<SelectListItem> Hayvanlar { get; set; } = [];
    [ValidateNever] public List<HizmetSecenegi> Hizmetler { get; set; } = [];
    [ValidateNever] public List<HekimSecenegi> Hekimler { get; set; } = [];
}

public record HizmetSecenegi(int Id, string Ad, int SureDakika, decimal Ucret);

/// <summary>Elle saat denemesi için hekim listesi; HizmetIdleri ile seçilen hizmete göre süzülür.</summary>
public record HekimSecenegi(int Id, string Ad, IReadOnlyList<int> HizmetIdleri);
