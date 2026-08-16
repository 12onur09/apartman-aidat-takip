// ============================================================================
//  DairelerSayfasi.cs  —  "Daireler" sekmesinin içeriği
// ============================================================================
//
//  BU DOSYADA ÖĞRENECEKLERİN
//   1) UserControl — yeniden kullanılabilir ekran parçası
//   2) OLAY (event) kavramı — "butona basılınca şunu çalıştır"
//   3) DataGridView'e veri bağlama (data binding)
//   4) Modal diyalog açma ve sonucunu okuma
//
//  ------------------------------------------------------------------------
//  USERCONTROL NEDİR? Neden Form değil?
//  ------------------------------------------------------------------------
//  Bu dosya başlangıçta "AnaForm" adıyla bir Form'du — yani başlık çubuğu
//  ve kapatma düğmesi olan bağımsız bir pencere. Uygulamaya ikinci bir ekran
//  ("Aylık Durum") eklenince yapıyı değiştirdik.
//
//  UserControl, kendi penceresi OLMAYAN bir kontrol grubudur. Tıpkı bir
//  Button veya TextBox gibi başka bir kabın içine yerleştirilir — ama
//  içinde istediğin kadar kontrol ve mantık barındırır.
//
//      Form (AnaForm)
//        └── TabControl
//              ├── Sekme "Daireler"     → DairelerSayfasi   (bu dosya)
//              └── Sekme "Aylık Durum"  → AylikDurumSayfasi
//
//  Neden ayrı pencereler yerine sekme?
//    • Baban için tek pencere daha az kafa karıştırıcı — pencereler
//      birbirinin arkasında kaybolmuyor.
//    • Her ekranın kodu kendi dosyasında kalıyor; AnaForm 1500 satırlık
//      bir canavara dönüşmüyor.
//
//  Form'dan UserControl'e geçerken değişenler: başlık (Text), boyut,
//  ekrandaki konum gibi PENCEREYE ait özellikler kaldırıldı. Geri kalan
//  her şey — kontroller, olaylar, veri yükleme — aynen korundu.
//
//  ------------------------------------------------------------------------
//  "TASARIMCI NEREDE?" — Form1.Designer.cs'e ne oldu?
//  ------------------------------------------------------------------------
//  Visual Studio'da butonu sürükleyip bıraktığında, tasarımcı senin için
//  arka planda "Form1.Designer.cs" adlı bir dosyaya kod yazar. O kod tam
//  olarak aşağıda göreceğin şeydir: new Button(), .Text = "...", .Location = ...
//
//  Yani sürükle-bırak sihir değil, KOD ÜRETİCİDİR. Biz o kodu kendimiz
//  yazıyoruz. Avantajı: her satırın ne işe yaradığını görüyorsun ve
//  Visual Studio olmadan da (VS Code'da) çalışabiliyorsun.
//
//  ------------------------------------------------------------------------
//  KALITIM (inheritance) — ": UserControl" ne demek?
//  ------------------------------------------------------------------------
//  "class DairelerSayfasi : UserControl" -> UserControl'den TÜREMİŞTİR.
//  C++'taki  class DairelerSayfasi : public UserControl  ile aynı.
//  UserControl'ün sahip olduğu her şey (boyutlandırma, alt kontrol
//  barındırma, olay altyapısı) otomatik bize geçer. Biz sadece farkı yazarız.
//
//  C#'ta TEK bir sınıftan kalıtım alınabilir (C++'taki çoklu kalıtım yok).
//  Bu bilinçli bir sadeleştirmedir — çoklu kalıtımın meşhur "elmas problemi"
//  dilin dışında bırakılmıştır.
// ============================================================================

using ApartmanTakip.Modeller;
using ApartmanTakip.Veri;

namespace ApartmanTakip.Formlar;

/// <summary>"Daireler" sekmesi: daire listesi ve yönetim butonları.</summary>
public class DairelerSayfasi : UserControl
{
    // ------------------------------------------------------------------
    //  ALANLAR (fields) — penceredeki kontrollerin referansları
    // ------------------------------------------------------------------
    //  Bunları sınıf seviyesinde tutuyoruz ki hem kurulum metodundan hem de
    //  olay metotlarından erişebilelim.
    //
    //  "readonly" -> bu değişkene BAŞKA bir nesne atanamaz.
    //     _tablo = new DataGridView();   // ✗ derleme hatası
    //     _tablo.Enabled = false;         // ✓ nesnenin içi değişebilir
    //  C++'taki  DataGridView* const _tablo;  gibi düşün: pointer sabit,
    //  gösterdiği nesne değil.
    //
    //  "new()" -> tip zaten solda yazılı olduğu için sağda tekrar yazmıyoruz.
    //  Uzun hâli:  new DataGridView()   Buna "target-typed new" denir.
    //
    //  Alan adlarının başındaki alt çizgi (_) bir C# geleneğidir:
    //  "bu bir sınıf alanı, metot içi yerel değişken değil" demektir.
    //  Derleyici için hiçbir anlamı yok, tamamen okunabilirlik içindir.
    // ------------------------------------------------------------------

    private readonly DataGridView _tablo = new();
    private readonly Label _ozet = new();
    private readonly CheckBox _pasifleriGoster = new();
    private readonly Button _btnYeni = new();
    private readonly Button _btnDuzenle = new();
    private readonly Button _btnPasifeAl = new();
    private readonly Button _btnYenile = new();

    /// <summary>Ekranda gösterilen daire listesinin bellekteki kopyası.</summary>
    private List<Daire> _daireler = new();

    // ------------------------------------------------------------------
    //  YAPICI METOT (constructor)
    // ------------------------------------------------------------------
    //  Sınıfla AYNI ADA sahip, dönüş tipi olmayan metot. Nesne
    //  oluşturulduğunda (new DairelerSayfasi()) otomatik çalışır.
    //  C++'taki constructor ile birebir aynı kavram.
    // ------------------------------------------------------------------
    public DairelerSayfasi()
    {
        // Sekmenin içini tamamen kaplasın.
        Dock = DockStyle.Fill;

        EkraniKur();
        OlaylariBagla();

        // "Load" olayı: kontrol ekranda görünmeden hemen önce tetiklenir.
        // Veriyi burada yüklüyoruz, yapıcı metotta değil. Neden?
        // Yapıcı çalışırken kontrol henüz tam kurulmamıştır; bir hata çıkarsa
        // kullanıcıya hata mesajı gösterecek pencere bile ortada olmaz.
        Load += (gonderen, olay) => Yenile();
    }

    // ------------------------------------------------------------------
    //  DIŞARIYA AÇILAN OLAY
    // ------------------------------------------------------------------
    //  Daire listesi değiştiğinde (ekleme/düzenleme/pasife alma) diğer
    //  sekmelerin de haberdar olması gerekir — çünkü "Aylık Durum"
    //  ekranındaki liste doğrudan dairelere bağlı.
    //
    //  Ama bu sınıf, AylikDurumSayfasi'nı TANIMAMALI. Tanısaydı iki sayfa
    //  birbirine yapışır; birini değiştirmek diğerini bozardı.
    //
    //  Çözüm: bu sınıf sadece "bir şey değişti" diye BAĞIRIR. Kimin
    //  dinlediğini bilmez. Dinleyiciyi AnaForm bağlar.
    //
    //  Buna "observer" (gözlemci) deseni denir ve olayların (event) var
    //  oluş sebebidir. C'de bir callback pointer'ı dışarıya açmakla
    //  aynı fikir — ama tip güvenli ve çok dinleyicili.
    // ------------------------------------------------------------------

    /// <summary>Daire listesinde değişiklik olduğunda tetiklenir.</summary>
    // "event" anahtar kelimesi, dışarıdan sadece += ve -= yapılabilmesini
    // sağlar. Olmasaydı başka bir sınıf  DairelerDegisti = null;  diyerek
    // bütün dinleyicileri silebilirdi.
    //
    // "EventHandler?" -> standart olay imzası, null olabilir (hiç dinleyici
    // eklenmemişse null'dır).
    public event EventHandler? DairelerDegisti;

    /// <summary>Değişiklik olayını tetikler (dinleyici varsa çağırır).</summary>
    // "?.Invoke(...)" -> hiç dinleyici yoksa DairelerDegisti null olur ve
    // düz çağrı NullReferenceException fırlatırdı. Soru işaretli çağrı
    // "null ise hiç çağırma" der. Olay tetiklemenin standart yazımıdır.
    private void DegisikligiBildir() => DairelerDegisti?.Invoke(this, EventArgs.Empty);

    // ==================================================================
    //  1) EKRANIN KURULMASI
    // ==================================================================

    /// <summary>Penceredeki tüm kontrolleri oluşturur ve yerleştirir.</summary>
    private void EkraniKur()
    {
        // Boyut, konum ve başlık artık burada ayarlanmıyor — onlar
        // PENCEREYE ait özellikler ve AnaForm'un sorumluluğunda.
        // Bu kontrol, konulduğu yerin boyutuna uyum sağlıyor.
        //
        // Yazı tipini de AnaForm belirliyor; kontroller onu miras alıyor.
        // Tek yerde tanımlanınca uygulama genelinde tutarlı oluyor.
        BackColor = Color.White;

        // ---- YERLEŞİM: TableLayoutPanel ----
        //
        //  Kontrolleri piksel piksel konumlandırmak (Location = new Point(12, 40))
        //  kırılgandır: pencere boyutu değişince veya kullanıcının ekran
        //  ölçeklemesi %125 olunca her şey birbirine girer.
        //
        //  TableLayoutPanel bir tablo gibi çalışır: satır ve sütun tanımlarsın,
        //  kontrolleri hücrelere koyarsın, boyutlandırmayı o halleder.
        //  HTML'deki <table> veya CSS Grid mantığı.
        //
        //  Burada 1 sütun, 3 satırlık bir tablo kuruyoruz:
        //      satır 0 -> filtre + özet        (içeriği kadar yer kaplasın)
        //      satır 1 -> daire tablosu        (KALAN TÜM ALANI kapsın)
        //      satır 2 -> butonlar             (içeriği kadar)
        //
        //  Not: Eskiden en üstte "Daireler" başlığı vardı. Sekme adı zaten
        //  "Daireler" yazdığı için kaldırıldı — aynı bilgiyi iki kez
        //  göstermek ekranı kalabalıklaştırıyordu.
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,               // kabın tamamını kapla
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14)            // kenarlardan boşluk bırak
        };
        // SizeType.AutoSize -> içeriği kadar yer kapla
        // SizeType.Percent  -> kalan alanın yüzdesi kadar kapla
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // ---- Satır 0: filtre ve özet ----
        // FlowLayoutPanel -> içindeki kontrolleri soldan sağa dizer.
        // Elle koordinat hesaplamak yerine "yan yana diz" demenin yolu.
        var ustSerit = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 8)
        };

        _pasifleriGoster.Text = "Pasif daireleri de göster";
        _pasifleriGoster.AutoSize = true;
        _pasifleriGoster.Margin = new Padding(0, 6, 24, 6);

        _ozet.AutoSize = true;
        _ozet.ForeColor = Color.DimGray;
        _ozet.Margin = new Padding(0, 8, 0, 6);

        ustSerit.Controls.Add(_pasifleriGoster);
        ustSerit.Controls.Add(_ozet);

        // ---- Satır 1: daire tablosu ----
        TabloyuKur();

        // ---- Satır 2: butonlar ----
        var butonSeridi = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 12, 0, 0)
        };

        // Butonları tek tek elle kurmak yerine yardımcı metot kullanıyoruz.
        // Aynı 5 satırı 4 kez yazmanın anlamı yok — birini değiştirmen
        // gerekse dördünü de değiştirmen gerekirdi.
        ButonuKur(_btnYeni,     "+  Yeni Daire");
        ButonuKur(_btnDuzenle,  "Düzenle");
        ButonuKur(_btnPasifeAl, "Pasife Al");
        ButonuKur(_btnYenile,   "Yenile");

        // Ana eylemi görsel olarak öne çıkarıyoruz. Baban ekrana baktığında
        // "hangi butona basacağım?" diye düşünmesin.
        _btnYeni.BackColor = Color.FromArgb(0, 120, 215);   // Windows mavisi
        _btnYeni.ForeColor = Color.White;
        _btnYeni.FlatStyle = FlatStyle.Flat;
        _btnYeni.FlatAppearance.BorderSize = 0;

        butonSeridi.Controls.Add(_btnYeni);
        butonSeridi.Controls.Add(_btnDuzenle);
        butonSeridi.Controls.Add(_btnPasifeAl);
        butonSeridi.Controls.Add(_btnYenile);

        // ---- Hücrelere yerleştir ----
        // Add(kontrol, sütun, satır) -> sütun ve satır 0'dan başlar.
        duzen.Controls.Add(ustSerit,     0, 0);
        duzen.Controls.Add(_tablo,       0, 1);
        duzen.Controls.Add(butonSeridi,  0, 2);

        Controls.Add(duzen);
    }

    /// <summary>Tek bir butona ortak görünüm ayarlarını uygular.</summary>
    // Bu metot bir "kod tekrarını önleme" örneği. Yarın butonların
    // yüksekliğini değiştirmek istersen tek satır düzenlersin.
    private static void ButonuKur(Button buton, string yazi)
    {
        buton.Text = yazi;
        buton.AutoSize = false;
        buton.Width = 150;
        buton.Height = 46;                       // baban rahat bassın diye büyük
        buton.Font = new Font("Segoe UI", 10.5F);
        buton.Margin = new Padding(0, 0, 10, 0); // butonlar arası boşluk
        buton.Cursor = Cursors.Hand;
    }

    /// <summary>Daire tablosunun sütunlarını ve görünümünü ayarlar.</summary>
    private void TabloyuKur()
    {
        _tablo.Dock = DockStyle.Fill;

        // ---- Davranış ayarları ----
        _tablo.ReadOnly = true;              // hücreler doğrudan düzenlenemez
        _tablo.AllowUserToAddRows = false;   // en alttaki boş "yeni kayıt" satırını kaldır
        _tablo.AllowUserToDeleteRows = false;
        _tablo.RowHeadersVisible = false;    // soldaki dar gri sütunu gizle
        _tablo.MultiSelect = false;          // aynı anda tek satır seçilsin
        _tablo.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _tablo.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _tablo.BorderStyle = BorderStyle.None;
        _tablo.BackgroundColor = Color.White;

        // Satırları rahat okunsun diye yükselttik.
        _tablo.RowTemplate.Height = 34;
        _tablo.ColumnHeadersHeight = 40;
        _tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
        _tablo.EnableHeadersVisualStyles = false;
        _tablo.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _tablo.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);

        // Satırları dönüşümlü renklendir — göz kaymasın diye.
        _tablo.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 249, 249);

        // Hücreye sığmayan metnin tamamını fare üzerine gelince baloncukta
        // göster. Tek satırla, uzun açıklamaların okunabilmesini sağlıyor.
        _tablo.ShowCellToolTips = true;

        // ------------------------------------------------------------------
        //  ★ VERİ BAĞLAMA (data binding)
        // ------------------------------------------------------------------
        //  AutoGenerateColumns = false demek: "sütunları sen uydurma, ben
        //  tanımlayacağım." Açık bıraksaydık DataGridView, Daire sınıfındaki
        //  HER property için bir sütun üretirdi — Id, Etiket, GorunenAd dahil.
        //  Hem çirkin olurdu hem de sütun başlıkları İngilizce property
        //  adları olurdu.
        //
        //  Her sütunun "DataPropertyName" alanı, Daire sınıfındaki property
        //  adıyla EŞLEŞMELİDİR. DataGridView listeyi gezip her nesneden o
        //  property'yi okur. Yazım hatası yaparsan sütun boş görünür ama
        //  program hata VERMEZ — sessizce boş kalır. Dikkat etmen gereken bir nokta.
        // ------------------------------------------------------------------
        _tablo.AutoGenerateColumns = false;

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "DaireNo",
            HeaderText = "Daire",
            DataPropertyName = nameof(Daire.DaireNo),
            FillWeight = 60
        });
        // nameof(Daire.DaireNo) -> derleme anında "DaireNo" metnine dönüşür.
        // Neden düz "DaireNo" yazmıyoruz? Çünkü yarın property'nin adını
        // değiştirirsen (yeniden adlandırma yaparsan) nameof ile yazılmış
        // yerler DERLEME HATASI verir ve seni uyarır. Düz metin yazsaydın
        // sessizce bozulurdu. Bedava güvenlik.

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "KatNo",
            HeaderText = "Kat",
            DataPropertyName = nameof(Daire.KatNo),
            FillWeight = 45,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter
            }
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "SahipAdi",
            HeaderText = "Ev Sahibi",
            DataPropertyName = nameof(Daire.SahipAdi),
            // FillWeight, sütunların kalan genişliği hangi oranda
            // paylaşacağını belirler. Piksel değil, ORAN. "Oturan" sütunu
            // kaldırıldığı için onun payını buraya ekledik; isim en uzun
            // metin olduğu için en geniş sütun olması doğru.
            FillWeight = 200
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Telefon",
            HeaderText = "Telefon",
            DataPropertyName = nameof(Daire.Telefon),
            FillWeight = 100
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "AylikAidat",
            HeaderText = "Aylık Aidat",
            DataPropertyName = nameof(Daire.AylikAidat),
            FillWeight = 90,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                // "N2" -> binlik ayıracı koy, 2 ondalık göster.
                // Windows Türkçe olduğu için sonuç: 1.250,00
                // (binlik nokta, ondalık virgül — Türkiye biçimi)
                Format = "N2",
                Alignment = DataGridViewContentAlignment.MiddleRight
            }
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Aciklama",
            HeaderText = "Açıklama",
            DataPropertyName = nameof(Daire.Aciklama),
            FillWeight = 150,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                ForeColor = Color.DimGray
            }
        });
        // Not alanı uzun olabilir; hücreye sığmayan kısım "..." ile kesilir.
        // Kullanıcı fareyi üzerine getirince tamamını görebilsin diye
        // aşağıda (OlaylariBagla içinde) araç ipucu (tooltip) ayarlıyoruz.

        _tablo.Columns.Add(new DataGridViewCheckBoxColumn
        {
            Name = "Aktif",
            HeaderText = "Aktif",
            DataPropertyName = nameof(Daire.Aktif),
            FillWeight = 50
        });
    }

    // ==================================================================
    //  2) OLAYLARIN BAĞLANMASI
    // ==================================================================

    /// <summary>Kontrollerin olaylarını ilgili metotlara bağlar.</summary>
    private void OlaylariBagla()
    {
        // ------------------------------------------------------------------
        //  ★ OLAY (event) VE "+=" OPERATÖRÜ
        // ------------------------------------------------------------------
        //  _btnYeni.Click += YeniDaire;
        //
        //  Buradaki "+=" toplama DEĞİL. "Bu olay gerçekleştiğinde çağrılacak
        //  metotlar listesine şunu da EKLE" demek.
        //
        //  C KÖPRÜSÜ: bu bir fonksiyon işaretçisi (function pointer) kaydıdır.
        //  C'de şöyle yazardın:
        //
        //      void (*tiklamaIsleyici)(void*, Event*);
        //      buton->onClick = butonaTiklandi;      // fonksiyonun ADRESİNİ ver
        //
        //  C#'ta da tam olarak bu oluyor: YeniDaire metodunun adresi butonun
        //  olay listesine ekleniyor. Farklar:
        //    • Birden fazla metot ekleyebilirsin, hepsi sırayla çağrılır.
        //      (C'de tek pointer tutardın, ikincisi birinciyi ezerdi.)
        //    • İmza uyuşmazsa DERLEME HATASI alırsın. C'de yanlış imzalı
        //      bir fonksiyon pointer'ı cast'leyip çağırırsan stack bozulurdu.
        //    • "-=" ile listeden çıkarabilirsin.
        //
        //  Bu yapıya C#'ta "delegate" denir — tip güvenli fonksiyon işaretçisi.
        //
        //  DİKKAT: metot adının sonuna parantez KOYMUYORUZ.
        //      += YeniDaire     ✓ "bu metodu kaydet"
        //      += YeniDaire()   ✗ "bu metodu ŞİMDİ çağır, sonucunu kaydet"
        //  C'de fonksiyon adının parantezsiz kullanımının adresi vermesiyle
        //  aynı mantık.
        // ------------------------------------------------------------------

        _btnYeni.Click     += YeniDaire;
        _btnDuzenle.Click  += SeciliDaireyiDuzenle;
        _btnPasifeAl.Click += SeciliDaireyiPasifeAl;
        _btnYenile.Click   += (gonderen, olay) => Yenile();

        // Yukarıdaki son satırdaki  (gonderen, olay) => Yenile()  yapısına
        // "lambda ifadesi" denir: adı olmayan, yerinde tanımlanan minik metot.
        // Yenile() metodunun imzası olay imzasına uymadığı için (parametresi
        // yok) araya bu köprüyü koyduk. Tek satırlık işler için ayrı bir metot
        // yazmaktan daha okunaklı.

        // Onay kutusu değiştiğinde listeyi yeniden yükle.
        _pasifleriGoster.CheckedChanged += (gonderen, olay) => Yenile();

        // Satıra çift tıklayınca düzenleme açılsın — Windows'ta beklenen davranış.
        _tablo.CellDoubleClick += (gonderen, olay) =>
        {
            // olay.RowIndex >= 0 kontrolü şart: kullanıcı SÜTUN BAŞLIĞINA
            // çift tıklarsa RowIndex -1 gelir. Bu kontrolü koymazsan
            // program orada çöker. WinForms'ta klasik bir hatadır.
            if (olay.RowIndex >= 0) SeciliDaireyiDuzenle(gonderen, olay);
        };
    }

    // ==================================================================
    //  3) VERİ YÜKLEME
    // ==================================================================

    /// <summary>Daireleri veritabanından okur ve tabloya basar.</summary>
    // "public" -> AnaForm bu metodu dışarıdan çağırabilsin diye.
    // Diğer sekmede bir değişiklik olduğunda burayı tazelemek gerekiyor.
    public void Yenile()
    {
        try
        {
            // Onay kutusu işaretliyse pasifler de gelsin.
            // "sadeceAktif" parametresi, onay kutusunun TERSİ olmalı:
            //   kutu işaretli   -> hepsini göster -> sadeceAktif = false
            //   kutu işaretsiz  -> sadece aktif   -> sadeceAktif = true
            _daireler = DaireDeposu.Listele(sadeceAktif: !_pasifleriGoster.Checked);
            // Parametreyi "sadeceAktif:" diye adıyla yazdık. Buna "named
            // argument" denir. Zorunlu değil ama Listele(!_pasifleriGoster.Checked)
            // yazsaydık okuyan kişi o true/false'ın ne anlama geldiğini
            // anlamak için metodun tanımına gitmek zorunda kalırdı.

            // ---- Tabloya bağla ----
            // Önce null'a çekiyoruz. Neden? DataGridView aynı referansı
            // tekrar alırsa "değişmedi" sanıp ekranı yenilemeyebilir.
            // null'a çekip yeniden atamak yenilemeyi garantiler.
            _tablo.DataSource = null;
            _tablo.DataSource = _daireler;

            OzetiGuncelle();
            ButonDurumlariniGuncelle();
        }
        catch (Exception hata)
        {
            HataGoster("Daire listesi yüklenemedi.", hata);
        }
    }

    /// <summary>Alt satırdaki "3 daire · toplam 2.250,00 TL" özetini günceller.</summary>
    private void OzetiGuncelle()
    {
        // ------------------------------------------------------------------
        //  ★ LINQ — koleksiyonlar üzerinde SQL benzeri sorgular
        // ------------------------------------------------------------------
        //  .Count(...)  ve  .Sum(...)  metotları LINQ'tan gelir.
        //  Mantığı SQL ile birebir aynı, sadece veritabanında değil
        //  BELLEKTEKİ listede çalışır:
        //
        //      SELECT COUNT(*) FROM Daireler WHERE Aktif = 1
        //      _daireler.Count(d => d.Aktif)
        //
        //      SELECT SUM(AylikAidat) FROM Daireler WHERE Aktif = 1
        //      _daireler.Where(d => d.Aktif).Sum(d => d.AylikAidat)
        //
        //  "d => d.Aktif" bir lambda: "her elemana d de, d.Aktif'ini döndür".
        //  C'de bunu yazmak için döngü kurup sayaç tutman gerekirdi.
        // ------------------------------------------------------------------
        int aktifSayi = _daireler.Count(d => d.Aktif);
        decimal aylikToplam = _daireler.Where(d => d.Aktif).Sum(d => d.AylikAidat);

        _ozet.Text = _daireler.Count == 0
            ? "Henüz daire eklenmemiş."
            : $"{aktifSayi} aktif daire  ·  aylık toplam beklenen aidat: {aylikToplam:N2} TL";
        // {aylikToplam:N2} -> iki nokta üst üsteden sonrası biçim belirteci.
        // "N2" = binlik ayıraçlı, 2 ondalıklı. Sonuç: 2.250,00
    }

    /// <summary>Seçili satır yoksa düzenle/pasife al butonlarını devre dışı bırakır.</summary>
    // Kullanılamayacak bir butonu soluk göstermek, kullanıcının basıp
    // hata mesajı almasından iyidir. Baban için özellikle önemli:
    // ekranda ne yapabileceği bir bakışta belli olsun.
    private void ButonDurumlariniGuncelle()
    {
        bool secimVar = SeciliDaire() is not null;
        _btnDuzenle.Enabled = secimVar;
        _btnPasifeAl.Enabled = secimVar;
        // "is not null" -> "!= null" ile aynı şey, ama daha okunaklı kabul edilir.
    }

    /// <summary>Tabloda seçili olan daireyi döndürür; seçim yoksa null.</summary>
    private Daire? SeciliDaire()
    {
        // CurrentRow -> o an imlecin bulunduğu satır. Hiç satır yoksa null.
        // DataBoundItem -> o satırın bağlı olduğu KAYNAK NESNE, yani bizim
        // listemizdeki Daire örneği. Hücrelerden metin okuyup geri
        // ayrıştırmaya gerek yok — nesnenin kendisine erişiyoruz.
        //
        // "as Daire" -> güvenli dönüştürme: tip uymazsa hata fırlatmaz, null verir.
        // Doğrudan (Daire) yazsaydık uymayan tipte InvalidCastException alırdık.
        return _tablo.CurrentRow?.DataBoundItem as Daire;
        // "?." -> null-conditional operatör: CurrentRow null ise
        // DataBoundItem'a hiç bakma, doğrudan null döndür.
        // Bu olmasaydı  if (CurrentRow != null)  diye ayrı satır yazmak gerekirdi.
    }

    // ==================================================================
    //  4) OLAY İŞLEYİCİLER (butonlara basılınca çalışan metotlar)
    // ==================================================================
    //
    //  Hepsinin imzası aynı:  void MetotAdi(object? gonderen, EventArgs olay)
    //  Bu imza .NET'in olay standardıdır ve zorunludur:
    //    gonderen -> olayı tetikleyen kontrol (hangi butona basıldı)
    //    olay     -> olayla ilgili ek bilgi (fare koordinatı, tuş kodu vb.)
    //
    //  Biz bu iki parametreyi kullanmıyoruz ama imzada bulunmak ZORUNDALAR,
    //  yoksa olaya bağlanamazlar.
    // ==================================================================

    /// <summary>"Yeni Daire" butonu.</summary>
    private void YeniDaire(object? gonderen, EventArgs olay)
    {
        // Boş bir Daire nesnesi oluşturup diyaloğa veriyoruz.
        var yeni = new Daire();

        // ------------------------------------------------------------------
        //  ★ MODAL DİYALOG — ShowDialog()
        // ------------------------------------------------------------------
        //  ShowDialog() pencereyi açar ve KAPANANA KADAR BEKLER. Bu satırın
        //  altındaki kod, kullanıcı diyaloğu kapatmadan çalışmaz. Bu arada
        //  ana pencere tıklanamaz olur — buna "modal" denir.
        //
        //  Show() ise pencereyi açar ve hemen devam eder (modeless).
        //  Veri girişi diyaloglarında neredeyse her zaman ShowDialog istenir:
        //  kullanıcı iki tane "yeni daire" penceresi açıp karıştırmasın.
        //
        //  Dönüş değeri kullanıcının nasıl kapattığını söyler:
        //  OK (Kaydet'e bastı) veya Cancel (İptal / çarpı).
        //
        //  using ile sarıyoruz çünkü Form bir "disposable" kaynaktır —
        //  pencere tutamacı (window handle) tutar. Kapanınca bırakılmalı.
        // ------------------------------------------------------------------
        using var diyalog = new DaireDuzenleFormu(yeni, yeniKayit: true);

        if (diyalog.ShowDialog(this) != DialogResult.OK)
            return;   // kullanıcı iptal etti, hiçbir şey yapma

        try
        {
            DaireDeposu.Ekle(yeni);
            Yenile();
            DegisikligiBildir();   // "Aylık Durum" sekmesi de tazelensin
        }
        catch (Exception hata)
        {
            HataGoster("Daire eklenemedi.", hata);
        }
    }

    /// <summary>"Düzenle" butonu ve satıra çift tıklama.</summary>
    private void SeciliDaireyiDuzenle(object? gonderen, EventArgs olay)
    {
        var secili = SeciliDaire();
        if (secili is null) return;

        // ------------------------------------------------------------------
        //  Neden KOPYA üzerinde çalışıyoruz?
        //  Daire bir "class" olduğu için diyaloğa verdiğimizde referans
        //  gider — diyalog nesneyi değiştirirse listedeki nesne de anında
        //  değişir. Kullanıcı "İptal"e bassa bile ekrandaki liste değişmiş
        //  olurdu (veritabanı değişmez ama ekran yalan söyler).
        //
        //  Bu yüzden bir kopya çıkarıp onu düzenletiyoruz. Kullanıcı
        //  onaylarsa kopyayı kaydediyoruz. İptal ederse kopya çöpe gidiyor,
        //  aslına hiç dokunulmuyor.
        //
        //  C'de struct kullansaydın bu sorun olmazdı çünkü kopyalanarak
        //  geçerdi. C#'ta class kullandığın an bunu düşünmen gerekiyor.
        // ------------------------------------------------------------------
        var kopya = new Daire
        {
            Id         = secili.Id,
            DaireNo    = secili.DaireNo,
            KatNo      = secili.KatNo,
            SahipAdi   = secili.SahipAdi,
            Telefon    = secili.Telefon,
            AylikAidat = secili.AylikAidat,
            Aktif      = secili.Aktif
        };

        using var diyalog = new DaireDuzenleFormu(kopya, yeniKayit: false);

        if (diyalog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            DaireDeposu.Guncelle(kopya);
            Yenile();
            DegisikligiBildir();
        }
        catch (Exception hata)
        {
            HataGoster("Daire güncellenemedi.", hata);
        }
    }

    /// <summary>"Pasife Al" butonu.</summary>
    private void SeciliDaireyiPasifeAl(object? gonderen, EventArgs olay)
    {
        var secili = SeciliDaire();
        if (secili is null) return;

        if (!secili.Aktif)
        {
            MessageBox.Show(this,
                $"Daire {secili.DaireNo} zaten pasif durumda.",
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // ------------------------------------------------------------------
        //  GERİ ALINAMAYAN İŞLEMLERDE ONAY SOR
        //  Bu işlem aslında geri alınabilir (tekrar aktif yapılabilir) ama
        //  daireyi listeden kaybetmek kullanıcıyı paniğe sokabilir. Onay
        //  sormak ucuz, yanlış tıklamayı geri almak pahalı.
        //
        //  DefaultButton = Button2 -> imleç varsayılan olarak "Hayır"da
        //  dursun. Kullanıcı düşünmeden Enter'a basarsa güvenli olan seçilsin.
        //  Bu küçük ayrıntı, yaşlı bir kullanıcı için gerçekten önemli.
        // ------------------------------------------------------------------
        var cevap = MessageBox.Show(this,
            $"Daire {secili.DaireNo} pasife alınacak.\n\n" +
            "Daire listeden kalkacak ama geçmiş ödeme ve borç kayıtları " +
            "silinmeyecek. İstediğin zaman geri aktif yapabilirsin.\n\n" +
            "Devam edilsin mi?",
            "Pasife Al",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (cevap != DialogResult.Yes) return;

        try
        {
            DaireDeposu.PasifeAl(secili.Id);
            Yenile();
            DegisikligiBildir();
        }
        catch (Exception hata)
        {
            HataGoster("Daire pasife alınamadı.", hata);
        }
    }

    // ==================================================================
    //  5) YARDIMCI
    // ==================================================================

    /// <summary>Hata mesajını kullanıcıya anlaşılır biçimde gösterir.</summary>
    // Tüm catch bloklarından buraya geliyoruz. Tek yerde topladık ki
    // hata gösterme biçimini değiştirmek istersek (örneğin bir log
    // dosyasına da yazmak) tek metot düzenlensin.
    private void HataGoster(string baslik, Exception hata)
    {
        MessageBox.Show(this,
            $"{baslik}\n\nTeknik ayrıntı:\n{hata.Message}",
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
