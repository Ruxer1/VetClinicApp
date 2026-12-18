# VetClinicApp - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** B241210013  
**Ad Soyad:** Ömer Faruk Kaymas  
**Ders Grubu:** 1. Öğretim B Grubu  
**GitHub:** https://github.com/Ruxer1/VetClinicApp

---

## Proje Hakkında

Bu proje Web Programlama dersi için ASP.NET Core MVC (.NET 10) kullanarak geliştirdiğim bir veteriner kliniği randevu ve hasta takip uygulamasıdır.

Sistemde 3 farklı kullanıcı rolü bulunuyor:

- **Üye (Hayvan Sahibi):** Kayıt olup giriş yapabilir, birden fazla evcil hayvan ekleyebilir, hayvanlarının aşı kayıtlarını tutabilir ve boş saatlere göre randevu alabilir. Bekleyen veya onaylı randevularını düzenleyebilir ya da iptal edebilir.
- **Veteriner:** Kendisine gelen randevuları görür, onaylayabilir veya reddedebilir. Onaylanan randevu bittiğinde muayene notu girerek randevuyu tamamlar.
- **Admin:** Klinikleri, verilen hizmetleri (süre ve ücret), veteriner hekimleri ve hekimlerin çalışma saatlerini yönetir. Admin panelinde REST API üzerinden çekilen hizmet bazlı randevu sayısı ve ciro tablosu yer alır.

Randevu çakışma kontrolü, boş saat hesaplama ve aşı takvimi gibi işlemler `AppointmentService` ve `PetService` sınıflarında toplandı. MVC sayfaları, REST API ve MCP araçları aynı servisleri kullanıyor. Ayrıca bir üye adres çubuğundan başka bir hayvanın ya da randevunun id'sini yazarsa sahiplik kontrolüne takılıyor ve erişemiyor.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), SQLite, LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore
- Bootstrap 5, HTML, CSS, JavaScript, jQuery

---

## Kurulum ve Çalıştırma

Projeyi çalıştırmak için bilgisayarda .NET 10 SDK kurulu olması gerekiyor.

```bash
git clone https://github.com/Ruxer1/VetClinicApp.git
cd VetClinicApp/VetClinicApp.Web
dotnet ef database update
dotnet run
```

İlk açılışta `DbSeeder` çalışıp rolleri, örnek kliniği, 5 hizmeti, 2 hekimi ve test verilerini veritabanına ekliyor.

### Test Hesapları

| Rol | E-posta | Şifre |
| --- | --- | --- |
| Admin | `b241210013@sakarya.edu.tr` | `sau` |
| Veteriner | `vet@sakarya.edu.tr` | `sau` |
| Veteriner | `vet2@sakarya.edu.tr` | `sau` |
| Üye | `uye@sakarya.edu.tr` | `sau` |

Demo üye hesabında örnek olarak **Pamuk** ve **Karabaş** adında iki evcil hayvan, aşı kayıtları ve birkaç randevu hazır geliyor.

---

## Veritabanı Modeli (ER Diyagramı)

Veritabanı Entity Framework Core Code First yaklaşımıyla oluşturuldu. `ApplicationUser` sınıfı `IdentityUser`'dan türetildi ve `FullName` alanı eklendi. Kliniklerin birden fazla hizmeti ve hekimi olabiliyor, hekimlerle hizmetler arasında çoka-çok ilişki var. Her hekimin gün bazlı müsaitlik saatleri `DoctorAvailability` tablosunda tutuluyor. Randevu oluşturulurken o anki hizmet süresi ve ücreti `Appointment` tablosuna kopyalanıyor, böylece hizmet ücreti sonradan değişirse eski randevular etkilenmiyor.

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string UserName
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string PhoneNumber
        timespan OpeningTime
        timespan ClosingTime
    }

    Service {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        int ClinicId FK
    }

    Doctor {
        int Id PK
        string FullName
        string Specialty
        string Bio
        int ClinicId FK
        string UserId FK
    }

    DoctorAvailability {
        int Id PK
        int DoctorId FK
        int DayOfWeek
        timespan StartTime
        timespan EndTime
    }

    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        datetime BirthDate
        double WeightKg
        string PhotoUrl
        string OwnerId FK
    }

    Vaccination {
        int Id PK
        string VaccineName
        datetime DateAdministered
        datetime NextDueDate
        string Notes
        int PetId FK
    }

    Appointment {
        int Id PK
        int PetId FK
        int DoctorId FK
        int ServiceId FK
        datetime StartDateTime
        datetime EndDateTime
        int DurationMinutes
        decimal Fee
        int Status
        string ExaminationNotes
        datetime CreatedAt
    }

    Clinic ||--o{ Service : "hizmetleri"
    Clinic ||--o{ Doctor : "hekimleri"
    Doctor }o--o{ Service : "verdigi hizmetler"
    Doctor ||--o{ DoctorAvailability : "musaitlik saatleri"
    ApplicationUser ||--o{ Doctor : "hesap"
    ApplicationUser ||--o{ Pet : "sahibi"
    Pet ||--o{ Vaccination : "asilari"
    Pet ||--o{ Appointment : "randevulari"
    Doctor ||--o{ Appointment : "randevulari"
    Service ||--o{ Appointment : "hizmeti"
```

---

## REST API Uçları

API tarafında doğrudan entity yerine DTO sınıfları döndürülüyor ve duruma göre 200, 201, 400, 401, 403, 404 kodları kullanılıyor.

| Metot | Adres | Yetki | Ne Yapar |
| --- | --- | --- | --- |
| GET | `/api/doctors` | Açık | Hekimleri listeler (`?specialty=` ve `?serviceId=` ile filtrelenebilir) |
| GET | `/api/doctors/{id}` | Açık | Seçilen hekimin bilgilerini getirir |
| GET | `/api/doctors/available?serviceId=1&date=2026-12-21` | Açık | Belirtilen tarih ve hizmet için boş hekim ve saatleri döner |
| GET | `/api/pets/{id}/vaccinations` | Giriş gerekli | Evcil hayvanın geçmiş ve yaklaşan aşılarını getirir |
| GET | `/api/appointments/{id}` | Giriş gerekli | Randevu detayını döner |
| POST | `/api/appointments` | Giriş gerekli | Yeni randevu oluşturur (çakışma kontrolü ile) |
| GET | `/api/reports/appointments-revenue` | Admin | Hizmet türüne göre randevu sayısı ve toplam ciroyu döner |
| GET | `/api/mcp/token` | Giriş gerekli | MCP sunucusu için 7 günlük Bearer token üretir |

### Örnek İstek ve Cevap

Admin panelindeki ciro raporu tablosu `/api/reports/appointments-revenue` ucundan veri çekiyor.

**İstek:**
```http
GET /api/reports/appointments-revenue HTTP/1.1
Host: localhost:5000
```

**Cevap (200 OK):**
```json
[
  {
    "serviceId": 3,
    "serviceName": "Diş Temizliği",
    "appointmentCount": 1,
    "totalRevenue": 1200.00
  },
  {
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "appointmentCount": 1,
    "totalRevenue": 600.00
  },
  {
    "serviceId": 2,
    "serviceName": "Karma Aşı",
    "appointmentCount": 1,
    "totalRevenue": 450.00
  }
]
```

---

## MCP Sunucusu ve Araçları

Uygulamada `ModelContextProtocol.AspNetCore` paketi ile `/mcp` adresinde çalışan bir MCP sunucusu bulunuyor. `/mcp` ucu herkese açık değil; `McpTokenAuthHandler` ile `Authorization: Bearer <token>` başlığı kontrol ediliyor. Kullanıcı giriş yaptıktan sonra menüdeki **MCP Bağlantı Bilgisi** sayfasından (veya `/api/mcp/token` ucundan) kendi token'ını alabiliyor. Araçlar sadece o token'ın ait olduğu kullanıcının verilerine erişiyor.

Tanımlı 3 araç:

- `uygun_saatler(hizmetId, tarih)` : Verilen hizmet ve tarih (`yyyy-MM-dd`) için boş olan hekim ve saatleri listeler.
- `asi_takvimi(hayvanAdi)` : Kullanıcının belirttiği isimdeki hayvanın geçmiş ve yaklaşan aşılarını döner.
- `randevu_olustur(hayvanId, hekimId, hizmetId, tarihSaat)` : Veritabanına `Bekliyor` durumunda yeni randevu kaydeder. Çakışma, mesai dışı saat veya yetkisiz hayvan gibi bir sorun varsa nedenini mesaj olarak döner.

### MCP Inspector ile Test

1. Projeyi `dotnet run` ile çalıştırıp `uye@sakarya.edu.tr` hesabıyla giriş yaptım.
2. Sağ üst menüden **MCP Bağlantı Bilgisi** sayfasına girip `/mcp` adresini ve `Bearer ...` token bilgisini kopyaladım.
3. Terminalde `npx @modelcontextprotocol/inspector` komutuyla Inspector'ı açtım.
4. Transport Type olarak `Streamable HTTP` seçip URL ve `Authorization` header'ını girdikten sonra araçları test ettim.

**`uygun_saatler` çıktısı:**

![uygun_saatler](docs/images/mcp-uygun-saatler.png)

**`asi_takvimi` çıktısı:**

![asi_takvimi](docs/images/mcp-asi-takvimi.png)

**`randevu_olustur` çıktısı:**

![randevu_olustur](docs/images/mcp-randevu-olustur.png)

---

## Ekran Görüntüleri

### Evcil Hayvan Detayı ve Aşı Takvimi
![Evcil Hayvan Detayı](docs/images/pets-detail.png)

### Randevu Oluşturma (Boş Saat Seçimi)
![Randevu Oluşturma](docs/images/appointment-create.png)

### Veteriner Paneli (Randevu Onay ve Muayene Notu)
![Veteriner Paneli](docs/images/vet-panel.png)

### Admin Paneli ve Ciro Raporu
![Admin Paneli](docs/images/admin-dashboard.png)
