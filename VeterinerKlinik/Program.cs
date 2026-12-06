using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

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
});

// --- Servis katmanı: iş kuralları tek yerde; MVC, REST API ve MCP aynı servisleri kullanır ---
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<KlinikSaati>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<EvcilHayvanServisi>();
builder.Services.AddSingleton<FotografServisi>();

builder.Services.AddControllersWithViews();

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
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
