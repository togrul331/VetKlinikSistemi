# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** b241200552
- **Adı Soyadı:** [Togrul Ahmadzada]
- **Ders Grubu:** [A]
- **GitHub Bağlantısı:** https://github.com/togrul331/VetKlinikSistemi

## Proje Tanıtımı

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerinin evcil hayvan ve aşı kayıtlarını, çakışma kontrollü randevu süreçlerini, LINQ tabanlı REST API raporlamasını ve yapay zekâ asistanlarının doğrudan çağırabileceği bir **MCP (Model Context Protocol)** sunucusunu tek bir servis katmanı üzerinden yönetir.

### Kullanılan Teknolojiler ve Roller
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First, Migration), LINQ
- **Veritabanı:** SQLite
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri ve IDOR koruması)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Front-End:** Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    AppUser ||--o| Veteriner : profili
    AppUser ||--o{ EvcilHayvan : sahiptir
    Veteriner ||--o{ VeterinerHizmet : verebilir
    Hizmet ||--o{ VeterinerHizmet : icerir
    Veteriner ||--o{ VeterinerMusaitlik : musaitlik
    EvcilHayvan ||--o{ AsiKaydi : asilanir
    EvcilHayvan ||--o{ Randevu : alir
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : kapsar
```

## Ekran Görüntüleri

### Ana Sayfa
<img src="screenshots/anasayfa-1.png" width="100%" />

<img src="screenshots/anasayfa-2.png" width="100%" />

### Admin Yönetim Paneli
<img src="screenshots/admin-1.png" width="100%" />

<img src="screenshots/admin-2.png" width="100%" />

<img src="screenshots/admin-3.png" width="100%" />

<img src="screenshots/admin-4.png" width="100%" />

### Randevu Sistemi
<img src="screenshots/randevu-1.png" width="100%" />

<img src="screenshots/randevu-2.png" width="100%" />

<img src="screenshots/randevu-3.png" width="100%" />

## REST API Uçları ve Örnek İstek/Cevap

Tüm API uçları entity yerine **DTO** döndürür ve uygun HTTP durum kodlarını (`200 OK`, `400 Bad Request`, `404 Not Found`) kullanır:

- `GET /api/veterinerler?uzmanlik=...` — Tüm veteriner hekimleri listeler / uzmanlığa göre filtreler.
- `GET /api/uygun-hekimler?hizmetId=1&tarih=2026-12-16` — Belirli tarih ve hizmet için uygun hekim ve saatleri döner.
- `GET /api/asilar/{hayvanId}` — Evcil hayvanın geçmiş ve yaklaşan aşılarını listeler.
- `GET /api/rapor/ciro` — Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner.

**Örnek İstek:**
`GET http://localhost:5149/api/rapor/ciro`

**Örnek Cevap (`200 OK`):**
```json
[
  {
    "hizmetAdi": "Genel Muayene",
    "randevuSayisi": 1,
    "toplamCiro": 3000
  },
  {
    "hizmetAdi": "İç-Dış Parazit Uygulaması",
    "randevuSayisi": 1,
    "toplamCiro": 450
  }
]
```

<img src="screenshots/rest-api.png" width="100%" />

## MCP (Model Context Protocol) Araçları ve Test

Uygulama `/mcp` adresinde Bearer Token (`user-secrets`) ile korunan bir MCP sunucusu sunar ve yalnızca ilgili kullanıcının verisi üzerinde işlem yapar:

1. **`uygun_saatler(hizmetId, tarih)`**: Seçilen hizmet ve tarih için boş olan veteriner hekim ve saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`**: Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner.
3. **`randevu_olustur(hayvanAdi, veterinerId, hizmetId, tarihSaat)`**: Çakışma ve müsaitlik kontrolü yaparak `Bekliyor` durumunda randevu oluşturur.

### MCP İstemcisi (VS Code) Çağrı Ekran Görüntüsü
<img src="screenshots/mcp-test.png" width="100%" />