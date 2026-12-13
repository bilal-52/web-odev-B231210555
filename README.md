# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Pati Klinik)

- **Öğrenci Numarası:** B231210555
- **Ad Soyad:** Belal Almasri
- **Ders Grubu:** 1.B
- **GitHub Deposu:** https://github.com/bilal-52/web-odev-B231210555

---

## 1. Proje Hakkında

**Pati Klinik**, ASP.NET Core MVC (.NET 10 LTS) ile geliştirilmiş; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik programlarını, evcil hayvanların aşı takvimlerini, muayene geçmişini ve çakışma kontrollü randevu süreçlerini yöneten tam kapsamlı bir web uygulamasıdır.

Uygulama ayrıca resmi **`ModelContextProtocol.AspNetCore`** C# SDK'sı kullanılarak geliştirilmiş bir **MCP (Model Context Protocol)** sunucusu barındırır. Bu sayede yapay zekâ asistanları (Claude Desktop, VS Code, MCP Inspector vb.) doğrudan kullanıcının yetkisi dahilinde evcil hayvanın aşı takvimini sorgulayabilir, uygun randevu saatlerini listeleyebilir ve yeni randevu oluşturabilir.

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core (Code First + Migrations), LINQ, SQLite (`Data Source=vetclinic.db`)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol Bazlı Yetkilendirme: `Admin`, `Veteriner`, `Üye`) + REST/MCP için `Basic` / `Bearer` kimlik doğrulama
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (`2.4.0`) — Streamable HTTP (`/mcp`)
- **Frontend:** Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript (`fetch`), jQuery & jQuery Unobtrusive Validation (hem istemci hem sunucu tarafı doğrulama)

---

## 2. Mimari ve Temel Tasarım İlkeleri

### Ortak Servis Katmanı (Single Shared Service Layer)
Tüm iş kuralları, çakışma kontrolleri ve EF Core / LINQ sorguları `VetClinic/Services/` altındaki tek bir servis katmanında toplanmıştır:

- `IClinicService` / `ClinicService` — Klinik ve hizmet (CRUD) işlemleri
- `IVetService` / `VetService` — Hekimler, hizmet atamaları ve haftalık müsaitlik aralıkları
- `IPetService` / `PetService` — Evcil hayvan CRUD, fotoğraf yükleme (`wwwroot/uploads/pets/`) ve IDOR erişim kontrolü
- `IVaccinationService` / `VaccinationService` — Aşı kayıtları ve geçmiş/yaklaşan doz takvimi
- `IAppointmentService` / `AppointmentService` — Boş saat hesaplama, çakışma kontrol motoru ve randevu onay/tamamlama akışı
- `IReportService` / `ReportService` — Yönetici paneli istatistikleri ve LINQ `GroupBy` tabanlı hizmet ciro raporu
- `IApiTokenService` / `ApiTokenService` — MCP / REST istemcileri için SHA-256 özetli kişisel erişim anahtarları

> **Kural:** MVC Controller'ları (`Controllers/`), REST API Controller'ları (`Controllers/Api/`) ve MCP Araçları (`Mcp/VetClinicTools.cs`) **hiçbir zaman** doğrudan `ApplicationDbContext` kullanmaz; hepsi aynı ortak servis katmanını çağırır.

### Randevu Çakışma Kontrol Motoru (`AppointmentService.CheckRules`)
Bir randevu oluşturulurken veya güncellenirken (MVC arayüzü, REST API ve MCP aracı üzerinden ortak olarak):
1. Seçilen veteriner hekimin ilgili hizmeti verip vermediği kontrol edilir (`VeterinarianServices`).
2. `EndTime = StartTime.AddMinutes(ServiceItem.DurationMinutes)` hesaplanır.
3. Seçilen `[StartTime, EndTime]` aralığının hem **klinik çalışma saatleri** hem de hekimin ilgili gün (`DayOfWeek`) için tanımlı **müsaitlik aralığı** içinde olup olmadığı kontrol edilir.
4. Reddedilmiş (`Reddedildi`) olmayan mevcut randevular taranır; `StartTime < existing.EndTime && EndTime > existing.StartTime` koşulu ile zaman çakışması varsa işlem reddedilir ve kullanıcıya Türkçe açıklayıcı neden döndürülür.
5. Tüm kontroller geçerse randevu `Status = AppointmentStatus.Bekliyor` olarak oluşturulur.

### IDOR Güvenliği ve Rol Bazlı Yetkilendirme
- **`Admin`:** Klinik, hizmet, veteriner, müsaitlik yönetimi ve tüm randevular/raporlar.
- **`Veteriner`:** Yalnızca kendisine atanmış randevuları görüntüleme, onaylama/reddetme, randevuyu `Tamamlandı` yapıp **Muayene Notu** girme ve ilgili hastaya aşı kaydı ekleme.
- **`Üye`:** Kendi evcil hayvanlarını ve aşı kayıtlarını yönetme, dinamik slot seçimiyle randevu alma, bekleyen randevularını güncelleme/iptal etme.
- URL'deki ID değiştirilerek başka bir kullanıcıya ait hayvan, aşı kaydı veya randevuya erişilmeye çalışıldığında `IPetService.CanAccessAsync` ve `IAppointmentService.CanAccess` kontrolleri isteği reddeder (`403 Forbidden` / `AccessDenied`).

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "owns (OwnerId)"
    ApplicationUser ||--o| Veterinarian : "has profile (UserId)"
    Clinic ||--o{ ServiceItem : "offers"
    Clinic ||--o{ Veterinarian : "employs"
    Veterinarian }o--o{ ServiceItem : "VeterinarianServices"
    Veterinarian ||--o{ VetAvailability : "weekly schedule"
    Veterinarian ||--o{ Appointment : "assigned to"
    Pet ||--o{ VaccinationRecord : "has"
    Pet ||--o{ Appointment : "books"
    ServiceItem ||--o{ Appointment : "for service"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        time OpeningTime
        time ClosingTime
    }
    ServiceItem {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        int ClinicId FK
    }
    Veterinarian {
        int Id PK
        string UserId FK
        string FullName
        string Specialty
        string Bio
        int ClinicId FK
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        double WeightKg
        string PhotoUrl
        string OwnerId FK
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceItemId FK
        date AppointmentDate
        time StartTime
        time EndTime
        decimal TotalPrice
        int Status
        string ExaminationNote
        datetime CreatedAt
    }
```

---

## 4. Kurulum ve Çalıştırma

### Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Adımlar
```bash
git clone <repo-url>
cd "Web Project"
dotnet restore
dotnet run --project VetClinic --launch-profile http
```

> **Not:** Uygulama açılışında `DbInitializer.SeedAsync` otomatik olarak `MigrateAsync()` çalıştırır, `vetclinic.db` SQLite veritabanını oluşturur ve aşağıdaki örnek verileri yükler. (`.gitignore` dosyası `*.db`, `*.db-shm`, `*.db-wal`, `bin/`, `obj/`, `.vs/` ve `appsettings.Development.json` dosyalarını hariç tutar.)

### Hazır Test Kullanıcıları (Tümünün Şifresi: `sau`)

| Rol | E-posta | Şifre | Açıklama |
|---|---|---|---|
| **Admin** | `b231210555@sakarya.edu.tr` | `sau` | Zorunlu yönetici hesabı |
| **Veteriner** | `vet1@sakarya.edu.tr` | `sau` | Dr. Ayşe Yılmaz (Küçük Hayvan) |
| **Veteriner** | `vet2@sakarya.edu.tr` | `sau` | Dr. Mehmet Kaya (Cerrahi) |
| **Veteriner** | `vet3@sakarya.edu.tr` | `sau` | Dr. Zeynep Demir (Dermatoloji) |
| **Üye** | `uye1@sakarya.edu.tr` | `sau` | Ahmet Öztürk (Pamuk & Karabaş) |
| **Üye** | `uye2@sakarya.edu.tr` | `sau` | Elif Şahin (Maviş) |

---

## 5. REST API Dokümantasyonu

Tüm API uçları entity yerine **DTO** döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
|---|---|---|---|
| `GET` | `/api/vets` | Herkese açık | Tüm veterinerleri, uzmanlıklarını ve hizmetlerini listeler (`VetDto`) |
| `GET` | `/api/vets/available?serviceId=1&date=2026-11-30` | Herkese açık | LINQ filtreleme ile ilgili tarihte boş saatleri olan hekimleri döner (`AvailableVetSlotsDto`) |
| `GET` | `/api/pets/{petId}/vaccinations` | Giriş yapmış (Sahip / Hekim / Admin) | Hayvanın geçmiş ve yaklaşan aşı takvimini döner (`PetVaccinationsDto`) |
| `POST` | `/api/pets/{petId}/vaccinations` | Giriş yapmış (Sahip / Hekim / Admin) | Hayvan için yeni aşı kaydı oluşturur (`201 Created`) |
| `GET` | `/api/reports/services` | `Admin` | LINQ `GroupBy` ile hizmet türüne göre randevu sayısı ve ciro raporu (`ServiceReportDto`) |
| `GET` | `/api/appointments` | Giriş yapmış | Kullanıcının rolüne göre randevularını listeler (`AppointmentDto`) |
| `POST` | `/api/appointments` | `Üye` | Çakışma kontrolü ile yeni randevu oluşturur (`201 Created` / `400 Bad Request`) |

### Örnek İstek ve Cevaplar

#### 1) `GET /api/vets/available?serviceId=1&date=2026-11-30`
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Ayşe Yılmaz",
    "specialty": "Küçük Hayvan",
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 500,
    "date": "2026-11-30",
    "slots": [
      { "startTime": "09:00", "endTime": "09:30" },
      { "startTime": "09:15", "endTime": "09:45" },
      { "startTime": "10:30", "endTime": "11:00" }
    ]
  }
]
```

#### 2) `GET /api/pets/1/vaccinations` (`Authorization: Basic dXllMUBzYWthcnlhLmVkdS50cjpzYXU=`)
```json
{
  "petId": 1,
  "petName": "Pamuk",
  "species": "Kedi",
  "past": [
    {
      "id": 3,
      "vaccineName": "İç-Dış Parazit",
      "administeredDate": "2026-07-27",
      "nextDueDate": "2026-10-27",
      "daysUntilNextDose": -31,
      "notes": "Dozu geçmiş, yenilenmeli."
    }
  ],
  "upcoming": [
    {
      "id": 2,
      "vaccineName": "Kuduz Aşısı",
      "administeredDate": "2025-12-11",
      "nextDueDate": "2026-12-11",
      "daysUntilNextDose": 14,
      "notes": "Yasal zorunlu aşı."
    }
  ]
}
```

#### 3) `GET /api/reports/services` (`Authorization: Basic YjIzMTIxMDU1NUBzYWthcnlhLmVkdS50cjpzYXU=`)
```json
[
  {
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "appointmentCount": 2,
    "completedCount": 1,
    "totalRevenue": 500
  },
  {
    "serviceId": 2,
    "serviceName": "Aşı Uygulaması",
    "appointmentCount": 2,
    "completedCount": 0,
    "totalRevenue": 0
  }
]
```

#### 4) `POST /api/appointments` — Örnek İstek ve Cevap (`201 Created`)
**İstek Gövdesi (`Content-Type: application/json`, `Authorization: Basic dXllMUBzYWthcnlhLmVkdS50cjpzYXU=`):**
```json
{
  "petId": 1,
  "serviceItemId": 1,
  "veterinarianId": 1,
  "appointmentDate": "2026-12-14",
  "startTime": "11:00"
}
```
**Cevap (`201 Created`):**
```json
{
  "id": 7,
  "petName": "Pamuk",
  "veterinarianName": "Dr. Ayşe Yılmaz",
  "serviceName": "Genel Muayene",
  "date": "2026-12-14",
  "startTime": "11:00",
  "endTime": "11:30",
  "totalPrice": 500,
  "status": "Bekliyor"
}
```

---

## 6. MCP (Model Context Protocol) Sunucusu

MCP sunucusu `Program.cs` içinde **`/mcp`** uç noktasında Streamable HTTP (`Stateless = true`) olarak yayınlanır ve `.RequireAuthorization()` ile korunur. Tüm araçlar `Mcp/VetClinicTools.cs` içindedir ve doğrudan ortak servis katmanını kullanır.

### Sunulan MCP Araçları

| Araç Adı | Parametreler | Açıklama |
|---|---|---|
| `uygun_saatler` | `int hizmetId`, `string tarih` (`yyyy-MM-dd`) | Belirtilen hizmet için o tarihte müsait hekimleri ve boş saatleri listeler. |
| `asi_takvimi` | `string hayvanAdi` | Oturum açmış kullanıcının kendi hayvanları içinde arama yaparak geçmiş ve yaklaşan aşıları döner (veri izolasyonu sağlanır). |
| `randevu_olustur` | `string hayvanAdi`, `int hizmetId`, `int veterinerId`, `string tarihSaat` (`yyyy-MM-dd HH:mm`) | Çakışma kontrolü yaparak `Bekliyor` durumunda randevu oluşturur; saat uygun değilse nedenini Türkçe açıklar. |

### MCP Inspector ile Adım Adım Test Etme

1. Uygulamayı başlatın:
   ```bash
   dotnet run --project VetClinic --launch-profile http
   ```
   Uygulama `http://localhost:5062` adresinde çalışacaktır.

2. Yeni bir terminalde **MCP Inspector**'ı çalıştırın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```

3. Tarayıcıda açılan MCP Inspector arayüzünde aşağıdaki bağlantı ayarlarını girin (`Servers → Server Settings` veya sol panel):
   - **Transport Type:** `Streamable HTTP` (`streamable-http`)
   - **URL:** `http://localhost:5062/mcp`
   - **Authentication / Custom Headers:** İki yöntemden birini seçebilirsiniz:
     - **Yöntem A — Bearer Token (Önerilen):**
       Web uygulamasında `uye1@sakarya.edu.tr` / `sau` ile giriş yapıp **Hesabım / MCP Anahtarı** (`/Account/Profile`) sayfasından **"Erişim Anahtarı Üret"** butonuna basın. Çıkan anahtarı header olarak ekleyin:
       - Header Name: `Authorization`
       - Header Value: `Bearer vet_<uretilen_anahtar>`
     - **Yöntem B — HTTP Basic Auth (Hızlı Test):**
       `uye1@sakarya.edu.tr:sau` için Base64 değeri `dXllMUBzYWthcnlhLmVkdS50cjpzYXU=` olduğundan doğrudan aşağıdaki header'ı ekleyin:
       - Header Name: `Authorization`
       - Header Value: `Basic dXllMUBzYWthcnlhLmVkdS50cjpzYXU=`

4. **Connect** anahtarını açın ve **Tools** sekmesinden araçları test edin:
   - `asi_takvimi` → `hayvanAdi: "Pamuk"` (Pamuk'un geçmiş ve yaklaşan aşılarını döner)
   - `asi_takvimi` → `hayvanAdi: "Maviş"` (`uye1` kullanıcısına ait olmadığı için erişime izin vermez)
   - `uygun_saatler` → `hizmetId: 1`, `tarih: "2026-11-30"`
   - `randevu_olustur` → `hayvanAdi: "Pamuk"`, `hizmetId: 1`, `veterinerId: 1`, `tarihSaat: "2026-11-30 15:00"`
   - Aynı saat aralığıyla çakışan ikinci bir `randevu_olustur` çağrısında (ör. `15:15`) çakışma uyarısı döndüğünü doğrulayın.

---

## 7. Ekran Görüntüleri

### Arayüz (UI) Ekran Görüntüleri

#### Ana Sayfa ve Klinik Tanıtımı
![Ana Sayfa](docs/screenshots/ui-home.png)

#### Admin Paneli ve Hizmet Bazlı Ciro Raporu
![Admin Paneli](docs/screenshots/ui-admin-dashboard.png)

#### Üye Paneli — Evcil Hayvan Detayı & Aşı Takvimi
![Hayvan Detay ve Aşı Takvimi](docs/screenshots/ui-pet-vaccinations.png)

#### Dinamik Randevu Alma (AJAX Slot Seçimi)
![Randevu Alma](docs/screenshots/ui-book-appointment.png)

#### Veteriner Paneli — Randevu Onay & Muayene İşlemleri
![Veteriner Paneli](docs/screenshots/ui-vet-panel.png)

### REST API Ekran Görüntüsü

#### Evcil Hayvan Aşı Takvimi DTO JSON Çıktısı (`/api/pets/1/vaccinations`)
![REST API](docs/screenshots/api-response.png)

### MCP Inspector Ekran Görüntüleri

#### MCP Inspector Bağlantı ve Araç Listesi (`VetClinic MCP — Tools (3)`)
![MCP Inspector Tools](docs/screenshots/mcp-inspector-tools.png)

#### MCP Araç Çağrısı (`asi_takvimi` — `hayvanAdi: "Pamuk"`)
![MCP Inspector Call](docs/screenshots/mcp-inspector-call.png)
