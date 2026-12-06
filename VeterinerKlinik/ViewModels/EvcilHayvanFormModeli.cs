using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

/// <summary>
/// Evcil hayvan ekleme/düzenleme formu. SahipId formdan ALINMAZ (üye için her zaman oturumdaki
/// kullanıcıdır); sadece Admin başka bir üye adına kayıt açarken SahipId seçebilir.
/// </summary>
public class EvcilHayvanFormModeli
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Türü")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Cinsiyeti")]
    public Cinsiyet? Cinsiyet { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Fotograf { get; set; }

    /// <summary>Sadece Admin kullanır: kaydın hangi üyeye ait olacağı.</summary>
    [Display(Name = "Sahibi")]
    public string? SahipId { get; set; }

    [ValidateNever] public string? MevcutFotografYolu { get; set; }
    [ValidateNever] public List<SelectListItem> Uyeler { get; set; } = [];

    public EvcilHayvan EntityyeDonustur() => new()
    {
        Ad = Ad.Trim(),
        Tur = Tur ?? HayvanTuru.Diger,
        Irk = string.IsNullOrWhiteSpace(Irk) ? null : Irk.Trim(),
        Cinsiyet = Cinsiyet,
        DogumTarihi = DogumTarihi ?? default,
        Kilo = Kilo ?? 0,
        SahipId = SahipId ?? string.Empty
    };

    public static EvcilHayvanFormModeli EntitydenOlustur(EvcilHayvan h) => new()
    {
        Id = h.Id,
        Ad = h.Ad,
        Tur = h.Tur,
        Irk = h.Irk,
        Cinsiyet = h.Cinsiyet,
        DogumTarihi = h.DogumTarihi,
        Kilo = h.Kilo,
        SahipId = h.SahipId,
        MevcutFotografYolu = h.FotografYolu
    };
}
