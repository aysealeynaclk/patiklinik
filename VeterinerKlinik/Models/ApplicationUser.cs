using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

/// <summary>
/// Sistemdeki tüm kullanıcılar (Admin, Veteriner, Üye) bu sınıftan türetilir.
/// IdentityUser; e-posta, şifre özeti, telefon gibi alanları zaten içerir,
/// biz sadece Ad ve Soyad alanlarını ekliyoruz.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    public string AdSoyad => $"{Ad} {Soyad}";
}
