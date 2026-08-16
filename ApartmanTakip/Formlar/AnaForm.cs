// ============================================================================
//  AnaForm.cs  —  Uygulamanın ana penceresi (kabuk)
// ============================================================================
//
//  Bu sınıf artık iş yapmıyor. Sadece bir KABUK (shell):
//  pencereyi açar, sekmeleri kurar, sayfaları içine yerleştirir ve
//  aralarındaki haberleşmeyi bağlar.
//
//      AnaForm (Form)
//        └── TabControl
//              ├── "Daireler"     → DairelerSayfasi
//              └── "Aylık Durum"  → AylikDurumSayfasi
//
//  Neden böyle?
//  Başlangıçta daire listesi doğrudan AnaForm'un içindeydi. İkinci ekran
//  eklenince o yapı iki sorun çıkarırdı:
//    1. Tek dosya 1500 satıra çıkardı, hiçbir şey bulunamazdı.
//    2. İki ekranın kontrolleri (butonlar, tablolar) aynı sınıfta karışırdı.
//
//  Şimdi her ekran kendi dosyasında, kendi kontrolleriyle yaşıyor.
//  AnaForm'un tek işi onları bir araya getirmek.
//
//  Buna "composition" (bileşim) denir: küçük parçaları birleştirerek büyük
//  yapı kurmak. Kalıtımla (inheritance) karıştırma — orada "bir şeyin türü
//  olursun", burada "bir şeyi içerirsin".
//
// ============================================================================

namespace ApartmanTakip.Formlar;

/// <summary>Sekmeleri barındıran ana uygulama penceresi.</summary>
public class AnaForm : Form
{
    private readonly TabControl _sekmeler = new();

    // Sayfaları alan olarak tutuyoruz ki birbirlerine haber verebilelim.
    private readonly DairelerSayfasi _dairelerSayfasi = new();
    private readonly AylikDurumSayfasi _aylikDurumSayfasi = new();

    public AnaForm()
    {
        // ---- Pencere ayarları ----
        Text = "Apartman Aidat Takip";
        Width = 1100;
        Height = 700;
        MinimumSize = new Size(940, 580);
        StartPosition = FormStartPosition.CenterScreen;

        // Yazı tipini burada, TEK YERDE tanımlıyoruz.
        // WinForms'ta bir kontrol, Font'u ayrıca ayarlanmadıysa
        // KAPSAYICISINDAN miras alır. Yani bu satır bütün sekmelere,
        // tablolara ve butonlara uygulanıyor.
        Font = new Font("Segoe UI", 10F);

        SekmeleriKur();
        SayfalariBagla();
    }

    /// <summary>Sekme denetimini oluşturur ve sayfaları yerleştirir.</summary>
    private void SekmeleriKur()
    {
        _sekmeler.Dock = DockStyle.Fill;

        // Sekme başlıklarını büyütüyoruz — baban rahat tıklasın.
        // SizeMode.Fixed olmadan ItemSize dikkate alınmaz; ikisi birlikte
        // ayarlanmak zorunda. (WinForms'un sık rastlanan tuhaflıklarından biri.)
        _sekmeler.SizeMode = TabSizeMode.Fixed;
        _sekmeler.ItemSize = new Size(190, 40);
        _sekmeler.Font = new Font("Segoe UI", 11F);
        _sekmeler.Padding = new Point(14, 6);

        // TabPage = tek bir sekme sayfası. İçine kontrol koyulan bir kap.
        var sayfaDaireler = new TabPage("Daireler");
        sayfaDaireler.Controls.Add(_dairelerSayfasi);

        var sayfaAylikDurum = new TabPage("Aylık Durum");
        sayfaAylikDurum.Controls.Add(_aylikDurumSayfasi);

        // Sekmeleri EKLEME SIRASI, ekranda görünme sırasıdır.
        _sekmeler.TabPages.Add(sayfaDaireler);
        _sekmeler.TabPages.Add(sayfaAylikDurum);

        Controls.Add(_sekmeler);
    }

    /// <summary>Sayfalar arasındaki haberleşmeyi kurar.</summary>
    private void SayfalariBagla()
    {
        // ------------------------------------------------------------------
        //  ★ SAYFALAR BİRBİRİNİ TANIMAMALI
        // ------------------------------------------------------------------
        //  DairelerSayfasi'nda bir daire eklenince, "Aylık Durum" listesi de
        //  değişmeli — yeni daire orada da görünmeli.
        //
        //  Kolay ama YANLIŞ çözüm: DairelerSayfasi'nın içinden doğrudan
        //  aylikDurumSayfasi.Yenile() çağırmak. O zaman iki sayfa birbirine
        //  yapışır: birini silmek diğerini derlenemez hâle getirir, birini
        //  test etmek için diğerini de kurman gerekir.
        //
        //  Doğru çözüm: DairelerSayfasi sadece "bir şey değişti" diye bağırır
        //  (DairelerDegisti olayı). Kimin dinlediğini bilmez. Dinleyiciyi
        //  burada, ikisini de tanıyan tek yerde bağlıyoruz.
        //
        //  Buna "gevşek bağlılık" (loose coupling) denir. Kabuk sınıfının
        //  var oluş sebeplerinden biri de budur.
        // ------------------------------------------------------------------
        _dairelerSayfasi.DairelerDegisti += (gonderen, olay) => _aylikDurumSayfasi.Yenile();

        // Kullanıcı "Aylık Durum" sekmesine her geçtiğinde listeyi tazele.
        // Neden gerekli? Diğer sekmede yapılan değişiklikler olayla zaten
        // bildiriliyor, ama sekme değiştirmek doğal bir "şimdi güncel hâlini
        // görmek istiyorum" anıdır. Ucuz bir işlem, garanti etmekte fayda var.
        _sekmeler.SelectedIndexChanged += (gonderen, olay) =>
        {
            if (_sekmeler.SelectedTab?.Controls.Contains(_aylikDurumSayfasi) == true)
                _aylikDurumSayfasi.Yenile();
        };
    }
}
