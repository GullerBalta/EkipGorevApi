# Kararlar

## 1. Veritabanı olarak SQLite

- **Karar:** Verileri SQLite'ta, tek bir dosyada tuttum. Tablolar ve hazır kullanıcılar uygulama ilk açıldığında oluşuyor.
- **Neden:** Projeyi değerlendiren kişi yalnızca .NET SDK ile çalıştırabilsin istedim. Veritabanı kurması veya bağlantı şifresi ayarlaması gerekmiyor.
- **Alternatif:** Daha önce kullandığım PostgreSQL. Aynı kolaylık için Docker da gerekecekti.
- **Bedeli:** SQLite aynı anda tek yazma işlemine izin verir. Küçük bir ekip için yeterli, yoğun yazma yapılan bir sistemde darboğaz olur.

## 2. İş kuralları TaskService içinde

- **Karar:** Beş kuralın hepsi `TaskService` içinde, kendi adını taşıyan küçük metotlarda (`EnsureNextStep`, `EnsureHasCapacityAsync` gibi).
- **Neden:** 3 aktif görev sınırı hem görev başlatılırken hem atanan kişi değişirken geçerli. Kural tek metotta olduğu için iki yol da aynı kontrolü kullanıyor. Controller yalnızca isteği alıp cevabı dönüyor.
- **Alternatif:** Kuralları `TaskItem` sınıfına koymak. Sınır kontrolü kullanıcının diğer görevlerini de saymayı gerektirdiği için kurallar iki yere dağılacaktı.
- **Bedeli:** Kurallar yalnızca `TaskService` üzerinden geçildiğinde uygulanır. Veritabanına doğrudan yazan bir kod onları atlar; örnek veri komutu bunu bilerek yapıyor.

## 3. Kullanıcı bilgisi X-User-Id başlığında

- **Karar:** İsteği yapan kullanıcı `X-User-Id` başlığıyla bildiriliyor. `CurrentUserMiddleware` bunu bütün `/api` adreslerinde kontrol ediyor, eksik veya bilinmeyen kullanıcıyı `401` ile reddediyor.
- **Neden:** Giriş ekranı ve JWT istenmiyordu. Kontrol tek yerde olduğu için yeni bir adres eklendiğinde unutulamaz.
- **Alternatif:** Kullanıcıyı sorgu parametresi veya gövdede almak. O zaman her istek modeline aynı alan eklenecekti.
- **Bedeli:** Güvenli değil; isteyen başkasının numarasını yazabilir. Gerçek kullanımda yerine kimlik doğrulama gelmeli.

## 4. Zamanlar hem görevde hem geçmişte

- **Karar:** Her durum değişikliği `StatusChanges` tablosuna yazılıyor. Ayrıca görevin üzerinde `StartedAt` ve `CompletedAt` var.
- **Neden:** Geçmiş "kim, ne zaman, hangi durumdan hangisine" sorusunu yanıtlıyor. Rapor ise yalnızca iki zamana ihtiyaç duyuyor ve bunları geçmiş tablosuna gitmeden okuyor. Durum geri alınamadığı için bu alanlar en fazla bir kez yazılıyor.
- **Alternatif:** Süreyi yalnızca geçmiş tablosundan hesaplamak.
- **Bedeli:** Aynı zaman iki yerde duruyor. Tutarlı kalmaları için ikisi aynı kayıt işleminde yazılıyor.

## 5. Bilerek eklemediklerim

- **Karar:** Tek API projesi kullandım. Repository katmanı, AutoMapper ve JWT eklemedim.
- **Neden:** EF Core'un `DbContext`'i veri erişimini zaten karşılıyor. Az sayıda model olduğu için dönüşümleri elle yazmak, neyin döndüğünü daha açık gösteriyor.
- **Alternatif:** Katmanları ayrı projelere bölmek.
- **Bedeli:** Proje çok büyürse `TaskService` kalabalıklaşır ve bölünmesi gerekir.

## İş yükü raporu

Rapor tek bir SQL sorgusuyla hesaplanıyor, görevler belleğe çekilmiyor:

```sql
SELECT u.Id, u.Name,
       COUNT(CASE WHEN t.Status <> 2 THEN 1 END)                         AS OpenTaskCount,
       COUNT(CASE WHEN t.Status <> 2 AND t.DueDate < @today THEN 1 END)  AS OverdueTaskCount,
       ROUND(AVG(CASE WHEN t.CompletedAt >= @completedSince
                      THEN (julianday(t.CompletedAt) - julianday(t.StartedAt)) * 24 END), 2)
                                                                         AS AverageCompletionHours
FROM Users u
LEFT JOIN Tasks t ON t.AssigneeId = u.Id
GROUP BY u.Id, u.Name
ORDER BY u.Id
```

- **`LEFT JOIN`**, hiç görevi olmayan kullanıcıları da raporda tutuyor.
- **Sorguyu elle yazdım**, çünkü EF Core SQLite'ta iki tarihin farkının ortalamasını SQL'e çeviremiyor. Bedeli: `julianday` SQLite'a özgü, veritabanı değişirse sorgu da değişmeli.
- **İndeks:** `Tasks (AssigneeId, Status, DueDate, CompletedAt, StartedAt)`. Sorgunun görevlerden okuduğu bütün sütunları içeriyor. Bedeli, görev kayıtlarında indeksin de güncellenmesi ve diskte yer kaplaması.

10.000 örnek görevle, `Release` modunda, aynı bilgisayardan art arda atılan 50 HTTP isteğinin ortanca süresi:

| Durum | Süre |
|---|---|
| İndeksten önce | 3,4 ms |
| İndeksten sonra | 2,4 ms |

Rapor indeks olmadan da hızlıydı, kazanç yaklaşık 1 ms.

## Düşünme sorusu: aynı anda başlatılan iki görev

**1. Benim kodumda ne olur?** Yalnızca biri başarılı olur, diğeri `409` alır. İlk istek yazma kilidini alır, aktif görevleri sayar, kaydeder ve kilidi bırakır. İkinci istek bu sırada bekler, sırası gelince 3 aktif görev sayar ve reddedilir.

**2. Sınırın aşılmasını nasıl önledim?** Sayma ve kaydetmeyi aynı transaction içine aldım. SQLite'ta bu transaction yazma kilidini baştan alıyor (`BEGIN IMMEDIATE`), böylece kontrol ile kayıt arasına başka bir yazma giremiyor.

Korumayı eklemeden önce bunu test ettim: Mehmet'in tek boş yeri varken aynı anda gelen 10 istekten 8'i kabul edildi. Korumadan sonra yalnızca 1'i kabul ediliyor.

PostgreSQL gibi aynı anda birden çok yazmaya izin veren bir veritabanında bu yeterli olmazdı; örneğin atanan kullanıcının satırını kilitlemek gerekirdi.

## Ek özellikler

- **Eşzamanlı istek koruması ve testi:** 3 görev sınırı yalnızca tek tek gelen isteklerde değil, aynı anda gelenlerde de korunuyor.
- **HTTP üzerinden API testleri:** Testler API'ye gerçek istek atıyor ve geçici bir SQLite dosyası kullanıyor. Böylece kullanıcı kontrolü, kurallar ve veritabanı birlikte deneniyor.
- **GitHub Actions:** Her push'ta proje boş bir makinede derleniyor ve testler çalışıyor. Projenin yalnızca benim bilgisayarımda çalışmadığını gösteriyor.

## Belgede belirtilmeyen durumlar

- Tamamlanmış göreve alt görev eklenemez. Eklenebilseydi bitmemiş alt görevi olan bir Done görev oluşurdu.
- Aktif görev sınırı, isteği yapana değil atanan kişiye göre sayılır.
- Son tarihi bugün olan görev gecikmiş sayılmaz. "Bugün" UTC'ye göre belirlenir.
- Son 30 günde tamamlanan görevi olmayan kullanıcının ortalaması `0` değil `null` döner.
- Görev güncelleme bütün kullanıcılara açık olduğu için bir üye, görevi önce kendine atayıp sonra ilerletebilir. Belge atamayı kısıtlamadığı için bunu engellemedim.