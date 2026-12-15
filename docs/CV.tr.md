# CV ve GitHub sunumu

## CV başlığı

**RestoPanel — Restoran Operasyon Yönetimi | C#, .NET 10, Windows Forms, SQLite, xUnit, GitHub Actions**

## Türkçe CV metni

- Masa, sipariş, mutfak durumu, rezervasyon, ürün stoğu ve parçalı tahsilat akışlarını kapsayan, verileri SQLite'ta kalıcı saklayan bir Windows masaüstü uygulaması geliştirdim.
- İş kurallarını ve rol bazlı yetkilendirmeyi arayüzden ayırdım; transaction, eşzamanlılık kontrolü, fiyat anlık görüntüleri ve tekrar gönderilen ödemelerde çift kayıt önleme uyguladım.
- xUnit ile gerçek SQLite üzerinde birim/entegrasyon testleri; Windows ekran doğrulamaları; GitHub Actions derleme-test-paketleme iş akışı ve .NET kurulumuna ihtiyaç duymayan taşınabilir dağıtım hazırladım.

## Kısa CV metni

**RestoPanel:** C#/.NET 10 ve SQLite ile masa, sipariş, stok, rezervasyon ve parçalı tahsilat yönetimi sunan masaüstü uygulaması. Katmanlı yapı, rol bazlı erişim, işlem bütünlüğü, xUnit testleri ve GitHub Actions paketleme akışı.

## English CV entry

**RestoPanel — Restaurant Operations Desktop | C#, .NET 10, WinForms, SQLite, xUnit, GitHub Actions**

- Built an offline desktop application covering tables, orders, reservations, inventory and partial/mixed-tender payment records with persistent SQLite storage.
- Separated UI, application rules and persistence; implemented role-based authorization, atomic transactions, optimistic concurrency, historical price snapshots and idempotent payment recording.
- Added real SQLite integration tests, Windows UI rendering checks and a GitHub Actions build/test/package workflow; produced a self-contained Windows distribution.

## GitHub About alanı

Offline restaurant operations desktop app built with C#/.NET 10, WinForms and SQLite. Orders, reservations, inventory, role-based access, mixed payments, xUnit tests and CI packaging.

Konu etiketleri: `csharp`, `dotnet`, `winforms`, `sqlite`, `desktop-application`, `restaurant-management`, `oop`, `xunit`, `github-actions`.

## Depoyu paylaşmadan önce

1. Değişiklikleri `git status` ve `git diff` ile incele. Özellikle daha önceki ders çalışmasından kalan değişiklikler de bulunabilir.
2. README, kullanım kılavuzu ve `docs/images` ekranlarını kaynak koduyla birlikte gönder. Yerel `.db`, `.user`, `bin`, `obj` ve müşteri dosyalarını ekleme.
3. İlk GitHub Actions çalışmasının sonucunu kontrol et. CI başarı durumunu ancak uzakta geçen çalışmayı gördükten sonra belirt.
4. Windows ZIP dosyasını bir GitHub Release'e ekleyebilir, CV'deki proje bağlantısını deponun ana sayfasına verebilirsin.

Önerilen commit mesajı: `feat: turn RestoPanel prototype into a persistent restaurant desktop app`.

## Mülakatta anlatılabilecek kararlar

- Fiyatlar değişince eski adisyon tutarı neden değişmiyor? Sipariş satırında fiyat anlık görüntüsü tutuluyor.
- Ödeme düğmesine tekrar basılırsa ne oluyor? Aynı işlem GUID'si için ikinci tahsilat oluşturulmuyor.
- Veritabanı işlem ortasında hata verirse? Adisyon, stok ve audit değişiklikleri aynı transaction içinde geri alınıyor.
- Aynı veriye eski ekranla yazılırsa? Sürüm kontrolü eski kaydı reddediyor.
- Neden interface ve abstract sınıf var? Ödeme sözleşmesi türden bağımsız; nakit sınıfı ortak fiş davranışını para üstüyle genişletiyor.

Canlı müşteri kullanımı, satış artışı veya performans yüzdesi gibi ölçülmeyen sonuçları CV'ye ekleme. Kart ödemesi banka entegrasyonu değil, harici POS sonrası tahsilat kaydıdır. GitHub iş akışının yerel olarak hazırlanması, uzakta çalışmasının geçtiği anlamına gelmez.
