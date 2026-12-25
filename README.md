# Ekip Görev API'si

![Derleme ve testler](https://github.com/GullerBalta/EkipGorevApi/actions/workflows/ci.yml/badge.svg)

Küçük bir yazılım ekibinin görevlerini, alt görevlerini ve iş yükünü takip ettiği REST API. C# / .NET 10, EF Core ve SQLite ile geliştirildi.

Teknik kararlar ve nedenleri: [KARARLAR.md](KARARLAR.md)

## Kurulum

Gereken tek şey [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Veritabanı kurmaya gerek yoktur.

```bash
git clone https://github.com/GullerBalta/EkipGorevApi.git
cd EkipGorevApi
```

## Çalıştırma

```bash
dotnet run --project src/EkipGorevApi
```

Swagger sayfası: http://localhost:5080/swagger

Veritabanı (`src/EkipGorevApi/ekipgorev.db`) ve hazır kullanıcılar ilk açılışta kendiliğinden oluşur. Sıfırdan başlamak için uygulamayı durdurup bu dosyayı silmek yeterlidir.

## Farklı kullanıcılarla istek atma

Her istekte `X-User-Id` başlığı gönderilmelidir. Başlık yoksa veya kullanıcı bulunamazsa istek `401` ile reddedilir.

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici |
| 2 | Mehmet | Üye |
| 3 | Zeynep | Üye |
| 4 | Can | Üye |

- **Swagger:** Sağ üstteki **Authorize** düğmesine basıp kullanıcı numarasını yazın. Kullanıcı değiştirmek için önce **Logout** deyin.
- **Hazır istekler:** [EkipGorevApi.http](src/EkipGorevApi/EkipGorevApi.http) dosyasında `X-User-Id` satırını değiştirin.

## Adresler

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/api/users` | Kullanıcıları listeler |
| GET | `/api/tasks?status=ToDo&assigneeId=2&page=1&pageSize=20` | Görevleri sayfalı ve filtreli listeler |
| GET | `/api/tasks/{id}` | Tek görevi getirir |
| POST | `/api/tasks` | Görev oluşturur |
| PUT | `/api/tasks/{id}` | Görevi günceller, durumu değiştirmez |
| DELETE | `/api/tasks/{id}` | Görevi siler |
| POST | `/api/tasks/{id}/status` | Durumu ilerletir |
| GET | `/api/tasks/{id}/history` | Durum geçmişini getirir |
| POST | `/api/tasks/{id}/subtasks` | Alt görev ekler |
| POST | `/api/tasks/{id}/subtasks/{subTaskId}/complete` | Alt görevi tamamlar |
| GET | `/api/reports/workload` | İş yükü raporunu getirir |

Durumlar: `ToDo`, `InProgress`, `Done`. Öncelikler: `Low`, `Medium`, `High`.

## Testler

```bash
dotnet test
```

Testler geçici veritabanları kullanır, `ekipgorev.db` dosyasına dokunmaz.

## Örnek veri

Raporu büyük veriyle denemek için 10.000 görev ekler:

```bash
dotnet run --project src/EkipGorevApi -- seed
```

Komut her çalıştırıldığında 10.000 görev daha ekler, var olan görevleri silmez.