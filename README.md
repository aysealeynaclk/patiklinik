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

### Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o| Veteriner : "hesabı"
    ApplicationUser ||--o{ EvcilHayvan : "sahibi"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "randevuları"
    Randevu ||--o| MuayeneNotu : "muayene notu"

    ApplicationUser {
        string Id PK
        string Email
        string Ad
        string Soyad
    }
    Klinik {
        int Id PK
        string Ad
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string KullaniciId FK
        string Unvan
        bool Aktif
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Bulgular
        string Tedavi
    }
```

**Tasarım kararları:**

- **Tek klinik:** `Klinik` tablosunda tek kayıt bulunur ve kliniğin çalışma saatlerini tutar.
- **Veteriner ve kullanıcı:** Her veteriner bir kullanıcı hesabına (`Veteriner` rolü) bağlıdır. Böylece hekimler giriş yapıp kendi randevularını yönetebilir.
- **Randevu kopyaları:** Randevu oluşturulurken hizmetin süresi ve ücreti randevuya kopyalanır. Hizmet fiyatı sonradan değişse de geçmiş randevular ve ciro raporu doğru kalır.
- **Çakışma aralığı:** `BitisZamani = BaslangicZamani + SureDakika`. Çakışma kontrolü bu aralık üzerinden yapılır.
- **Silme kuralları:** Randevusu olan hayvan, hekim veya hizmet silinemez (`Restrict`). Hayvan silinirse aşı kayıtları da silinir (`Cascade`).
- **Para ve kilo alanları:** SQLite `decimal` üzerinde SQL tarafında `SUM`/`ORDER BY` yapamadığı için bu alanlar veritabanında `double` olarak saklanır.

### Servis Katmanı ve İş Kuralları

İş kuralları `VeterinerKlinik/Services` klasöründe tek bir yerde yazılmıştır. MVC sayfaları, REST API ve MCP araçları bu servisleri ortak kullanır:

- **`RandevuServisi`**
  - Uygun saatleri hesaplar. Hekim müsaitliği, klinik saatleri, mevcut randevular ve hizmet süresi hesaba katılır; boş saatler 15'er dakikalık aralıklarla önerilir.
  - Çakışma kontrolü yapar ve çakışma varsa nedenini açıklar.
  - Randevuyu "Bekliyor" durumunda oluşturur.
  - Onay, red, iptal ve muayene notu işlemlerini yürütür.
- **`EvcilHayvanServisi`**
  - Hayvan ve aşı kayıtlarının CRUD işlemlerini yapar.
  - Aşı takvimini çıkarır: geçmiş, yaklaşan (60 gün içinde) ve gecikmiş dozlar.
  - Hayvanı adıyla arayabilir (MCP aracı için).
- **Yetkilendirme:** `GorunurRandevular` ve `GorunurHayvanlar` sorguları kimin neyi görebileceğini belirler. Admin her şeyi görür, veteriner yalnızca kendi randevularını, üye yalnızca kendi hayvanlarını görür. Yetkisiz bir id istendiğinde "bulunamadı" döner.

Bu kurallar `tests/VeterinerKlinik.Tests` içindeki 18 birim testiyle doğrulanır. Testler bellekte çalışan SQLite ve sabitlenmiş bir saat kullanır:

```bash
dotnet test tests/VeterinerKlinik.Tests
```

_(Ekran görüntüleri, REST API uçları ve MCP araçları proje ilerledikçe bu bölüme eklenecektir.)_

| Örnek hesap | E-posta | Şifre |
|---|---|---|
| Veteriner | elif.yilmaz@patiklinik.test | vet123 |
| Üye (Pamuk ve Karabaş'ın sahibi) | ornek.uye@patiklinik.test | uye123 |
  