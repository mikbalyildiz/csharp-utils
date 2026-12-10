# KitapApi

Küçük bir kütüphane için ASP.NET Core (.NET 8) Minimal API: kitaplar, üyeler ve ödünç işlemleri.

## Türkçe

### Ne yapar?

- Kitap ve üyeler için CRUD uç noktaları
- Kitap ödünç verme ve iade alma, iade sırasında gecikme ücreti hesaplama
- Thread-safe bellek içi depo; her değişiklikte veriler JSON dosyasına yazılır (`System.Text.Json`)
- İlk çalıştırmada 10 Türk klasiği ve 2 örnek üye ile başlar
- Doğrulama ve iş kuralı hataları `ProblemDetails` (`application/problem+json`) olarak döner
- `wwwroot/index.html` altında küçük bir arayüz, `KitapApi.http` altında hazır istekler

### Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Çalıştırma

```bash
dotnet run --project src/KitapApi
```

Uygulama `http://localhost:5080` adresinde açılır. Tarayıcıda kök adres arayüzü gösterir.
Veriler `src/KitapApi/data/kitapapi-data.json` dosyasına kaydedilir; dosyayı silmek başlangıç verisine döner.

### Uç noktalar

| Metot  | Yol                        | Açıklama                         | Başarılı yanıt |
|--------|----------------------------|----------------------------------|----------------|
| GET    | `/api/kitaplar`            | Tüm kitapları listeler           | 200            |
| GET    | `/api/kitaplar/{id}`       | Tek kitap                        | 200 / 404      |
| POST   | `/api/kitaplar`            | Kitap ekler                      | 201            |
| PUT    | `/api/kitaplar/{id}`       | Kitabı günceller                 | 200            |
| DELETE | `/api/kitaplar/{id}`       | Kitabı siler (ödünçte değilse)   | 204            |
| GET    | `/api/uyeler`              | Tüm üyeleri listeler             | 200            |
| GET    | `/api/uyeler/{id}`         | Tek üye                          | 200 / 404      |
| POST   | `/api/uyeler`              | Üye ekler                        | 201            |
| PUT    | `/api/uyeler/{id}`         | Üyeyi günceller                  | 200            |
| DELETE | `/api/uyeler/{id}`         | Üyeyi siler (aktif ödüncü yoksa) | 204            |
| GET    | `/api/odunc`               | Tüm ödünç kayıtları              | 200            |
| POST   | `/api/odunc`               | Kitap ödünç verir                | 201            |
| POST   | `/api/odunc/{id}/iade`     | Kitabı iade alır                 | 200            |

### Örnek istekler

Ödünç verme:

```http
POST /api/odunc
Content-Type: application/json

{ "kitapId": 1, "uyeId": 1 }
```

```json
{
  "id": 1,
  "kitapId": 1,
  "uyeId": 1,
  "oduncTarihi": "2024-03-01T10:00:00+00:00",
  "sonTeslimTarihi": "2024-03-15T10:00:00+00:00",
  "iadeTarihi": null,
  "gecikmeUcreti": 0,
  "aktif": true
}
```

Aynı kitabı tekrar ödünç vermeye çalışmak:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "İşlem gerçekleştirilemedi",
  "status": 409,
  "detail": "Bu kitap zaten ödünç verilmiş."
}
```

Geçersiz kitap kaydı (`POST /api/kitaplar` ile `{ "baslik": "" }`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "baslik": ["Başlık zorunludur."],
    "yazar": ["Yazar zorunludur."],
    "yil": ["Yıl 1000 ile 2026 arasında olmalıdır."]
  }
}
```

### İş kuralları

| Kural | Davranış |
|-------|----------|
| Bir kitap aynı anda yalnızca bir üyede olabilir | `409 Conflict` |
| Bir üyenin en fazla 3 aktif ödüncü olabilir | `422 Unprocessable Entity` |
| Ödünç süresi 14 gündür | `sonTeslimTarihi = oduncTarihi + 14 gün` |
| Geç iadede gün başına 5 TL ücret alınır | Son teslim gününde iade ücretsizdir |
| Ödünçteki kitap / aktif ödüncü olan üye silinemez | `409 Conflict` |
| Bilinmeyen kitap, üye veya ödünç kaydı | `404 Not Found` |
| Hatalı veya okunamayan istek gövdesi | `400 Bad Request` |

Süre, limit ve ücret `appsettings.json` içindeki `Library` bölümünden değiştirilebilir.

### Testler

```bash
dotnet test
```

`tests/KitapApi.Tests` projesi xUnit ile yazılmıştır:

- `LoanPolicyTests` / `LibraryRepositoryTests`: ödünç kuralları, gecikme ücreti, kalıcılık ve eşzamanlılık için birim testleri
- `ApiTests`: `WebApplicationFactory` ile uçtan uca entegrasyon testleri (sahte saat ve geçici veri dosyası kullanılır)

### Lisans

MIT lisansı ile dağıtılır. Ayrıntılar için `LICENSE` dosyasına bakınız.

---

## English

### What it does

- CRUD endpoints for books (`kitaplar`) and members (`uyeler`)
- Borrowing (`odunc`) and returning (`iade`) books, with a late fee calculated on return
- Thread-safe in-memory repository persisted to a JSON file on every change (`System.Text.Json`)
- Seeded on first run with 10 Turkish classics and 2 sample members
- Validation and business rule errors are returned as `ProblemDetails` (`application/problem+json`)
- A tiny UI in `wwwroot/index.html` and ready-made requests in `KitapApi.http`

### Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run

```bash
dotnet run --project src/KitapApi
```

The API listens on `http://localhost:5080`; the root URL serves the UI.
Data is stored in `src/KitapApi/data/kitapapi-data.json`; delete the file to reset to the seed data.

### Endpoints

| Method | Path                    | Description                          | Success   |
|--------|-------------------------|--------------------------------------|-----------|
| GET    | `/api/kitaplar`         | List books                           | 200       |
| GET    | `/api/kitaplar/{id}`    | Get a book                           | 200 / 404 |
| POST   | `/api/kitaplar`         | Create a book                        | 201       |
| PUT    | `/api/kitaplar/{id}`    | Update a book                        | 200       |
| DELETE | `/api/kitaplar/{id}`    | Delete a book (if not lent)          | 204       |
| GET    | `/api/uyeler`           | List members                         | 200       |
| GET    | `/api/uyeler/{id}`      | Get a member                         | 200 / 404 |
| POST   | `/api/uyeler`           | Create a member                      | 201       |
| PUT    | `/api/uyeler/{id}`      | Update a member                      | 200       |
| DELETE | `/api/uyeler/{id}`      | Delete a member (no active loans)    | 204       |
| GET    | `/api/odunc`            | List loans                           | 200       |
| POST   | `/api/odunc`            | Borrow a book                        | 201       |
| POST   | `/api/odunc/{id}/iade`  | Return a borrowed book               | 200       |

### Example

```bash
curl -X POST http://localhost:5080/api/odunc \
     -H "Content-Type: application/json" \
     -d '{ "kitapId": 1, "uyeId": 1 }'

curl -X POST http://localhost:5080/api/odunc/1/iade
```

The return response contains `iadeTarihi` (return date) and `gecikmeUcreti` (late fee).
See the Turkish section above for full response bodies, including `ProblemDetails` errors.

### Business rules

- A book can only be lent to one member at a time (`409 Conflict`).
- A member can hold at most 3 active loans (`422 Unprocessable Entity`).
- The loan period is 14 days.
- Late returns cost 5 TL per full day after the due date; returning on the due date is free.
- Books that are lent and members with active loans cannot be deleted (`409 Conflict`).
- Unknown books, members or loans return `404 Not Found`; invalid input returns `400 Bad Request`.

Loan period, limit and daily fee are configurable under `Library` in `appsettings.json`.

### Tests

```bash
dotnet test
```

Unit tests cover the loan policy, late fee calculation, persistence and concurrent borrowing;
integration tests exercise the HTTP API through `WebApplicationFactory` with a fake clock and a temporary data file.

### License

Released under the MIT License. See `LICENSE`.
