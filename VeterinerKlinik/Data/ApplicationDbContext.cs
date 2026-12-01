using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

/// <summary>
/// Veritabanı bağlamı. IdentityDbContext'ten türediği için kullanıcı, rol vb.
/// Identity tabloları otomatik oluşur. Klinik varlıkları (Hizmet, Veteriner,
/// EvcilHayvan, Randevu...) sonraki adımda buraya DbSet olarak eklenecek.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
