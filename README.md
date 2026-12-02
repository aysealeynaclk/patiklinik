# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B231210303
- **Adı Soyadı:** Ayşe Aleyna Çelik
- **Ders Grubu:** _(eklenecek)_
- **GitHub:** https://github.com/aysealeynaclk/veteriner_klinik_b231210303

## Proje Hakkında

Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi proje ödevi.

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama bir veteriner kliniğinin şu işlerini yönetir:

- Klinik hizmetleri (süre ve ücret bilgisiyle)
- Veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri
- Hayvan sahipleri ve evcil hayvanları, aşı kayıtları, muayene notları
- Çakışma kontrollü randevu sistemi ve onay mekanizması (Bekliyor / Onaylandı / Reddedildi)
- LINQ ile filtreleme yapan, DTO döndüren REST API
- Yapay zekâ asistanlarının çağırabileceği araçlar sunan bir MCP (Model Context Protocol) sunucusu

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Çalıştırma

Gereksinim: .NET 10 SDK. Veritabanı (SQLite, `veteriner.db`) ilk açılışta migration'larla otomatik oluşturulur; roller ve admin hesabı da otomatik eklenir.

```bash
dotnet tool restore
dotnet run --project VeterinerKlinik --urls http://localhost:5080
```

Ardından tarayıcıda `http://localhost:5080` adresine gidin.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b231210303@sakarya.edu.tr | sau |

> **Not:** Windows'ta *Akıllı Uygulama Denetimi* açıksa derlenen DLL engellenir. Bu durumda proje WSL (Ubuntu) içinde Linux .NET SDK ile çalıştırılır. `Directory.Build.props`, Linux derleme çıktılarını `obj/linux` ve `bin/linux` klasörlerine ayırır:
>
> ```bash
> cd /mnt/c/Users/<kullanici>/Documents/Projelerim/veteriner_klinik_b231210303
> ASPNETCORE_ENVIRONMENT=Development dotnet run --project VeterinerKlinik --urls http://localhost:5080
> ```

## Rapor

_(Proje ilerledikçe ER diyagramı, ekran görüntüleri, REST API uçları ve MCP araçları bu bölüme eklenecektir.)_
