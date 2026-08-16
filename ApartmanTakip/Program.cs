// ============================================================================
//  Program.cs  —  Uygulamanın giriş noktası
// ============================================================================
//
//  C'deki  int main(void)  ile aynı rol: işletim sistemi programı başlatınca
//  ilk çalışan kod burasıdır.
//
// ============================================================================

using ApartmanTakip.Formlar;
using ApartmanTakip.Veri;

namespace ApartmanTakip;

// "static class" -> nesne üretilemez, sadece içindeki metotlar çağrılır.
// Giriş noktası için doğru seçim: Program diye bir nesne oluşturmanın anlamı yok.
static class Program
{
    /// <summary>Uygulama başlarken ilk çalışan metot.</summary>
    //
    //  [STAThread] nedir?
    //  Köşeli parantez içindeki bu yapıya "attribute" (öznitelik) denir.
    //  Kodun kendisini değiştirmez; derleyiciye veya çalışma zamanına
    //  "bu eleman hakkında şu ek bilgiyi de yaz" der. C'de karşılığı yok;
    //  en yakını __attribute__((...)) veya #pragma gibi derleyici direktifleri.
    //
    //  STA = Single-Threaded Apartment. Windows'un pencere sistemi (ve
    //  sürükle-bırak, pano, dosya seçme diyalogları gibi COM tabanlı
    //  bileşenler) arayüzün TEK BİR iş parçacığından yönetilmesini şart koşar.
    //  Bu attribute olmadan program açılır ama dosya seçme penceresi gibi
    //  şeyler beklenmedik şekilde çöker. WinForms'ta her zaman yazılır.
    [STAThread]
    static void Main()
    {
        // Yazı tipi, DPI ölçekleme gibi uygulama genelindeki ayarları kurar.
        // Herhangi bir pencere açılmadan ÖNCE çağrılmalıdır.
        ApplicationConfiguration.Initialize();

        // ------------------------------------------------------------------
        //  VERİTABANINI HAZIRLA
        // ------------------------------------------------------------------
        //  Tablolar yoksa oluşturulur. Bu iş pencere açılmadan önce bitmeli:
        //  form açılır açılmaz veri okumaya çalışacak, tablolar hazır olmalı.
        //
        //  try / catch nedir?
        //  C'de bir fonksiyon hata durumunda -1 veya NULL döndürür, sen de
        //  her çağrıdan sonra kontrol edersin. Kontrol etmeyi unutursan hata
        //  sessizce yutulur ve program yanlış çalışmaya devam eder.
        //
        //  C#'ta hatalar "exception" (istisna) olarak FIRLATILIR. Yakalamazsan
        //  program durur. Yani unutamazsın — varsayılan davranış "görmezden
        //  gel" değil, "dur ve bildir"dir.
        //
        //      try   { riskli işi yap }
        //      catch { hata olursa burası çalışır }
        //
        //  Hata fırlandığı anda try bloğunun geri kalanı ATLANIR, doğrudan
        //  catch'e geçilir. C'deki  goto hata_etiketi;  kalıbının yapılandırılmış hâli.
        // ------------------------------------------------------------------
        try
        {
            Veritabani.Hazirla();
        }
        catch (Exception hata)
        {
            // Buraya düşmemiz için gerçekten kötü bir şey olması lazım:
            // disk dolu, Belgeler klasörü yazma korumalı, dosya bozulmuş...
            // Bu durumda uygulamayı açmanın anlamı yok, kullanıcıya söyleyip çıkıyoruz.
            MessageBox.Show(
                $"Veritabanı açılamadı.\n\n" +
                $"Dosya konumu:\n{Veritabani.DosyaYolu}\n\n" +
                $"Hata mesajı:\n{hata.Message}",
                "Apartman Aidat Takip",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            // "return" ile Main'den çıkıyoruz -> uygulama hiç açılmadan kapanır.
            return;
        }

        // ------------------------------------------------------------------
        //  ANA PENCEREYİ AÇ VE MESAJ DÖNGÜSÜNÜ BAŞLAT
        // ------------------------------------------------------------------
        //  Application.Run() bir "mesaj döngüsü" (message loop) başlatır.
        //  Bu metot, pencere kapanana kadar GERİ DÖNMEZ.
        //
        //  WinAPI ile C'de pencere yazdıysan bunu bilirsin:
        //
        //      while (GetMessage(&msg, NULL, 0, 0)) {
        //          TranslateMessage(&msg);
        //          DispatchMessage(&msg);
        //      }
        //
        //  Application.Run tam olarak bu döngüdür. Windows'tan gelen olayları
        //  (fare tıklaması, tuş basımı, yeniden çizim isteği) sırayla alır ve
        //  ilgili kontrole yönlendirir. Sen sadece "bu butona basılınca şunu
        //  yap" dersin, döngüyü .NET yönetir.
        //
        //  Bu yüzden WinForms kodu "olay güdümlü" (event-driven) yazılır:
        //  yukarıdan aşağı akan bir program değil, olaylara cevap veren
        //  metotlar bütünüdür.
        // ------------------------------------------------------------------
        Application.Run(new AnaForm());
    }
}
