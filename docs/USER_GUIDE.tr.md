# RestoPanel kullanım kılavuzu

## İlk kurulum

Windows paketini bir klasöre çıkartın ve `RestoPanel.exe` dosyasını çalıştırın. İlk açılışta kendi adınız, kullanıcı adınız ve en az 10 karakterlik şifrenizle müdür hesabı oluşturun. Başlangıç için 12 masa oluşturulur. Masa numaraları, kapasite ve bölümler düzenlenebilir.

Denemek için `Demo.bat` dosyasını çalıştırıp **1**'i seçin. Demo veritabanı ilk açılışta örnek ürünler, personel, masalar, siparişler, rezervasyon ve tahsilat kayıtlarıyla oluşturulur. Demo hesapları `manager`, `waiter`, `cashier`, `developer`. Ortak demo şifresi `RestoDemo2026!`.

Yeni bir sunum öncesinde demo penceresini kapatın. Aynı menüde **2**'yi seçip `SIL` yazarak demo veritabanını silin. Demo ekranında yaptığınız değişiklikler de silinir. **1**'i tekrar seçtiğinizde örnek veriler baştan oluşturulur. Silme işlemi yalnızca demo veritabanını ve ona bağlı SQLite dosyalarını hedefler.

## İlk gün yapılacaklar

1. **Müdür → Menü yönetimi → Yeni ürün** üzerinden ürünleri, fiyatları ve açılış stoklarını girin.
2. **Garson → Masalar** ekranında kartlara sağ tıklayarak masaları düzenleyin veya masa ekleyin. Bu işlem müdür yetkisi gerektirir.
3. **Müdür → Personel & yetki → Personel** üzerinden hesapları oluşturun. Personel ilk girişte geçici şifresini değiştirmek zorundadır.
4. Profil adınıza tıklayarak kendi şifrenizi değiştirebilir veya oturumu kapatabilirsiniz.

Üstteki çalışma alanları kullanıcı hesabını değiştirmez. Müdür tüm çalışma alanlarına erişebilir; diğer hesaplar kendi rollerinde çalışır. Yetkiler işlem katmanında da kontrol edilir.

## Masalar ve sipariş

- Önce masayı seçin. **Sipariş ekle** düğmesi menüyü açar; ürünü seçip adet ve not girin.
- Sipariş kaydedildiğinde ürün stoğu aynı işlemde düşer. Yetersiz stokta sipariş oluşturulmaz.
- Adisyon veya mutfak satırına sağ tıklayarak yalnızca **Bekliyor** durumundaki sipariş iptal edilebilir. Stok geri eklenir.
- Mutfak satırına çift tıklayarak **Bekliyor → Hazırlanıyor → Hazır → Servis edildi** sırasını ilerletin.
- **Masayı taşı** düğmesi adisyonu boş bir masaya taşır. Kısmen ödenen adisyon taşınamaz; ürünleri değiştirilemez.
- Misafir girişi yapılıp sipariş girilmeyen boş bir adisyonu, adisyon listesinin sağ tık menüsünden kapatabilirsiniz.

## Ödeme

**Kasiyer → Açık adisyonlar** ekranında masayı seçip **Ödeme al** düğmesini kullanın. Banka kartı, nakit veya nakit + kart seçilebilir.

Kısmi ödeme için tutarı azaltın. Kaydedilen toplam, kalan borcu aşamaz. Nakit ödemede müşteriden alınan tutarı girin; para üstü hesaplanır. Kalan tutar sıfır olduğunda adisyon kapanır ve masa yeniden boş duruma geçer.

Kart işlemini önce harici POS cihazında tamamlayın, sonra uygulamaya kaydedin. Uygulama bankadan para çekmez. Tahsilatlar ve kasa ekranları yalnızca gerçekten kaydedilen ödemeleri gösterir.

Adisyon satırına veya tahsilata sağ tıklayarak bilgi belgesini TXT biçiminde kaydedebilirsiniz. Bu belge mali fiş veya fatura yerine geçmez.

## Rezervasyon

Misafir adı, masa, kişi sayısı, başlangıç zamanı ve süre girin. Kapasite aşımı ve çakışan saatler engellenir. Başlangıca iki saat kala masa rezerve görünür.

Misafir geldiğinde rezervasyon satırına sağ tıklayıp **Misafir geldi** seçin. Bu işlem boş adisyon açarak masayı dolu tutar. Erken veya süresi bitmiş rezervasyonda giriş yapılamaz. Henüz sonuçlandırılmayan rezervasyonlar aynı menüden iptal edilebilir.

## Menü, stok ve personel

Ürünün **Düzenle** düğmesi ad, kategori, fiyat, satış durumu ve kritik eşik alanlarını açar. Fiyat değişince eski siparişin birim fiyatı korunur. Ürünü satışa kapatmak geçmiş satışları silmez.

Stok ekranında ürüne çift tıklayın. **Stok girişi** veya **İsraf / fire** seçip adet ve açıklama girin. İsraf mevcut stoğu aşamaz. Buradaki stok, malzeme reçetesi yerine satılabilir ürün adedidir.

Personel ekranındaki sağ tık menüsü hesap aktifliği ve geçici şifre sıfırlama işlemlerini sunar. Kendi hesabınızı devre dışı bırakamazsınız. Devre dışı bırakılan hesap mevcut oturumuyla yeni işlem yapamaz. Beş başarısız girişten sonra hesap beş dakika kilitlenir.

## Rapor ve dışa aktarma

Raporlarda **Bugün**, **Son 7 gün** ve **Bu ay** seçilebilir. Ürün satışları kapatılmış adisyonlara; ödeme raporu tahsilat zamanına göre hesaplanır. Bu nedenle kısmi tahsilatların bulunduğu günlerde iki raporun toplamları farklı olabilir.

Rapor tablosuna sağ tıklayıp **Raporu CSV kaydet** seçin. Dosya Türkçe Excel için UTF-8 BOM ve noktalı virgül ayırıcıyla yazılır.

## Yedekleme ve geri yükleme

Müdür hesabıyla **Sistem → Veri araçları → Veritabanı yedeği** üzerinden yeni bir `.db` dosyası oluşturun. Uygulama çalışırken SQLite'ın tutarlı yedekleme işlemi kullanılır. Önceden var olan dosyanın üzerine yedek alınmaz; yeni bir ad seçin.

Geri yüklemek için:

1. RestoPanel'i kapatın ve mevcut veritabanını önce uygulamadan yedeklediğinizden emin olun.
2. Dosyaları silmeden, boş bir geri yükleme klasörü oluşturun. Yedek dosyayı bu klasöre `restopanel.db` adıyla kopyalayın.
3. Uygulamayı `RestoPanel.exe --data-dir "C:\RestoPanel-Restore"` şeklinde, seçtiğiniz klasörü belirterek açın. Bu klasörde başka `restopanel.db` olmamalıdır.
4. Verileri ve sistem denetimini kontrol edin. Geri yüklenen çalışma alanını kullanmak için aynı `--data-dir` parametresiyle açmaya devam edin.

Normal veritabanı `%LOCALAPPDATA%\RestoPanel\data\restopanel.db`, demo veritabanı `%LOCALAPPDATA%\RestoPanel\demo\restopanel-demo.db` konumundadır. Hata günlükleri ilgili klasörün `logs` alt klasöründe tutulur. Yedekler kullanıcı bilgileri içerir; kişisel yedek klasörünüzde saklayın.

## Kısayol ve sorun giderme

- **F5:** verileri yeniler. Ekranlar ayrıca 30 saniyede bir yenilenir.
- Aynı çalışma alanı ikinci kez açılamaz. Farklı demo ve normal çalışma alanları ayrı kullanılabilir.
- Veri değişikliği uyarısı alırsanız ekranı yenileyip işlemi tekrar yapın.
- Başlatma hatasında veri klasörünün yazılabilir olduğunu ve paketin tamamının çıkarıldığını kontrol edin.
- Görseller yüksek DPI ayarında da okunabilir olacak şekilde hazırlanmıştır; dar ekranlarda sayfa kaydırma çubuklarını kullanın.
