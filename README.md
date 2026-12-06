# ECommerce proje kurulumu

## CQRS, Identity ve giriş akışı

Mevcut ürün CRUD/sayfalama/arama, müşteri ve sipariş okuma/yazma, ürün görseli listeleme/yükleme/okuma işlemleri Application/Features altındaki ayrı Command ve Query kayıtlarıyla çalışır. API controller'ları IMediator.Send çağırır; DI üzerinden ilgili IRequestHandler seçilir. Bu projede lisanslı bir MediatR bağımlılığı yerine küçük bir yerel Mediator uygulanmıştır. PostgreSQL, dosya depolama ve Elasticsearch servisleri handler'ların arkasında kalır. Ürün command handler'ları başarılı veritabanı kaydından sonra indeksleme ve dosya temizlemeyi de çağırır. Mevcut FluentValidation filtreleri korunur.

Identity kullanıcıları Persistence/Identity/AppUser içinde IdentityUser<Guid> üzerinden tanımlıdır. IdentityContext, mevcut ticaret tablolarını değiştirmeden AspNetUsers, AspNetRoles ve ilişkili Identity tablolarını aynı PostgreSQL veritabanına ekler. IdentityInitial migration'ı API başlangıcında uygulanır. Normal kayıt hiçbir zaman Admin rolü vermez. Admin rolü ilk kurulumda oluşturulur; BOOTSTRAP_ADMIN_EMAIL ve BOOTSTRAP_ADMIN_PASSWORD birlikte ayarlıysa yönetici hazırlanır. Bu bilgisayarda yerel yönetici bilgileri git dışında kalan .env dosyasındadır. İlk girişten sonra bootstrap parola değişkenini kaldırabilirsiniz; mevcut hesap korunur.

JWT imzalama anahtarı Jwt__SigningKey ortam değişkeninden gelir; Docker Compose bunun için .env içindeki JWT_SIGNING_KEY değerini kullanır. Anahtar kaynak kodunda bulunmaz. Issuer ve Audience appsettings.json içinde ayarlıdır. Access token varsayılan olarak 15 dakika geçerlidir; imza, issuer, audience ve süre API'de doğrulanır. Jwt:AccessTokenMinutes (1–60), Jwt:RefreshTokenDays (1–90) ve Jwt:ClockSkewSeconds (0–120) ayarları başlangıçta doğrulanır. Compose için .env içindeki JWT_ACCESS_TOKEN_MINUTES, JWT_REFRESH_TOKEN_DAYS ve JWT_CLOCK_SKEW_SECONDS değerleri kullanılabilir. Girişte 5 yanlış parola denemesi hesabı 5 dakika kilitler. Auth uçlarında IP başına dakikada 15 istek sınırı vardır. Üretimde HTTPS ve kalıcı Data Protection anahtar depolaması yapılandırılmalıdır.

Angular /register ve /login formları Identity API'sine bağlıdır. Girişten sonra geçerli bir yerel returnUrl varsa o sayfaya gidilir; dış adresler reddedilir. /admin ve alt sayfaları Admin guard ile, /basket oturum guard ile korunur. appIdentityCheck direktifi anonim/kayıtlı/yönetici kullanıcıya göre bağlantıları gösterir. UI kontrolüne ek olarak API'de ürün yazma ve görsel yükleme Admin rolü gerektirir; müşteri ve sipariş uçlarının tümü Admin rolü gerektirir. Ürün okuma ve görsel sunumu herkese açıktır. Oturumsuz istek 401, yetkisiz rol 403 alır.

Access JWT yalnızca sekme belleğinde tutulur. Refresh token, HttpOnly ve SameSite=Strict cookie içinde, /api/auth yoluyla sınırlı saklanır; JavaScript ve JSON yanıtı token'ı okuyamaz. Üretimde Secure zorunludur; yerel Development HTTP kullanımında kapatılır. PostgreSQL RefreshSessions tablosunda yalnızca SHA-256 token hash'i, kullanıcı/güvenlik damgası, oturum zinciri ve süreler saklanır. RefreshTokenSessions migration'ı API başlangıcında uygulanır.

POST /api/auth/refresh cookie'deki token'ı tek kullanımlık olarak tüketir ve yeni access/refresh çifti verir. Yenilemeler aynı oturum zincirinin varsayılan 7 günlük mutlak bitişini uzatmaz. Kullanılmış token tekrar sunulursa zincirin tamamı iptal edilir. PostgreSQL transaction kilidi aynı zincirdeki eşzamanlı rotate/replay/logout işlemlerini sıralar. Kilitli kullanıcı, değişmiş security stamp, süresi dolmuş veya iptal edilmiş oturum yenilenemez. POST /api/auth/logout mevcut zinciri iptal eder ve cookie'yi siler. Bu uçlar güvenilen Origin kontrolü yapar. Daha önce verilmiş access JWT, kendi süresi dolana kadar geçerlidir.

UI açılışta cookie ile sessiz oturum geri yükler; korumalı sayfaların guard'ları bu işlemin bitmesini bekler. API 401 döndürdüğünde interceptor tek bir refresh çağrısını eşzamanlı istekler arasında paylaşır ve her isteği en fazla bir kez yeniden gönderir. Yenileme reddedilirse giriş sayfasına güvenli returnUrl ile dönülür. Başarısız refresh çağrıları kendi kendini yeniden denemez. Başka origin'deki URL'lere token gönderilmez. Tarayıcıda birden fazla sekme aynı cookie'yi paylaşır; aynı eski token'la farklı sekmelerin tam eşzamanlı yenilemesi tekrar kullanım olarak değerlendirilip yeniden giriş gerektirebilir. Üretimde UI ve API'yi aynı site üzerinden sunun.

GlobalErrorInterceptor, auth yenileme akışının sonucunu bekleyip 0/400/401/403/404/409/422/429/5xx hatalarını güvenli Türkçe bildirimlere dönüştürür. Sunucu exception metni kullanıcıya gösterilmez. Hata bileşene de iletilir; form alanı hataları korunur. wasHttpErrorHandled ile eski bileşenler ikinci bildirim üretmez. SKIP_GLOBAL_ERROR HttpContextToken, giriş/kayıt gibi kendi inline mesajını gösteren isteklerde kullanılabilir; sağlık kontrolleri sessiz kalır. Alertify ve Toastr servisleri korunmuştur.

Postman koleksiyonuna Authentication klasörü eklendi. email ve password değişkenlerini ayarlayıp Login çalıştırın; dönen accessToken koleksiyon değişkenine kaydedilir ve diğer isteklerde Bearer olarak kullanılır. Admin işlemleri için .env içindeki yönetici hesabıyla giriş yapın.

Refresh session ve Logout istekleri Postman koleksiyonundadır. Cookie jar açıkken Login/Register yanıtındaki HttpOnly refresh cookie otomatik saklanır ve bu isteklere gönderilir. Refresh token JSON gövdesinde veya koleksiyon değişkeninde bulunmaz. Başarılı yenileme accessToken değişkenini günceller.

### Google ve Facebook

Her iki sağlayıcının sunucu OAuth akışı hazırdır; gerçek sağlayıcı hesapları bu proje tarafından oluşturulmaz. Google Cloud OAuth istemcisinde callback adresini http://localhost:5237/signin-google, Meta uygulamasında http://localhost:5237/signin-facebook olarak kaydedin. Sağlayıcının HTTPS veya geliştirme hesabı/test kullanıcısı gereksinimlerine uygun adres kullanın. Üretimde bunları API'nin HTTPS adresleriyle değiştirin.

.env içinde GOOGLE_LOGIN_ENABLED=true, GOOGLE_CLIENT_ID ve GOOGLE_CLIENT_SECRET veya FACEBOOK_LOGIN_ENABLED=true, FACEBOOK_CLIENT_ID ve FACEBOOK_CLIENT_SECRET değerlerini doldurun. Facebook için ClientId alanına App ID, ClientSecret alanına App Secret gelir. Ardından docker compose up -d --build api çalıştırın. Etkin sağlayıcıların düğmeleri giriş/kayıt ekranında görünür. Authentication:FrontendUrl varsayılan olarak http://localhost:4200 adresidir; farklı UI adresinde ortam değişkeniyle güncelleyin.

OAuth state/correlation kontrolünü ASP.NET Core sağlayıcı middleware'i yürütür. Harici hesap sağlayıcı adı ve ProviderKey ile Identity'ye bağlanır. Aynı e-posta ile mevcut yerel hesabı otomatik birleştirmek yerine giriş reddedilir; böyle bir durumda mevcut parolayla giriş kullanılır. Callback JWT'yi UI'nin /auth/callback fragment'ına iletir; UI bunu hemen adres çubuğundan kaldırır, /api/auth/me ile doğrular ve önceki sayfaya döner. Gerçek Google/Facebook uçtan uca giriş testi için kendi sağlayıcı kimlikleriniz gereklidir.

Bu çalışma alanında iki bağımsız Visual Studio çözümü bulunur:

- Backend: `backend/ECommerce.Backend.sln` — Onion Architecture ile ASP.NET Core Web API, .NET 10
- Frontend: `frontend/ECommerce.Frontend.sln` — Angular 22

Node.js 26 ile Angular 22 uyumludur. Angular CLI proje bağımlılığıdır; global kurulum gerekmez.

## .NET 10 hedefi ve geçiş adımları

Eğitim serisindeki .NET 6 yerine bu projenin beş backend projesi zaten .NET 10 hedefler. Bu aşamada `TargetFramework` değeri değiştirilmedi; mevcut durum doğrulandı. Benzer bir .NET 6 projesini bu düzene geçirirken izlenen adımlar şunlardır:

1. `backend/Core/ECommerce.Domain/ECommerce.Domain.csproj`, `backend/Core/ECommerce.Application/ECommerce.Application.csproj`, `backend/Infrastructure/ECommerce.Persistence/ECommerce.Persistence.csproj`, `backend/Infrastructure/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj` ve `backend/ECommerce.Api/ECommerce.Api.csproj` dosyalarının hepsindeki `<TargetFramework>net6.0</TargetFramework>` satırını `<TargetFramework>net10.0</TargetFramework>` olarak güncelleyin. Katmanların aynı hedefi kullanması proje referanslarını uyumlu tutar.
2. .NET'e bağlı NuGet paketlerini uyumlu ana sürümlere yükseltin. Bu projede EF Core paketleri `10.0.13`, ASP.NET Core OpenAPI `10.0.14`, Npgsql ve PostgreSQL EF sağlayıcısı `10.0.3` sürümündedir. Paketleri değiştirirken ilgili sağlayıcının EF Core 10 ile uyumunu kontrol edin.
3. Derleme ortamında .NET 10 veya daha yeni, `net10.0` hedefini destekleyen bir SDK kullanın. `dotnet --list-sdks` ile yüklü SDK'ları görün. Bu bilgisayarda Windows SDK'sı 11.0.100, Docker derleme imajı `mcr.microsoft.com/dotnet/sdk:10.0`, çalıştırma imajı `mcr.microsoft.com/dotnet/aspnet:10.0` sürümündedir. SDK sürümü ile projenin hedef framework sürümü aynı olmak zorunda değildir.
4. `dotnet restore backend/ECommerce.Backend.sln` ve `dotnet build backend/ECommerce.Backend.sln` ile bütün katmanları doğrulayın. Windows Smart App Control yerel DLL çalıştırmayı engelliyorsa `docker compose up -d --build api` komutuyla Linux içinde derleyip çalıştırın.
5. `GET http://localhost:5237/api/health`, `GET http://localhost:5237/api/health/database` ve `GET http://localhost:5237/api/products` yanıtlarını kontrol edin. Yalnızca hedef framework değişikliği veritabanı şemasını değiştirmez; EF modelinde ayrıca değişiklik varsa migration üretip uygulayın.

## Backend katmanları

| Proje | Görev | Bağımlılık |
| --- | --- | --- |
| `ECommerce.Domain` | `BaseEntity`, `Product`, `Customer` ve `Order` modelleri | Yok |
| `ECommerce.Application` | `IProductService`, generic repository ve ürüne özel repository sözleşmeleri | Domain |
| `ECommerce.Persistence` | EF Core `ECommerceDbContext`, migration, generic repository, ürün uyarlamaları ve servis uygulamaları; bunların bağımlılık kaydı | Application |
| `ECommerce.Infrastructure` | Dış servisler için ayrı bağımlılık kayıt noktası | Application |
| `ECommerce.Api` | HTTP uç noktaları ve iki dış katmanın kayıtlarını çağıran uygulama başlangıcı | Application, Infrastructure, Persistence |

Görseldeki örneklerde `BaseEntity.Id` için `int`, ürün örneklerinde `Guid` kullanılmış. Uyumlu olması için burada `Guid` kullanıldı. `ProductService` ürünleri PostgreSQL'deki `products` tablosundan okur; ekleme ve silmeyi yazma repository'siyle kaydeder. Eğitmenin katman ayrımını izleyerek `ServiceRegistration` dosyaları Persistence ve Infrastructure altında ayrıdır; Infrastructure katmanında dış HTTP çağrıları için typed client kaydı bulunur.

Generic Repository dersinde `IRepository<T>`, `IReadRepository<T>` ve `IWriteRepository<T>` sözleşmeleri Application'a; ortak EF Core uygulamaları `ReadRepository<T>` ve `WriteRepository<T>` Persistence'a eklendi. Ürün için `IProductReadRepository` / `IProductWriteRepository` ile somut uyarlamalar, genel sınıflardan kalıtım alır. `ProductService` okumada tracking'i kapatır; eklemede yeni Guid atayıp `IProductWriteRepository.AddAsync` ve `SaveAsync` çağırır. `POST /api/products` başarılı olduğunda 201, ürün gövdesi ve `Location` başlığı döndürür.

## Veritabanı tasarımı ve migration

Bu bölüm, [veritabanı tasarımı dersindeki](https://www.youtube.com/watch?v=vA4kzB33HQ4) ilişki modelini mevcut projeye uygular. `Customer` birden çok `Order` içerir; her `Order` tek bir `Customer` kaydına bağlıdır. `Order` ile `Product` çoktan çoğa ilişkilidir. EF Core, Domain içinde ayrı bir ara tablo sınıfı olmadan `order_products` tablosunu üretir.

```mermaid
erDiagram
    customers ||--o{ orders : places
    orders ||--o{ order_products : contains
    products ||--o{ order_products : appears_in
```

İlişkiler ve tablo adları `ECommerce.Persistence/Contexts/ECommerceDbContext.cs` içinde eşlenir. `InitialCommerceSchema` migration'ı `customers`, `orders`, `order_products` tablolarını kurdu; önceden oluşturulmuş `products` tablosunu ve üç ürünü korudu. `FileRecordsTph` migration'ı dosya metadatası için `files` tablosunu ekler. Tablolar DBeaver'da `ecommerce → Schemas → public → Tables` altında görünür. `Product.Price` mevcut veritabanıyla uyumlu kalması için `long` olarak bırakıldı.

Yeni bir veritabanında önce migration'ı uygulayın:

```powershell
dotnet tool restore
dotnet ef database update --project backend/Infrastructure/ECommerce.Persistence/ECommerce.Persistence.csproj --startup-project backend/ECommerce.Api/ECommerce.Api.csproj --context ECommerceDbContext
```

Persistence kökündeki `Configuration.cs` tasarım zamanı bağlantı bilgisini yerel, git dışında tutulan dosyadan veya `ConnectionStrings__Postgres` ortam değişkeninden okur. Aynı klasördeki `DesignTimeDbContextFactory.cs` bu bilgiyle migration komutları için context oluşturur. `backend/database/001_create_products.sql` üç örnek ürünü eklemek için tekrar çalıştırılabilir; aynı ürünleri çoğaltmaz. Ürünler `GET /api/products` ile listelenir.

## PostgreSQL durumu

PostgreSQL 17, `compose.yaml` ile Docker Desktop üzerinde çalışır. `./start-postgres.ps1` konteyneri başlatır ve hazır olmasını bekler. `./stop-postgres.ps1` konteyneri durdurur. Veriler `eticaretapi_postgres_data` adlı Docker volume içinde saklanır.

API ve DBeaver bağlantısı `localhost:5432`, `ecommerce` veritabanı ve `postgres` kullanıcısını kullanır. Parola git dışında tutulan `.env` dosyasındaki `POSTGRES_PASSWORD` değeridir. API'nin `backend/ECommerce.Api/appsettings.Development.local.json` bağlantı dizesindeki parola aynı olmalıdır. Docker Desktop çalışırken başlangıç için:

```powershell
./start-postgres.ps1
```

Docker veritabanında `backend/database/001_create_products.sql` dosyasındaki üç temsili ürün bulunur ve mevcut EF Core migration uygulanmıştır. Yeni bir bilgisayarda boş volume ile başlarsanız önce bu SQL dosyasını çalıştırın, ardından migration'ı uygulayın. Eski veritabanı yedeği gerekli değildir.
## Çalıştırma

Windows Smart App Control yerel derlenen API DLL dosyalarını engelliyorsa korumayı açık tutarak API'yi Linux konteynerinde çalıştırın:

```powershell
docker compose up -d --build api
```

Bu komut PostgreSQL ve Elasticsearch'i de başlatır; API bu servislerin hazır olmasını bekler. API `http://localhost:5237` adresinde açılır; Angular proxy ve Postman koleksiyonu aynı adresi kullanır. Bağlantı parolası mevcut `.env` dosyasındaki `POSTGRES_PASSWORD` değerinden alınır. `docker compose ps` ile durumu, `docker compose logs api` ile logları görebilirsiniz. Durdurmak için `docker compose stop api` kullanın.

Backend için Visual Studio'da `backend/ECommerce.Backend.sln` dosyasını açıp `http` profilini başlatın. Komut satırı seçeneği:

```powershell
dotnet run --project backend/ECommerce.Api/ECommerce.Api.csproj --launch-profile http
```

Frontend için ayrı olarak `frontend/ECommerce.Frontend.sln` dosyasını açın veya `frontend` klasöründe şunu çalıştırın:

```powershell
npm start
```

Frontend `http://localhost:4200` adresindedir. Geliştirme sunucusu `/api` isteklerini `http://localhost:5237` adresindeki backend'e yönlendirir. `GET /api/health` API durumunu, `GET /api/health/database` PostgreSQL bağlantısını denetler. `GET /api/products` veritabanındaki ürünleri döndürür.

## Kubernetes

Angular, API, PostgreSQL, Elasticsearch ve Mailpit için yerel Kubernetes kurulumu [Kubernetes kurulum rehberinde](k8s/README.md) yer alıyor.

## Elasticsearch ürün araması

`docker compose up -d --build api` yerel Elasticsearch 9.5.7 servisini başlatır. Compose içindeki `Search__Enabled=true` ve `Search__Url=http://elasticsearch:9200` ayarları API'yi aramaya bağlar. API her açıldığında mevcut PostgreSQL ürünlerinden `products-v1` indeksini yeniden oluşturur; ürün ekleme, güncelleme ve silme işlemleri başarılı veritabanı kaydından sonra indekse yansıtılır. PostgreSQL asıl veri kaynağıdır. Elasticsearch geçici olarak erişilemezse veritabanı işlemi tamamlanır, hata API loguna yazılır; bağlantı düzeldikten sonra API'yi yeniden başlatmak indeksi onarır. Arama servisi çalışmıyorsa arama ucu `503` döndürür.

`GET /api/products/search?name=kalem&page=1&pageSize=10` ürün adını Türkçe analizle arar. `minPrice`, `maxPrice` ve `inStock=true` parametreleriyle fiyat aralığı ve stok filtresi uygulanabilir. Örnek: `GET /api/products/search?name=kalem&minPrice=10&maxPrice=500&inStock=true&page=1&pageSize=10`. Yanıt, mevcut `/api/products/paged` ile aynı `items`, `totalCount`, `page`, `pageSize` biçimindedir. Mağaza ürün ekranındaki arama formu bu ucu kullanır; filtresiz listeleme PostgreSQL sayfalamasını kullanmaya devam eder.

Yerel API'yi Docker dışında çalıştıracaksanız `Search__Enabled=true` ve `Search__Url=http://localhost:9200` ortam değişkenlerini ayarlayın. İsteğe bağlı `Search__IndexName` ve korumalı bir Elasticsearch kurulumu için `Search__ApiKey` kullanılabilir. API anahtarını kaynak koda veya `appsettings.json` dosyasına koymayın. Compose içindeki Elasticsearch güvenliği yalnızca yerel geliştirme için kapalıdır ve port sadece `127.0.0.1` adresine bağlanır. Elasticsearch volume'u `elasticsearch_data` olarak saklanır. Bu özellik PostgreSQL migration'ı gerektirmez. Elasticsearch için Docker Desktop'a yeterli bellek ayırın.

## Sipariş yönetimi, SMTP ve erişim

Yönetim panelindeki `/admin/orders` ekranında siparişleri müşteri, sipariş numarası ve duruma göre filtreleyebilirsiniz. Detay penceresi sipariş anında kaydedilen ürün satırlarını, adresi ve toplamı gösterir. **Siparişi tamamla** işlemi tarihi kaydeder ve müşterinin bağlı hesabı varsa SMTP bildirimi kuyruğa ekler. Aynı siparişin yeniden tamamlanması ek bildirim üretmez. Eski kayıtlarda geçmiş fiyat ve adet bilgisi olmayabilir.

Docker geliştirme ortamı SMTP hedefi olarak yerel Mailpit kullanır. `docker compose up -d --build api` komutundan sonra test e-postalarını [Mailpit](http://localhost:8025) ekranında görebilirsiniz. Gerçek SMTP için `.env` dosyasında `SMTP_HOST`, `SMTP_PORT`, `SMTP_FROM`, `SMTP_USERNAME`, `SMTP_PASSWORD` ve `SMTP_SECURITY` ayarlarını kullanın. Sağlayıcınıza göre `StartTls` veya `SslOnConnect` seçin. Docker anahtar volume'u, API yeniden başladığında sıradaki e-postaların ve parola sıfırlama bağlantılarının çalışmasına devam etmesini sağlar.

Giriş ekranındaki **Parolamı unuttum** bağlantısı e-posta isteği oluşturur. Yanıt hesabın bulunup bulunmadığını göstermez. Yerel parola kullanılan hesaplar için bir saat geçerli bağlantı gönderilir. Başarılı sıfırlama kullanılan bağlantıyı ve önceki JWT/refresh oturumlarını geçersiz kılar.

**Roller**, **Endpoint yetkileri** ve **Kullanıcılar** sayfaları Admin rolüne açıktır. Rolü oluşturun, işlem izinlerini seçin ve kullanıcıya atayın. Yönetim API'si her istekte güncel izinleri kontrol eder. Mağazanın mevcut herkese açık ürün GET adresleri korunur. Yönetim ürün listesi `GET /api/products/manage/paged` adresinde `products.read` ister.

Ürün tablosundaki **QR kod** düğmesi kodu gösterir ve PNG indirme sunar. **QR ile stok** ekranında kamera veya görsel dosyası ile kodu okutun ve yeni stok adedini kaydedin. Tarayıcı kamerayı localhost veya HTTPS üzerinden açabilir. Başka bir işlem stok değerini değiştirdiyse API 409 döndürür ve ekrana güncel değer gelir.

## Serilog, Seq ve API hataları

Serilog, API isteklerini süre, durum kodu, iz kimliği ve varsa kullanıcı kimliği ile konsola kaydeder. Beklenmeyen hatalar sunucuda exception bilgisiyle kaydedilir. API istemcisi ise `application/problem+json` biçiminde genel bir mesaj, HTTP durum kodu ve `traceId` alır. Seq'te ilgili hatayı `TraceId = 'yanıttaki-iz-kimliği'` ifadesiyle bulun.

Yerel Seq için [Datalust lisansını](https://datalust.co/doc/eula-current.pdf) kabul ettikten sonra git dışında kalan `.env` dosyasında `SEQ_ACCEPT_EULA=Y`, `SEQ_ADMIN_PASSWORD=<yerel-parola>` ve `SEQ_SERVER_URL=http://seq:80` değerlerini ayarlayın. `docker compose --profile observability up -d --build seq api` komutuyla çalıştırıp [Seq Events](http://localhost:5341) ekranına `admin` hesabıyla giriş yapın. Seq başlangıç parolasını ilk girişte değiştirmenizi ister. Seq yalnızca yerel adreste yayınlanır ve verilerini `seq_data` Docker volume'unda saklar. Başka bir Seq sunucusu kullanırken `Seq__ServerUrl` ve gerekirse `Seq__ApiKey` ortam değişkenlerini verin. Seq adresi boş bırakıldığında API logları konsola yazar.

## SignalR ile canlı ürün listeleri

Mağaza ve yönetim ürün sayfaları `/hubs/products` adresine bağlanır. Ürün ekleme, güncelleme veya silme başarılı olduğunda API, `ProductChanged` olayını yayınlar. Listeler geçerli sayfayı ve arama filtrelerini kullanarak veriyi tekrar çeker. Bağlantı geri geldiğinde arada kaçan değişiklikleri almak için liste yenilenir. Geliştirmede Angular proxy WebSocket isteklerini API'ye yönlendirir. Dağıtımda `/hubs/*` yollarını API'ye yönlendirin ve ters proxy'de WebSocket yükseltmesini etkinleştirin.

## Alışveriş sepeti ve sipariş

Mağaza ürün sayfasındaki **Sepete ekle** düğmesi stoktaki ürünü giriş yapan kullanıcının sepetine ekler. Mağaza menüsündeki **Sepet** düğmesi Angular Material penceresini ihtiyaç anında yükler. Aynı içerik `/basket` adresinden de açılır. Sepette adet değiştirilebilir, ürün kaldırılabilir ve teslimat adresi girilerek sipariş oluşturulabilir. Bu akışta ödeme alınmaz.

`GET /api/basket` aktif sepeti döndürür. `POST /api/basket/items` ürün kimliği ve adet alır. `PUT /api/basket/items/{itemId}` adedi değiştirir ve `DELETE /api/basket/items/{itemId}` satırı kaldırır. `POST /api/basket/checkout` isteği `basketId`, `address`, `expectedTotal` ve isteğe bağlı `note` alır. Tüm işlemler JWT'deki kullanıcıya göre yetkilendirilir. Stok veya toplam değiştiğinde API 409 döndürür. Aynı sepet için tekrar gönderilen checkout, önceki sipariş numarasını döndürür.

`ShoppingBasketCheckout` migration'ı API açılışında Identity migration'larından sonra uygulanır. PostgreSQL, kullanıcı başına tek aktif sepeti ve sepet başına tek siparişi zorunlu tutar. Checkout sırasında stok düşümü ve sipariş kaydı aynı transaction içinde tamamlanır. Sipariş yöneticileri `/admin/orders` ekranında sipariş anındaki ürün adını, adedi, birim fiyatı ve toplamı görebilir. Önceden kaydedilen siparişler mevcut ürün kimliği listesini kullanmaya devam eder.

Angular, ihtiyaç olan hub'lara ayrı ayrı bağlanır. `/hubs/products` herkese açık ürün değişiklikleri için kullanılır. `/hubs/basket` olayları yalnızca sepet sahibine, `/hubs/orders` olayları yalnızca Admin rolüne iletilir. Kimlik doğrulaması gereken bağlantılar JWT süresi dolunca güncel token ile yeniden kurulur. Yeniden bağlanan ekranlar durumu HTTP üzerinden tekrar alır.

## Ürün görseli yükleme

Yönetim ekranında `/admin/products` sayfasındaki **Görsel yükle** düğmesi, seçilen ürünün kimliğiyle `ProductImageDialogComponent` diyaloğunu açar. Diyalog mevcut görselleri ve TPH dosya kayıtlarını gösterir; kayıt tablosunda ID, dosya adı, göreli yol, `file_type`, boyut ve kayıt zamanı bulunur. `FileUploadComponent` içindeki görseller dosya seçiciyle veya alana sürüklenip bırakılarak seçilir; seçilen dosyaların adları yüklemeden önce görünür. Bileşen dosyaları `FormData` ile seçilen ürünün API yoluna gönderir; yükleme yüzdesini ve API hata mesajlarını gösterir. Önce ürünü oluşturun, ardından satırından görsel yükleyin.

API uçları: `GET /api/products/images/{productId}` görselleri listeler, `POST /api/products/images/{productId}` `files` adlı çoklu dosya alanını kabul eder, `GET /api/products/images/{productId}/{fileName}` görseli sunar. Bir istekte 1–5 JPEG, PNG veya WebP dosyası yüklenebilir; dosya başına sınır 5 MB'tır. API uzantıyı ve dosya imzasını denetler. Ürün silinince görselleri de temizlenir.

Görsel listeleme ve yükleme yanıtları mevcut `fileName`, `url`, `sizeBytes`, `contentType` alanlarına ek olarak TPH kaydının `id`, `path`, `fileType` ve `createdDate` alanlarını döndürür. Angular bu alanları aynı ürün görseli ekranında gösterir.

Dosya depolama sözleşmesi `IStorage` Application katmanındadır; `LocalStorage` ve `AzureBlobStorage` uygulamaları Infrastructure katmanındadır. `UploadAsync` dosyaları kaydedip ad ve metadata döndürür; `DeleteAsync` tek dosyayı siler; `GetFilesAsync` dizindeki dosyaları listeler; `HasFileAsync` dosyanın varlığını kontrol eder. `OpenReadAsync` dosyayı akış olarak sunar, `DeleteAllAsync` ürün silindiğinde yalnızca ilgili ürünün dosyalarını temizler. Ürün görseli servisi ve API bu sözleşmeyi kullanır; fiziksel yol API yanıtına çıkmaz. İki sağlayıcı aynı görsel doğrulama ve SEO uyumlu adlandırma kurallarını kullanır. Yerel `IFileService`/`FileService` uygulaması dosyaları uygulama ağacının dışında saklar. Azure sağlayıcısı özel bir Blob container'ında ürün Guid'ini önek olarak kullanır. Bu değişiklik veritabanı migration'ı gerektirmez.

### Depolama sağlayıcısını seçme

`Storage:Provider` değeri varsayılan olarak `Local`'dır. Azure için `Azure` seçin; `Storage:Azure:ConnectionString` ve `Storage:Azure:ContainerName` değerlerini sağlayın. Bağlantı dizesini `appsettings.json` veya kaynak koduna yazmayın. Docker kullanırken git dışında tutulan `.env` dosyasına `STORAGE_PROVIDER=Azure`, `AZURE_STORAGE_CONNECTION_STRING=<Azure bağlantı dizesi>` ve isteğe bağlı `AZURE_STORAGE_CONTAINER=product-images` ekleyip `docker compose up -d --build api` çalıştırın. Yerel API'de aynı değerleri `Storage__Provider`, `Storage__Azure__ConnectionString` ve `Storage__Azure__ContainerName` ortam değişkenleriyle verin. Azure seçilip bağlantı bilgisi eksikse uygulama başlangıçta açık bir yapılandırma hatası verir. Azure container'ı ilk yüklemede özel erişimle oluşturulur; indirme mevcut API URL'si üzerinden akar.

`Storage:AWS` (`BucketName`, `Region`) ve `Storage:Google` (`BucketName`, `ProjectId`) alanları sonraki sağlayıcılar için ayrıldı. `Storage:Provider` değerleri `AWS` veya `Google` olarak seçildiğinde uygulama, uyarlama henüz olmadığı için başlangıçta açık bir hata verir; bu sağlayıcılar şimdilik dosya işlemi yapmaz. İleride ilgili `IStorage` uygulaması eklenip DI seçimine bağlanabilir.

Sağlayıcı değiştirmek mevcut dosyaları kendiliğinden taşımaz. Şu anda Docker volume'unda duran görseller, Azure seçildiğinde Azure listesinde görünmez; taşınana kadar `Local` kullanın veya dosyaları önce Azure'a aktarın. `files.path` alanı ürünün göreli dizinidir, bulut sağlayıcısı adı değildir. Yeni Azure görselleri aynı API URL ve TPH kayıt biçimini kullanır.

Yeni yüklenen görsellerin adları özgün dosya adından küçük harfli, ASCII ve tire ayrımlı olarak üretilir: `Kırmızı Çiçek Ürün.png` → `kirmizi-cicek-urun.png`. Aynı ad tekrar yüklenirse `kirmizi-cicek-urun-2.png` gibi numaralı ad kullanılır; uzun adlar kısaltılır, okunabilir karakter kalmazsa `gorsel` adı kullanılır. Daha önce yüklenen GUID adlı görseller yeniden adlandırılmaz; eski bağlantıları ve listelenmeleri çalışmaya devam eder.

Dosya metadatası EF Core TPH ile tek `files` tablosuna kaydedilir. `FileRecord` ortak alanları (`id`, `file_name`, `path`, `size_bytes`, `content_type`, tarihler) taşır; `file_type` discriminator'ı `ProductImage`, `PdfFile` ve `Mp4File` alt türlerini ayırır. Şu anda yalnızca ürün görseli yükleme akışı kayıt oluşturur; PDF ve MP4 türleri ilerideki akışlara hazırdır. `ProductImage` kayıtlarının `product_id` alanı ürüne bağlıdır ve ürün silinince cascade ile silinir. Eski fiziksel görseller ilk listeleme veya açılma isteğinde kayda alınır. Dosyanın kendisi veritabanında değil, fiziksel depoda kalır; TPH için `FileRecordsTph` migration'ı uygulanmalıdır.

DBeaver'da kayıtları görmek için `SELECT id, file_name, path, file_type, product_id FROM public.files;` sorgusunu çalıştırın.

Docker'da görseller `eticaretapi_product_images` volume'unda saklanır; API konteyneri yeniden oluşturulduğunda kalır. Yerel API çalıştırmasında varsayılan dizin kullanıcıya ait `ECommerce/product-images` yerel uygulama veri dizinidir. Farklı bir konum için `FileStorage__RootPath` ortam değişkenini ayarlayın. Eski `ProductImages__StoragePath` ayarı da uyumluluk için okunur.

## Ürün listesi ve sayfalama

`GET /api/products/paged?page=1&pageSize=10` yanıtı `{ items, totalCount, page, pageSize }` biçimindedir. `page` 1'den başlar; `pageSize` 1–100 arasındadır. Geçersiz değerler 400 döndürür. `ProductService` ürünleri PostgreSQL'de ada ve ardından Guid'e göre sıralayıp `Skip`/`Take` ile yalnızca istenen sayfayı okur; `CountAsync` toplam kayıt sayısını sağlar. Eski `GET /api/products` dizi yanıtı uyumluluk için korunur.

Yönetim ürün ekranı Material tablo ve paginator, mağaza ürün ekranı kartlar ve paginator kullanır. Paginator'ın sıfırdan başlayan `pageIndex` değeri API isteğinde `pageIndex + 1` olarak gönderilir. İki ekran da sayfa değişiminde sunucudan yeni veri ister; veriyi istemcide ikinci kez dilimlemez. Ürün ekleme veya güncelleme sonrasında yönetim ekranındaki geçerli sayfa yenilenir.

## Ürün silme ve onay dialog'u

`DELETE /api/products/{id}` Guid kimliğiyle ürünü siler. Başarılı işlem 204, bulunamayan ürün 404, boş Guid 400 döndürür. `ProductService`, `IProductWriteRepository.RemoveAsync` ve `SaveAsync` kullanır. Mevcut veritabanı şeması `order_products` bağlantılarını cascade ile sildiğinden bir ürünü silmek, siparişlerle olan bağlantılarını da kaldırır; sipariş kayıtları kalır.

Yönetim tablosundaki `appDeleteProduct` directive'i ürünün adını gösteren Material onay dialog'unu açar. Vazgeçme veya dialog'u kapatma durumunda DELETE isteği gönderilmez. Onaydan sonra istek tek kez gönderilir; art arda tıklama ikinci dialog açmaz. Başarıda bildirim gösterilip geçerli sayfa yenilenir. Son sayfadaki son ürün silinirse önceki sayfaya dönülür; 404 durumunda liste yeniden yüklenir.

## Merkezi diyalog yapısı

Angular onay pencerelerinin ortak görünümü `shared/dialog/BaseDialogComponent` içindedir. Başlık, mesaj, isteğe bağlı ek açıklama ve düğme metinleri `ConfirmDialogData` ile verilir. `DialogService.confirm(...)` Material diyalog genişliğini ve erişilebilirlik etiketini tek yerde ayarlar; sonuç `true`, `false` veya pencere kapatıldığında `undefined` olabilir. Ürün silme directive'i bu servisi kullanır ve yalnızca `true` sonucunda silme isteği gönderir. Yeni onay diyalogları aynı servisi çağırabilir.

## Angular çoklu layout

Kök `App` yalnızca ana `router-outlet` bileşenini barındırır. Mağaza rotaları (`/`, `/products`, `/basket`) `frontend/src/app/layouts/store` altındaki üst menülü StoreLayoutModule ile açılır. Yönetim rotaları (`/admin/dashboard`, `/admin/orders`, `/admin/products`, `/admin/customers`) `frontend/src/app/layouts/admin` altındaki yan menülü AdminLayoutModule ile açılır. Her layout kendi içindeki `router-outlet` ile sayfalarını gösterir. Admin layout, ayrı `AdminSidebarComponent` ve `AdminHeaderComponent` bileşenlerini kullanır. Mağaza layout, `StoreHeaderComponent`, `StoreIntroComponent` ve `StoreFooterComponent` bileşenlerinden oluşur. API durum göstergesi `shared` modülünden iki layout'a eklenir.
## Angular Material ve Bootstrap

Frontend bağımlılıklarına Angular Material/CDK 22 ve Bootstrap 5 eklendi. `angular.json` önce Bootstrap CSS'i, sonra Material temasını ve proje stillerini yükler; Bootstrap etkileşim paketi de dahil edilmiştir. Yönetim ürün formu, tablosu, paginator'ı ve silme dialog'u Material bileşenlerini; mağaza ürün kartları Bootstrap ızgarasını kullanır. Material modülleri yalnızca ilgili ürün modülüne import edilir.
## Alertify bildirimleri

Frontend'de `core/notifications` altındaki `MessageType` enum'u `error`, `message`, `notify`, `success` ve `warning` türlerini tanımlar. `AlertifyService.show(metin, tür, saniye)` bildirimi sağ üst köşede gösterir. Ürün, müşteri ve sipariş yükleme hataları bu servisle bildirilir. Uyarı metinleri HTML olarak yorumlanmadan eklenir. AlertifyJS 1.14.0 GPL-3.0 lisanslıdır; kapalı kaynak dağıtım için ticari lisans koşulları ayrıca değerlendirilmelidir.
## Toastr bildirimleri

Alertify yapısı korunur: ürün, müşteri ve sipariş listeleme hatalarını göstermeye devam eder. Ürün oluşturma, güncelleme ve silme sonuçları ise `ToastrNotificationService.show(metin, tür, başlık?, süreMs?)` üzerinden bildirilir. Toastr sağ üstte, kapatma düğmeli, ilerleme çubuklu ve yinelenen mesajları engelleyecek şekilde yapılandırılmıştır; renkleri `src/styles.scss` içinde özelleştirilmiştir. `MessageType` enum'unun beş türü iki serviste de kullanılabilir. `ngx-toastr` 20'nin Angular 21 peer aralığı nedeniyle `frontend/.npmrc` içinde uyumluluk ayarı bulunur; Angular 22 derlemesi ve testleriyle doğrulanır.
## Spinner bekleme altyapısı

`LoadingService`, eşzamanlı `/api/` isteklerini sayar. `loadingInterceptor`, yanıt, hata veya iptal sonunda sayacı azaltır. Kısa isteklerde ekranın yanıp sönmemesi için tam ekran Material spinner 200 ms sonra görünür; tüm istekler bittiğinde kapanır. `/api/health` çağrıları göstergeyi tetiklemez. İstisna gereken istekler `SKIP_LOADING` HTTP context değeriyle atlanabilir. Mevcut sayfa yükleme mesajları ve bildirim servisleri korunur.
## CORS politikası

Backend, `Cors:AllowedOrigins` listesindeki origin'lere GET, POST, PUT ve DELETE istekleri için CORS yanıtı verir. Geliştirme ayarları `http://localhost:4200` ve `http://127.0.0.1:4200` adreslerini içerir. Üretimde izin verilen frontend adresini ortam değişkeniyle (örneğin `Cors__AllowedOrigins__0=https://frontend.example.com`) tanımlayın; origin değerine sonda `/` eklemeyin. Liste boşsa CORS middleware'i etkinleşmez. Angular'ın mevcut geliştirme proxy'si kullanılmaya devam edebilir.

## FluentValidation ve ValidationFilter

API'de FluentValidation 12.2.0 ile `ProductRequest`, `CustomerRequest` ve `OrderRequest` kuralları tanımlıdır. POST ve PUT action'larındaki `ValidationFilter<TRequest>` validator'ı asenkron çalıştırır; başarısız istekte controller'a geçmeden HTTP 400 ve `errors` alanı içeren `ValidationProblemDetails` döndürür. Hata anahtarları JSON alan adlarıyla (`name`, `stock`, `price` gibi) uyumludur. Ürün adı ve müşteri adı boşluklardan oluşamaz ve en fazla 200 karakterdir; stok ile fiyat negatif olamaz. Siparişte müşteri Guid'i, açıklama, adres ve ürün Guid'leri doğrulanır. Malformed JSON için ASP.NET Core'un model bağlama hatası yanıtı geçerlidir. Bu doğrulama için veritabanı migration'ı gerekmez.

Angular yönetim ürün formunda zorunlu alan, uzunluk ve negatif sayı denetimleri kullanıcıya gösterilir. API'den gelen 400 `errors` yanıtı ilgili alanların altında gösterilir; genel sunucu hataları mevcut Toastr bildirimiyle iletilir. Müşteri ve sipariş yönetim sayfalarında henüz yazma formu bulunmadığından bu alanların kuralları şu anda API tarafında uygulanır.
## Custom HttpClient servisleri

Frontend'deki `HttpClientService`, `RequestParameters` ile controller, action, isteğe bağlı base URL, tam endpoint ve başlıkları birleştirir. `API_BASE_URL` varsayılan olarak `/api` değerindedir; mevcut Angular proxy ve CORS düzeniyle uyumludur. `CatalogApiService` ürün, müşteri ve sipariş GET işlemleri ile ürün PUT işlemini; admin ürün bileşeninin `ProductService` servisi ürün POST ve DELETE işlemlerini bu ortak istemci üzerinden çağırır. `fullEndPoint` verilirse tam URL aynen kullanılır ve controller/id eklenmez.

Backend'de `IHttpClientService` sözleşmesi ve `HttpClientService` uygulaması, dış HTTP servislerinden JSON okuma/gönderme için `IHttpClientFactory` üzerinden kaydedilir. Henüz harici servis adresi tanımlı olmadığı için bu typed client API'nin kendi endpoint'lerini çağırmaz; tüketici, mutlak HTTP/HTTPS URI geçirir. Mevcut controller ve veritabanı servisleri kullanılmaya devam eder.
## Postman

Taşınabilir koleksiyon postman/ECommerce.API.postman_collection.json dosyasındadır. Postman'da bu dosyayı Import ile çalışma alanına aktarın. Koleksiyonun baseUrl değişkeni http://localhost:5237 adresini kullanır.

- System: GET /api/health, GET /api/health/database
- Products: GET /api/products, GET /api/products/paged?page={{page}}&pageSize={{pageSize}}, GET /api/products/{id}, POST /api/products, PUT /api/products/{id}, DELETE /api/products/{id} (koleksiyonda siparişlerden sonra çalışır)
- Customers: GET /api/customers, GET /api/customers/{id}, POST /api/customers, PUT /api/customers/{id}
- Orders: GET /api/orders, GET /api/orders/{id}, POST /api/orders, PUT /api/orders/{id}

Create istekleri dönen Guid değerlerini koleksiyon değişkenlerine kaydeder. Update isteklerini ilgili create isteğinden sonra çalıştırın. Sipariş isteklerinden önce bir ürün ve müşteri oluşturun. İsteklerde HTTP durumu ve temel yanıt alanları denetlenir.

API ve Docker PostgreSQL çalışırken koleksiyonu yerel dosyadan çalıştırabilirsiniz.

~~~powershell
postman collection run postman/ECommerce.API.postman_collection.json
~~~
