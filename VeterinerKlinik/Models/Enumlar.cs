using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public enum HayvanTuru
{
    Kedi = 1,
    [Display(Name = "Köpek")] Kopek = 2,
    [Display(Name = "Kuş")] Kus = 3,
    [Display(Name = "Tavşan")] Tavsan = 4,
    Hamster = 5,
    [Display(Name = "Sürüngen")] Surungen = 6,
    [Display(Name = "Diğer")] Diger = 99
}

public enum Cinsiyet
{
    [Display(Name = "Dişi")] Disi = 1,
    Erkek = 2
}

/// <summary>
/// Randevu yaşam döngüsü: üye randevu alınca "Bekliyor" olarak oluşur;
/// Admin veya ilgili veteriner onaylar ya da reddeder. Muayene notu girilince "Tamamlandi" olur.
/// </summary>
public enum RandevuDurumu
{
    Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}
