# Yerel Kubernetes kurulumu

Docker Desktop Linux container modunda çalışırken [kind](https://kind.sigs.k8s.io/docs/user/quick-start/) ve `kubectl` ile tek düğümlü bir geliştirme kümesi kurabilirsiniz. [ETicaretFrontend](https://github.com/muratcandongel-5957/ETicaretFrontend) ve ETicaretBackend depolarını aynı üst dizinde ayrı klasörlere alın. Komutları ETicaretBackend kökünde PowerShell üzerinden çalıştırın. Frontend başka bir konumdaysa `docker build` komutuna o klasörün yolunu verin.

```powershell
kind create cluster --name eticaret --wait 120s
docker build -f backend/ECommerce.Api/Dockerfile -t eticaretapi-api:k8s-local .
docker build -t eticaretapi-web:k8s-local ../ETicaretFrontend
kind load docker-image eticaretapi-api:k8s-local eticaretapi-web:k8s-local --name eticaret
```

`k8s/.env.example` dosyasını `k8s/.env.local` olarak kopyalayın. PostgreSQL için rastgele harf ve rakamlardan oluşan bir parola belirleyip hem `POSTGRES_PASSWORD` alanına hem bağlantı dizesindeki `Password=` bölümüne yazın. JWT imzalama anahtarı için en az 32 baytlık rastgele bir değer kullanın. İsteğe bağlı yönetici hesabının parolası en az on karakter olmalı ve büyük harf, küçük harf, rakam ile özel karakter içermelidir.

```powershell
kubectl --context kind-eticaret apply -f k8s/namespace.yaml
kubectl --context kind-eticaret -n eticaret create secret generic ecommerce-secrets --from-env-file=k8s/.env.local --dry-run=client -o yaml |
    kubectl --context kind-eticaret apply --server-side -f -
kubectl --context kind-eticaret apply -k k8s
kubectl --context kind-eticaret -n eticaret rollout status deployment/api --timeout=300s
kubectl --context kind-eticaret -n eticaret get pods,svc,pvc
kubectl --context kind-eticaret -n eticaret port-forward svc/frontend 8080:8080
```

Port-forward açıkken uygulamayı [localhost:8080](http://localhost:8080) adresinden açın. Nginx Angular rotalarını, `/api/` isteklerini ve `/hubs/` SignalR bağlantılarını aynı adreste sunar. API başlangıçta EF Core migration’larını çalıştırır. [Veritabanı sağlık kontrolü](http://localhost:8080/api/health/database) üzerinden bağlantıyı doğrulayabilirsiniz.

Mailpit gelen kutusuna erişmek için ayrı bir terminalde `kubectl --context kind-eticaret -n eticaret port-forward svc/mailpit 8025:8025` çalıştırın ve [localhost:8025](http://localhost:8025) adresini açın. Seq için var olan örneğin adresi ve API anahtarı Secret üzerinden verilebilir. API loglarını `kubectl --context kind-eticaret -n eticaret logs deployment/api` komutuyla okuyabilirsiniz.

Küme PostgreSQL, Elasticsearch, Mailpit, yüklenen görseller ve Data Protection anahtarları için kendi kalıcı disklerini kullanır. Mevcut Docker Compose verisini bu kümeye taşımak ayrı bir işlemdir. API, başlangıç migration’ları, dosya diski ve SignalR bağlantıları için tek kopya olarak çalışır.

Kod güncellenince ilgili imajı yeniden derleyip `kind load docker-image` ile yükleyin. Pod’ları yeni imajla başlatmak için `kubectl --context kind-eticaret -n eticaret rollout restart deployment/api deployment/frontend` çalıştırın. İlk kurulumdan sonra yerel Secret değişiklikleri için API’yi yeniden başlatın. Var olan PostgreSQL diskinin parolasını PostgreSQL içinde de değiştirin.
