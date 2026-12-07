# ETicaretBackend — Claude Code proje rehberi

Bu proje önce ChatGPT Codex Desktop'ta tek repo (`ETicaretAPI`) olarak geliştirildi (10 Kasım – 3 Aralık 2026). 7 Aralık 2026'da frontend ve backend ayrı repolara bölündü. Claude Code buradan devam eder.

## Proje
- Bu repo: `C:\Projeler\ETicaretBackend` → https://github.com/muratcandongel-5957/ETicaretBackend (public, dal `main`)
- Kardeş repo (Angular): `C:\Projeler\ETicaretFrontend` → https://github.com/muratcandongel-5957/ETicaretFrontend. Frontend işi orada yapılır ve oranın `CLAUDE.md` dosyası geçerlidir.
- Eski birleşik repo: https://github.com/muratcandongel-5957/ETicaretAPI (artık geliştirilmiyor). Eski yerel veri yedeği: `C:\Users\murat\Documents\Codex\ETicaretAPI-yerel-yedek`.
- Kaynak: Gençay Yıldız'ın e-ticaret YouTube serisi (liste `PLQVXoXFVVtp1DFmoTL4cPTWEWiqndKexZ`). Kullanıcı ders başlığını, bazen de ekran görüntüsünü verir. Ders **referans alınır ama birebir kopyalanmaz**; mevcut mimariye uyarlanır. Bir ders hem backend hem UI içeriyorsa iki repoda da çalışılır.
- Ayrıntılı kurulum ve kullanım: `README.md`. Postman: `postman/ECommerce.API.postman_collection.json`. Kubernetes: `k8s/README.md`.

## Mimari — `backend/ECommerce.Backend.sln`, .NET 10 (`net10.0`, 5 proje; Windows'ta SDK 11 yüklü)
- Onion katmanları: `Core/ECommerce.Domain`, `Core/ECommerce.Application`, `Infrastructure/ECommerce.Persistence`, `Infrastructure/ECommerce.Infrastructure`, `ECommerce.Api`.
- Generic Repository: `IReadRepository<T>` / `IWriteRepository<T>`. Okuma metotlarında `tracking` parametresiyle dinamik `AsNoTracking`, `FindAsync(id, tracking)`.
- `ChangeTrackingInterceptor` (SaveChangesInterceptor): `CreatedDate` / `UpdatedDate` UTC, PostgreSQL mikrosaniye hassasiyetine yuvarlanır.
- Tüm ID'ler `Guid` / `uuid`.
- CQRS + Mediator (lisanslı MediatR yerine küçük yerel Mediator): ürün, müşteri, sipariş, görsel, kullanıcı, sepet işlemleri `Application/Features` altında command/query handler'larında. Controller'lar `IMediator.Send` çağırır.
- FluentValidation 12 + async `ValidationFilter` (`IAsyncActionFilter`): alan bazlı 400.
- Ürün: GET liste, `GET /api/products/paged?page&pageSize` (`items`, `totalCount`, `page`, `pageSize`), GET by id, POST (201 + Location), PUT, DELETE (204/404/400). Mağaza ve yönetim listeleri ayrı okuma uçları kullanır.
- Dosya: `IFileService` (Application) → `FileService` (Infrastructure). SEO uyumlu ad (`Kırmızı Ürün.png` → `kirmizi-urun.png`, çakışmada `-2`); eski GUID adlı dosyalar hâlâ okunur.
- TPH: `FileRecord` → `ProductImage`, `PdfFile`, `Mp4File`; tek `files` tablosu, `file_type` ayırıcı. Şu an yalnızca ürün görseli yükleniyor.
- Storage: `IStorage` (`UploadAsync`, `DeleteAsync`, `GetFilesAsync`, `HasFileAsync`). `Storage:Provider` = `Local` (varsayılan) | `Azure`. AWS/Google için yalnızca ayar alanı var, seçilirse açık hata verir. Azure yalnızca Azurite'te denendi.
- Elasticsearch ürün araması: Türkçe analizör, fiyat/stok filtresi, sayfalama. PostgreSQL ana kaynak; açılışta yeniden indeksleme, CRUD sonrası indeks güncellemesi.
- Identity (`IdentityUser<Guid>`, ayrı `IdentityContext`), JWT (varsayılan 15 dk), refresh token HttpOnly cookie'de (7 gün, hash'li saklama, rotasyon, tekrar kullanımda zincir iptali). Google/Facebook OAuth kodu hazır, Client ID/Secret girilmedi.
- Rol ve endpoint yetki yönetimi (değişiklik anında uygulanır).
- Sepet, checkout (stok yeniden kontrol, idempotent, sipariş satırına ad/fiyat/adet kopyalanır), sipariş durumu ve tamamlama.
- SMTP e-posta kuyruğu: sipariş tamamlama bildirimi (tek sefer), parola sıfırlama (1 saat, tek kullanımlık, eski oturumları geçersiz kılar). Yerelde Mailpit.
- Ürün QR kodu (PNG) ve QR ile stok güncelleme.
- Serilog + Seq, global exception handler (`ProblemDetails` + `traceId`), SignalR hub'ları `/hubs/...` (sepet olayları yalnızca sahibine, sipariş olayları yalnızca yöneticilere).
- CORS: geliştirmede `localhost:4200` ve `127.0.0.1:4200`; üretimde `Cors__AllowedOrigins__0`.
- Typed `HttpClient` (`IHttpClientFactory`) yalnızca dış servisler için.

## Altyapı
- `compose.yaml`: `api` (.NET 10 Linux, `localhost:5237`), `postgres` (17, `localhost:5432`, veritabanı `ecommerce`), `elasticsearch`, `seq`, `mailpit` (`localhost:8025`). API: `docker compose up -d --build api`.
- `start-postgres.ps1` / `stop-postgres.ps1`. DBeaver'da "ECommerce Docker PostgreSQL" bağlantısı kayıtlı.
- `k8s/`: kind ile yerel Kubernetes (namespace `eticaret`, context `kind-eticaret`). Frontend imajı `../ETicaretFrontend` klasöründen derlenir. Sırlar `k8s/.env.local` (git dışı).
- Sırlar `.env` içinde (git dışı): DB parolası, `JWT_SIGNING_KEY`, `BOOTSTRAP_ADMIN_PASSWORD`. Yerel yönetici: `admin@ecommerce.local`.
- Seq için Datalust lisans onayı henüz verilmedi.

## Bu makinede bilinen kısıtlar
- **Smart App Control açık** ve kapatılmayacak. Yeni derlenen .NET DLL'leri Windows'ta çalıştırılamıyor. API'yi ve geçici testleri Docker Linux container'ında çalıştır. `dotnet build` Windows'ta çalışır.
- Docker Desktop bazen kapalı olur; gerekirse başlat, WSL hatalarını kontrol et.
- Yerel publish çıktısına `appsettings.Development.json` girmemeli (csproj'da engellendi).

## Çalışma kuralları (kullanıcının tercihleri)
- Yanıtlar Türkçe; kısa, sonuç odaklı özet; dosyalara bağlantı ver.
- **Commit/push yalnızca kullanıcı açıkça söyleyince.** Commit'ten önce `.env`, yerel ayar dosyaları ve DB yedeklerinin dışarıda kaldığını kontrol et.
- Kullanıcı "sadece frontend/backend" ya da "mevcuda dokunma" derse kapsamın dışına çıkma.
- Bir özellik ekleyince ilgili UI tarafını da (ETicaretFrontend) bağla; kullanıcı genelde ister.
- Her adımdan sonra: backend derlemesi (0 uyarı/0 hata hedefi), mümkünse Docker'daki canlı API ile doğrulama. Geçici test verisini sonunda temizle.
- README'yi ve Postman koleksiyonunu güncel tut. Postman uygulaması dosyadan **Import** ile güncellenir.
- Geri alınamaz işlemler (volume silme, veri silme) için önce onay iste.

## Sıradaki
Kullanıcı yeni ders başlığını verdiğinde serinin sonraki adımıyla devam et. Açık noktalar: Seq lisans onayı, Google/Facebook Client ID/Secret, Azure'un gerçek hesapla denenmesi, AWS/GCP sağlayıcıları (istenirse).
