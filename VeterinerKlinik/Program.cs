using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.Mcp;

var builder = WebApplication.CreateBuilder(args);

// --- Veritabanı (SQLite, EF Core) ---
var baglanti = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi bulunamadı.");
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(baglanti));

// --- Kimlik (ASP.NET Core Identity) ---
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        // Ödevde admin şifresi "sau" olarak istendiği için şifre kuralları gevşetildi.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API istemcileri HTML giriş sayfasına yönlendirilmez; doğrudan 401 / 403 alır.
    static bool ApiIstegi(HttpRequest r) => r.Path.StartsWithSegments("/api");
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (!ApiIstegi(ctx.Request)) { ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask; }
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return ctx.Response.WriteAsJsonAsync(new { status = 401, title = "Giriş gerekli", detail = "Önce POST /api/hesap/giris ile oturum açın." });
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (!ApiIstegi(ctx.Request)) { ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask; }
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return ctx.Response.WriteAsJsonAsync(new { status = 403, title = "Yetkiniz yok", detail = "Bu işlem için rolünüz yeterli değil." });
    };
});

// --- Servis katmanı: iş kuralları tek yerde; MVC, REST API ve MCP aynı servisleri kullanır ---
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<KlinikSaati>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddScoped<SohbetServisi>();
builder.Services.AddSingleton<FotografServisi>();

// --- MCP sunucusu: yapay zekâ asistanları aynı servisleri araç olarak kullanır ---
// Kimlik: kullanıcıya özel "Bearer pk_..." anahtarı (Mcp/McpAnahtari.cs).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<McpAnahtarServisi>();
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, McpAnahtariDogrulayici>(McpAnahtariDogrulayici.Sema, null);
builder.Services.AddAuthorization(o => o.AddPolicy("McpKullanicisi", p => p
    .AddAuthenticationSchemes(McpAnahtariDogrulayici.Sema)
    .RequireAuthenticatedUser()));
builder.Services.AddMcpServer(o => o.ServerInfo = new() { Name = "PatiKlinik", Version = "1.0.0" })
    .WithHttpTransport(o => o.Stateless = true) // her istek bağımsız; kullanıcı her istekte anahtardan bulunur
    // Türkçe karakterler (ş, ğ, ı) araç çıktısında ş gibi kaçışlanmadan okunur yazılsın.
    .WithTools<KlinikAraclari>(new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()
    });

builder.Services.AddControllersWithViews()
    // API'de enum'lar sayı yerine okunur metin olarak döner/alınır ("Bekliyor", "Onayla").
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    // [ApiController]'ın otomatik doğrulama cevabının başlığını Türkçeleştir.
    if (ctx.ProblemDetails.Title == "One or more validation errors occurred.")
        ctx.ProblemDetails.Title = "Gönderilen veriler geçersiz.";
});

var app = builder.Build();

await SeedData.CalistirAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Türkçe kültür: tarih/para biçimi (06.12.2026, 750,00) ve formlardaki "750,50" gibi
// virgüllü ondalık değerlerin doğru okunması için.
var turkce = new System.Globalization.CultureInfo("tr-TR");
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

// Çalışma anında yüklenen evcil hayvan fotoğrafları (wwwroot/uploads) için;
// MapStaticAssets yalnızca derleme anında bilinen dosyaları sunar.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli "Areas/Admin" altında: /Admin/Panel
// MCP uç noktası: POST /mcp (Streamable HTTP). Anahtarsız istekler 401 alır.
app.MapMcp("/mcp").RequireAuthorization("McpKullanicisi");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
