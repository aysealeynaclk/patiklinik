using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

/// <summary>Sağ alt köşedeki sohbet penceresinin sunucu tarafı. Ziyaretçiye de açıktır; kişisel sorular giriş ister.</summary>
public class AsistanController(SohbetServisi sohbet) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sor(string? soru)
    {
        if (soru?.Length > SohbetServisi.EnUzunSoru)
            return BadRequest(new { hata = $"Soru en fazla {SohbetServisi.EnUzunSoru} karakter olabilir." });

        var ben = User.Identity?.IsAuthenticated == true ? KullaniciBaglami.Olustur(User) : null;
        var cevap = await sohbet.CevaplaAsync(ben, soru);
        return Json(new
        {
            metin = cevap.Metin,
            oneriler = cevap.Oneriler,
            baglanti = cevap.Baglanti is { } b ? new { metin = b.Metin, adres = Url.Content(b.Adres) } : null
        });
    }
}
