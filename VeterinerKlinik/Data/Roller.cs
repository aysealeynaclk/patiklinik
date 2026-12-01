namespace VeterinerKlinik.Data;

/// <summary>
/// Rol adları tek yerde sabit olarak tutulur; böylece [Authorize(Roles = Roller.Admin)]
/// gibi kullanımlarda yazım hatası yapılmaz.
/// </summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Tumu = [Admin, Veteriner, Uye];
}
