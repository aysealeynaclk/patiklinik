using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Mcp;

/// <summary>
/// Kullanıcıya özel MCP erişim anahtarı. MCP istemcisi (VS Code, MCP Inspector vb.)
/// bu anahtarı "Authorization: Bearer pk_..." başlığıyla gönderir; sunucu anahtarın sahibini bulur
/// ve araçlar o kullanıcının yetkisiyle çalışır.
///
/// Güvenlik:
///  - Anahtar veritabanına AÇIK METİN OLARAK YAZILMAZ; sadece SHA-256 özeti saklanır
///    (Identity'nin hazır AspNetUserTokens tablosunda, yeni migration gerekmez).
///  - Anahtar kullanıcıya yalnızca oluşturulduğu anda bir kez gösterilir.
///  - Yeni anahtar üretmek eskisini geçersiz kılar; kullanıcı anahtarını silebilir.
/// </summary>
public class McpAnahtarServisi(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
{
    public const string Saglayici = "PatiKlinik";
    public const string TokenAdi = "McpErisimAnahtari";
    private const string OnEk = "pk_";

    /// <summary>Yeni anahtar üretir, özetini kaydeder ve açık anahtarı (tek seferlik) döner.</summary>
    public async Task<string> OlusturAsync(ApplicationUser kullanici)
    {
        var anahtar = OnEk + Base64UrlTextEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        await userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi, Ozet(anahtar));
        return anahtar;
    }

    public Task SilAsync(ApplicationUser kullanici) =>
        userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi);

    public async Task<bool> VarMiAsync(ApplicationUser kullanici) =>
        await userManager.GetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi) is not null;

    /// <summary>Anahtarın sahibini bulur; geçersizse null.</summary>
    public async Task<ApplicationUser?> SahibiniBulAsync(string anahtar)
    {
        if (!anahtar.StartsWith(OnEk, StringComparison.Ordinal) || anahtar.Length > 100) return null;
        var ozet = Ozet(anahtar);
        var kullaniciId = await db.UserTokens.AsNoTracking()
            .Where(t => t.LoginProvider == Saglayici && t.Name == TokenAdi && t.Value == ozet)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();
        return kullaniciId is null ? null : await userManager.FindByIdAsync(kullaniciId);
    }

    private static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}

/// <summary>
/// "McpAnahtari" kimlik doğrulama şeması: Bearer başlığındaki anahtardan kullanıcıyı bulur ve
/// Identity'nin claim fabrikasıyla (roller dahil) ClaimsPrincipal oluşturur.
/// </summary>
public class McpAnahtariDogrulayici(
    IOptionsMonitor<AuthenticationSchemeOptions> secenekler,
    ILoggerFactory gunluk,
    UrlEncoder kodlayici,
    McpAnahtarServisi anahtarlar,
    IUserClaimsPrincipalFactory<ApplicationUser> claimFabrikasi)
    : AuthenticationHandler<AuthenticationSchemeOptions>(secenekler, gunluk, kodlayici)
{
    public const string Sema = "McpAnahtari";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var kullanici = await anahtarlar.SahibiniBulAsync(baslik["Bearer ".Length..].Trim());
        if (kullanici is null)
            return AuthenticateResult.Fail("Geçersiz MCP erişim anahtarı.");

        var principal = await claimFabrikasi.CreateAsync(kullanici);
        var kimlik = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(principal.Claims, Sema));
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Sema));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"PatiKlinik MCP\"";
        return Response.WriteAsJsonAsync(new
        {
            hata = "MCP erişim anahtarı gerekli veya geçersiz.",
            cozum = "Sitede sayfanın altındaki 'MCP Erişimi' bağlantısından anahtar oluşturup 'Authorization: Bearer <anahtar>' başlığıyla gönderin."
        });
    }
}
