# 🐾 PatiKlinik: Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B231210303
- **Adı Soyadı:** Ayşe Aleyna Çelik
- **Ders Grubu:** 1. Öğretim B Grubu
- **GitHub:** https://github.com/aysealeynaclk/patiklinik

## Proje Hakkında

Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi proje ödevi.

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama bir veteriner kliniğinin şu işlerini yönetir:

- Klinik hizmetleri (süre ve ücret bilgisiyle)
- Veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri
- Hayvan sahipleri ve evcil hayvanları, aşı kayıtları, muayene notları
- Çakışma kontrollü randevu sistemi ve onay mekanizması (Bekliyor / Onaylandı / Reddedildi)
- LINQ ile filtreleme yapan, DTO döndüren REST API
- Sağ alt köşede, kullanıcının kendi kayıtlarından cevap veren kural tabanlı sohbet asistanı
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
> cd /mnt/c/Users/<kullanici>/Documents/Projelerim/patiklinik
> ASPNETCORE_ENVIRONMENT=Development dotnet run --project VeterinerKlinik --urls http://localhost:5080
> ```

## Rapor

### Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran/01-ana-sayfa.png) | **Üye ol: istemci tarafı doğrulama** ![Üye ol](docs/ekran/02-uye-ol.png) |
| **Üye: Hayvanlarım** ![Hayvanlarım](docs/ekran/03-hayvanlarim.png) | **Üye: Hayvan detayı ve aşı kartı** (60 gün içindeki dozlar vurgulanır) ![Aşı kartı](docs/ekran/04-hayvan-detay-asi-takvimi.png) |
| **Üye: Randevu al** (önce hekim, sonra saat seçilir; dolu saatler kapalı görünür) ![Randevu al](docs/ekran/05-randevu-al.png) | **Üye: Randevularım** ![Randevularım](docs/ekran/06-randevularim.png) |
| **Üye: Randevu düzenleme** (mevcut saat seçili gelir) ![Randevu düzenle](docs/ekran/13-randevu-duzenle.png) | **Admin: Randevu silme onayı** ![Randevu sil](docs/ekran/14-randevu-sil.png) |
| **Veteriner: Hekim paneli** ![Hekim paneli](docs/ekran/08-hekim-paneli.png) | **Veteriner: Randevu onay / red** ![Randevu detayı](docs/ekran/09-randevu-detay-hekim.png) |
| **Admin: Genel bakış** ![Admin paneli](docs/ekran/10-admin-paneli.png) | **Admin: Hizmet yönetimi (CRUD)** ![Hizmetler](docs/ekran/11-admin-hizmetler.png) |
| **Admin: Veteriner yönetimi** ![Veterinerler](docs/ekran/12-admin-veterinerler.png) | **Yapay zekâ asistanı (MCP) erişim anahtarı** ![MCP anahtarı](docs/ekran/07-mcp-anahtari.png) |
| **Üye: Sohbet asistanı** (her sayfada, sağ alt köşede) ![Sohbet asistanı](docs/ekran/15-sohbet-asistani.png) | |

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
  - Uygun saatleri hesaplar. Hekim müsaitliği, klinik saatleri, mevcut randevular ve hizmet süresi hesaba katılır; saatler 15'er dakikalık aralıklarla listelenir. Randevu formunda önce hekim seçilir; dolu saatler işlem süresi boyunca kapalı görünür ve tıklanınca nedeni yazılır.
  - Çakışma kontrolü yapar ve çakışma varsa nedenini açıklar.
  - Randevuyu "Bekliyor" durumunda oluşturur.
  - Bekleyen randevuyu düzenler (sahibi veya Admin). Oluşturmadaki bütün kontroller yeniden çalışır; randevu kendisiyle çakışıyor sayılmaz.
  - Randevu kaydını siler (yalnızca Admin). Muayene notu ve ciro kaydı korunsun diye tamamlanmış randevu silinemez; üyeler silmek yerine iptal eder.
  - Onay, red, iptal ve muayene notu işlemlerini yürütür.
- **`EvcilHayvanServisi`**
  - Hayvan ve aşı kayıtlarının CRUD işlemlerini yapar.
  - Aşı takvimini çıkarır: geçmiş, yaklaşan (60 gün içinde) ve gecikmiş dozlar.
  - Hayvanı adıyla arayabilir (MCP aracı için).
- **`SohbetServisi`**
  - Sağ alt köşedeki sohbet penceresinin cevaplarını üretir. Kural tabanlıdır: sorudaki anahtar kelimelerden konuyu, hayvanı, hizmeti ve tarihi bulur. Dil modeli veya dış servis kullanmaz; API anahtarı gerektirmez.
  - Hayvanlar, aşılar, randevular, hizmetler, hekimler, klinik bilgileri ve boş saatlerle ilgili soruları yukarıdaki servislerle cevaplar.
  - Veri yazmaz; randevu isteğinde seçimleri doldurulmuş forma yönlendirir. Ziyaretçiden kişisel sorularda giriş ister.
- **Yetkilendirme:** `GorunurRandevular` ve `GorunurHayvanlar` sorguları kimin neyi görebileceğini belirler. Admin her şeyi görür, veteriner yalnızca kendi randevularını, üye yalnızca kendi hayvanlarını görür. Yetkisiz bir id istendiğinde "bulunamadı" döner.

Bu kurallar `tests/VeterinerKlinik.Tests` içindeki 44 birim testiyle doğrulanır. Testler bellekte çalışan SQLite ve sabitlenmiş bir saat kullanır:

```bash
dotnet test tests/VeterinerKlinik.Tests
```

### REST API

API, MVC sayfalarıyla aynı servis katmanını ve aynı oturum çerezini kullanır. Bütün cevaplar JSON'dur ve veritabanı nesneleri yerine **DTO** döner; şifre özeti, sahip id'si gibi iç alanlar dışarı çıkmaz. Hatalar standart `ProblemDetails` biçimindedir.

| HTTP kodu | Ne zaman döner |
|---|---|
| `200 OK` / `204 No Content` | İşlem başarılı (204: gövdesiz başarılı işlem, ör. iptal) |
| `201 Created` | Randevu oluşturuldu; `Location` başlığı yeni kaydı gösterir |
| `400 Bad Request` | Eksik/geçersiz veri, çakışan saat, geçmiş tarih |
| `401 Unauthorized` | Oturum açılmamış |
| `403 Forbidden` | Rol yetmiyor (ör. üye rapor istiyor) |
| `404 Not Found` | Kayıt yok **veya başkasına ait** (varlığı sızdırılmaz) |

| Yöntem | Adres | Kim | Açıklama ve LINQ filtreleri |
|---|---|---|---|
| POST | `/api/hesap/giris` | herkes | `{ "email", "sifre" }` ile oturum açar, çerez döner |
| GET | `/api/hesap/ben` | giriş yapmış | Oturumdaki kullanıcı ve rolleri |
| POST | `/api/hesap/cikis` | giriş yapmış | Oturumu kapatır |
| GET | `/api/hizmetler` | herkes | `arama`, `enFazlaUcret`, `siralama=ucret\|sure\|ad` |
| GET | `/api/hizmetler/{id}` | herkes | Tek hizmet |
| GET | `/api/veterinerler` | herkes | `hizmetId`, `uzmanlik` |
| GET | `/api/veterinerler/uygun` | herkes | **Belirli tarihte uygun veterinerler:** `hizmetId`, `tarih`, isteğe bağlı `saatSonra`; boş saati çok olan önce |
| GET | `/api/evcil-hayvanlar` | giriş yapmış | Kendi hayvanları: `tur`, `arama`, `geciken=true` (dozu gecikmiş olanlar) |
| GET | `/api/evcil-hayvanlar/{id}` | giriş yapmış | Tek hayvan |
| GET | `/api/evcil-hayvanlar/{id}/asilar` | giriş yapmış | **Aşı geçmişi ve yaklaşan dozlar:** `gun` (yaklaşan sayılacak gün, varsayılan 60) |
| GET | `/api/randevular` | giriş yapmış | `durum`, `baslangic`, `bitis`, `veterinerId`, `evcilHayvanId`, `hizmetId` |
| GET | `/api/randevular/{id}` | giriş yapmış | Tek randevu (muayene notuyla) |
| POST | `/api/randevular` | Üye, Admin | Randevu oluşturur (`Bekliyor`) |
| PUT | `/api/randevular/{id}` | Üye, Admin | Bekleyen randevuyu günceller (gövde POST ile aynı) |
| DELETE | `/api/randevular/{id}` | Admin | Randevu kaydını siler (tamamlanmışsa `400`) |
| POST | `/api/randevular/{id}/iptal` | Üye, Admin | Randevuyu iptal eder |
| PUT | `/api/randevular/{id}/karar` | Veteriner, Admin | `{ "karar": "Onayla" }` veya `{ "karar": "Reddet", "redNedeni": "..." }` |
| GET | `/api/raporlar/hizmetler` | Admin | **Hizmet türüne göre randevu sayısı ve ciro:** `baslangic`, `bitis` (varsayılan: bu ay) |

**Örnek 1: oturum açıp belirli bir günde uygun hekimleri sorgulamak**

```bash
curl -c cerez.txt -H "Content-Type: application/json" \
     -d '{"email":"ornek.uye@patiklinik.test","sifre":"uye123"}' \
     http://localhost:5080/api/hesap/giris

curl "http://localhost:5080/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10&saatSonra=15:00"
```

```json
{
  "tarih": "2026-12-10",
  "gun": "Perşembe",
  "hizmet": { "id": 1, "ad": "Genel Muayene", "aciklama": "Genel sağlık kontrolü ve fiziki muayene.", "sureDakika": 30, "ucret": 750 },
  "hekimler": [
    { "veterinerId": 1, "veterinerAdi": "Vet. Hek. Elif Yılmaz", "bosSaatSayisi": 7, "ilkBosSaat": "15:00",
      "bosSaatler": ["15:00", "15:15", "15:30", "15:45", "16:00", "16:15", "16:30"] }
  ]
}
```

**Örnek 2: randevu oluşturmak (201) ve aynı saate ikinci randevu (400)**

```bash
curl -b cerez.txt -H "Content-Type: application/json" \
     -d '{"evcilHayvanId":2,"hizmetId":1,"veterinerId":1,"baslangicZamani":"2026-12-10T15:00","sahipNotu":"API ile alındı"}' \
     http://localhost:5080/api/randevular
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5080/api/randevular/4

{ "id": 4, "baslangicZamani": "2026-12-10T15:00:00", "bitisZamani": "2026-12-10T15:30:00", "sureDakika": 30,
  "ucret": 750, "durum": "Bekliyor", "durumAdi": "Bekliyor", "evcilHayvanId": 2, "evcilHayvanAdi": "Karabaş",
  "veterinerId": 1, "veterinerAdi": "Vet. Hek. Elif Yılmaz", "hizmetId": 1, "hizmetAdi": "Genel Muayene",
  "sahipNotu": "API ile alındı", "redNedeni": null, "muayeneNotu": null }
```

```json
HTTP/1.1 400 Bad Request

{ "title": "Geçersiz istek", "status": 400,
  "detail": "Hekimin 10.12.2026 15:00-15:30 arasında başka bir randevusu var. Lütfen farklı bir saat seçin." }
```

**Örnek 3: aşı geçmişi ve 30 gün içindeki dozlar**: `GET /api/evcil-hayvanlar/1/asilar?gun=30`

```json
{
  "evcilHayvanId": 1, "hayvanAdi": "Pamuk", "toplamAsi": 3, "geciken": [],
  "yaklasan": [
    { "id": 1, "asiAdi": "Karma (FVRCP)", "yapilmaTarihi": "2026-01-03", "sonrakiDozTarihi": "2026-12-23", "kalanGun": 14, "durum": "Yaklaşıyor", "notlar": null },
    { "id": 3, "asiAdi": "İç Parazit", "yapilmaTarihi": "2026-10-03", "sonrakiDozTarihi": "2027-01-03", "kalanGun": 25, "durum": "Yaklaşıyor", "notlar": null }
  ],
  "gecmis": [ "... tüm aşılar, en yeniden eskiye ..." ]
}
```

**Örnek 4: hizmet bazında rapor (Admin)**: `GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31`

```json
{
  "baslangic": "2026-12-01", "bitis": "2026-12-31", "toplamRandevu": 4, "toplamCiro": 750,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "randevuSayisi": 3, "bekleyen": 0, "onaylanan": 0,
      "tamamlanan": 1, "iptalVeyaRed": 2, "ciro": 750, "ortalamaUcret": 750 },
    { "hizmetId": 2, "hizmetAdi": "Aşı Uygulaması", "randevuSayisi": 1, "bekleyen": 0, "onaylanan": 0,
      "tamamlanan": 0, "iptalVeyaRed": 1, "ciro": 0, "ortalamaUcret": 0 }
  ]
}
```

Ciro yalnızca **tamamlanan** randevulardan, randevu alınırken kopyalanan ücret üzerinden hesaplanır. Başka bir üyenin hayvanı veya randevusu istendiğinde `404`, rolü yetmeyen kullanıcıya `403`, oturum açmamış istemciye `401` döner.

### MCP Sunucusu (Yapay Zekâ Asistanı)

Uygulama, [Model Context Protocol](https://modelcontextprotocol.io) sunucusu da içerir (`ModelContextProtocol.AspNetCore` 2.4.1). VS Code veya MCP Inspector gibi bir istemci bağlanınca kullanıcı “Pamuk'un bir sonraki aşısı ne zaman?” ya da “Yarın 13:00'e Karabaş için genel muayene randevusu al” diyebilir.

| | |
|---|---|
| Adres | `POST http://localhost:5080/mcp` (Streamable HTTP, durumsuz) |
| Kimlik doğrulama | `Authorization: Bearer pk_...` kişisel erişim anahtarı |
| Anahtar alma | Giriş yaptıktan sonra sayfanın altındaki **MCP Erişimi** bağlantısı (`/McpAnahtari`) |

**Güvenlik**
- Anahtar kullanıcıya **yalnızca oluşturulduğu anda bir kez** gösterilir. Veritabanında açık metin olarak değil, **SHA-256 özeti** olarak (Identity'nin `AspNetUserTokens` tablosunda) saklanır.
- Yeni anahtar üretmek eskisini geçersiz kılar; anahtar silinebilir.
- Anahtarsız veya yanlış anahtarlı istek `401` alır. Anahtar doğrulanınca Identity'nin claim fabrikasıyla rolleri içeren kullanıcı kimliği oluşturulur.
- Araçlar MVC sayfaları ve REST API ile **aynı servis katmanını** (`RandevuServisi`, `EvcilHayvanServisi`) kullanır. `GorunurHayvanlar` / `GorunurRandevular` sorguları sayesinde **her araç sadece anahtar sahibinin verisini** görür. Başka üyenin hayvan adı verilse bile "bulunamadı" döner.

**Araçlar**

| Araç | Tür | Açıklama |
|---|---|---|
| `hayvanlarim` | okuma | Kullanıcının evcil hayvanları (ad, tür, ırk, yaş, kilo) |
| `hizmetler` | okuma | Aktif hizmetler, süre, ücret ve hizmeti veren hekimler |
| `uygun_saatler` | okuma | Hizmet + gün için her hekimin boş başlangıç saatleri (çalışma saatleri, klinik günleri, mevcut randevular, hizmet süresi hesaba katılır) |
| `asi_takvimi` | okuma | Hayvanın aşı geçmişi, gecikmiş ve 60 gün içinde yaklaşan dozlar + tek cümlelik özet |
| `randevularim` | okuma | Bugünden itibaren randevular ve durumları |
| `randevu_olustur` | **yazma** | Randevu talebi oluşturur (durum: Bekliyor). Hekim verilmezse o saatte boş ilk hekimi seçer; çakışmada nedenini döner |

Hizmet ve hayvan adları Türkçe büyük/küçük harf duyarsız eşleştirilir. Tarih `YYYY-AA-GG`, `bugün` veya `yarın` olabilir.

**Örnek: `asi_takvimi` çağrısı**

```http
POST /mcp
Authorization: Bearer pk_••••••••
Content-Type: application/json
Accept: application/json, text/event-stream

{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanAdi":"pamuk"}}}
```

Aracın döndürdüğü metin (kısaltılmış):

```json
{
  "hayvan": "Pamuk", "bugun": "2026-12-10",
  "ozet": "Bir sonraki aşı: Karma (FVRCP), 23.12.2026 (13 gün sonra).",
  "geciken": [],
  "yaklasan": [
    { "asiAdi": "Karma (FVRCP)", "yapildi": "2026-01-03", "sonrakiDoz": "2026-12-23", "kalanGun": 13 },
    { "asiAdi": "İç Parazit", "yapildi": "2026-10-03", "sonrakiDoz": "2027-01-03", "kalanGun": 24 }
  ]
}
```

**Örnek: `randevu_olustur` (yazma)**: `{"hayvanAdi":"Karabaş","hizmet":"Genel Muayene","tarih":"2026-12-11","saatMetni":"11:00"}`

```json
{
  "mesaj": "Randevu talebiniz oluşturuldu. Hekim onayladığında durumu 'Onaylandı' olacak.",
  "randevu": { "id": 5, "tarih": "2026-12-11", "saat": "11:00-11:30", "hayvan": "Karabaş",
               "hizmet": "Genel Muayene", "hekim": "Vet. Hek. Elif Yılmaz", "ucretTL": 750, "durum": "Bekliyor" }
}
```

Aynı saate ikinci bir istek gelirse araç hata olarak servis mesajını döner: _"Hekimin 11.12.2026 11:00-11:30 arasında başka bir randevusu var. Lütfen farklı bir saat seçin."_

**Bir istemciden bağlanma (MCP Inspector)**

```bash
npx @modelcontextprotocol/inspector --transport http --server-url http://localhost:5080/mcp --header "Authorization: Bearer <anahtarınız>"
```

Açılan sayfada sunucu kartındaki düğmeyle bağlanılır, **Tools** sekmesinden araç seçilip **Execute Tool** ile çağrılır.

**MCP Inspector'dan `asi_takvimi` çağrısı** (`hayvanAdi`: Pamuk):

![MCP Inspector ile asi_takvimi çağrısı](docs/ekran/16-mcp-istemcisi.png)

| Örnek hesap | E-posta | Şifre |
|---|---|---|
| Veteriner | elif.yilmaz@patiklinik.test | vet123 |
| Üye (Pamuk ve Karabaş'ın sahibi) | ornek.uye@patiklinik.test | uye123 |
  