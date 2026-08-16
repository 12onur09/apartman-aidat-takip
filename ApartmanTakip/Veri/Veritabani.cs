// ============================================================================
//  Veritabani.cs  —  SQLite bağlantısı ve tablo şeması
// ============================================================================
//
//  BU DOSYA NE YAPAR?
//   1) Veritabanı dosyasının nerede duracağına karar verir.
//   2) İstenildiğinde açık bir bağlantı (connection) üretir.
//   3) Uygulama ilk açıldığında tabloları oluşturur.
//
//  MSSQL'DEN GELİYORSAN — SQLite'a hoş geldin, farklar şunlar:
//
//  | Konu           | MSSQL                        | SQLite                      |
//  |----------------|------------------------------|-----------------------------|
//  | Nerede çalışır | Ayrı bir Windows servisi     | Yok. Sadece bir .db dosyası |
//  | Bağlantı       | Sunucu adı + kimlik doğrulama| Dosya yolu                  |
//  | Otomatik ID    | IDENTITY(1,1)                | INTEGER PRIMARY KEY AUTOINCREMENT |
//  | Son eklenen ID | SCOPE_IDENTITY()             | last_insert_rowid()         |
//  | Tarih tipi     | DATETIME / DATE              | YOK — TEXT olarak saklanır  |
//  | Para tipi      | DECIMAL(18,2)                | YOK — REAL olarak saklanır  |
//  | Boolean        | BIT                          | YOK — INTEGER 0/1           |
//  | İlk N satır    | SELECT TOP 10 ...            | SELECT ... LIMIT 10         |
//  | Metin birleştir| a + b  veya CONCAT(a,b)      | a || b                      |
//  | Foreign key    | Hep açık                     | Her bağlantıda AÇMAN GEREKİR|
//
//  Geri kalan her şey (SELECT, INSERT, UPDATE, DELETE, JOIN, GROUP BY,
//  HAVING, ORDER BY, alt sorgular, CTE / WITH) neredeyse birebir aynı.
//  Yani SQL bilgin doğrudan işe yarayacak.
//
// ============================================================================
//
//  ★★★ PARA BİRİMİ — BU BÖLÜMÜ MUTLAKA OKU ★★★
//
//  C#'ta ondalıklı sayı için üç tip var: float, double, decimal.
//  Para için MUTLAKA "decimal" kullanılır. Sebebi şu:
//
//  float ve double, C/C++'taki ile aynı IEEE-754 ikili (binary) kayan nokta
//  tipleridir. İkili tabanda 0.1 sayısı TAM olarak yazılamaz — tıpkı onluk
//  tabanda 1/3'ü 0.3333... diye sonsuza kadar yazamadığın gibi. Sonuç:
//
//      double a = 0.1 + 0.2;
//      // a artık 0.30000000000000004  --> a == 0.3 kontrolü FALSE döner!
//
//  Bunu C'de de yaşamışsındır. Aidat gibi paralarda bu kabul edilemez:
//  20 daireden 750.10 TL toplarsın, ekranda 15002.00 yerine 15001.99 yazar
//  ve baban sana "hesap tutmuyor" der.
//
//  "decimal" ise ONLUK tabanda çalışır (128 bit, 28-29 anlamlı basamak).
//  0.1'i tam olarak saklar. Para, faiz, vergi hesabı için doğru tip budur.
//  Karşılığında double'dan yavaştır — ama biz milyonlarca işlem yapmıyoruz,
//  20 daireyle uğraşıyoruz. Doğruluk, hızdan çok daha değerli.
//
//  C# tarafında decimal yazarken sonuna "m" ekleriz:  decimal x = 750.50m;
//  ("m" = money). Eklemezsen derleyici sayıyı double sanar ve hata verir.
//
//  PEKİ SQLITE TARAFI?
//  SQLite'ta DECIMAL sütun tipi yok. Elimizde iki seçenek vardı:
//    (a) REAL olarak sakla  -> SQL'de SUM()/AVG() doğrudan çalışır.
//    (b) TEXT olarak sakla  -> tam hassasiyet, ama SUM() metin üzerinde
//                              çalışmaz; her toplamı C# tarafına çekip
//                              elle hesaplaman gerekir.
//
//  (a)'yı seçtik. Neden güvenli? REAL'in hassasiyeti ~15-17 anlamlı basamak.
//  Apartman aidatı en fazla altı haneli (750000.00 gibi) — yani hata payı
//  0.0000001 TL mertebesinde. Ekrana yazdırırken 2 haneye yuvarlıyoruz,
//  görünür hiçbir sapma olmuyor.
//
//  TEK KURAL: para karşılaştırırken ASLA  ==  kullanma.
//      if (borc == 0)                 // YANLIŞ — 0.0000001 kalabilir
//      if (Math.Abs(borc) < 0.01m)    // DOĞRU  — "1 kuruştan az" demek
//  Bu kural C'de float karşılaştırırken uyguladığın epsilon kuralının aynısı.
//
// ============================================================================

// "using" satırları = C/C++'taki #include'un karşılığı. Ama önemli bir fark var:
// #include dosyanın metnini olduğu gibi kopyalar (preprocessor işi).
// C#'taki using ise hiçbir şey kopyalamaz; sadece "bu isim alanındaki
// sınıfları tam adını yazmadan kullanabilirim" der. Yani using olmadan da
// Microsoft.Data.Sqlite.SqliteConnection diye tam adıyla yazabilirsin —
// using sadece yazım kolaylığı sağlar, derlenen çıktıyı değiştirmez.
using Microsoft.Data.Sqlite;

namespace ApartmanTakip.Veri;

/// <summary>
/// Veritabanı dosyasını yönetir: yolunu belirler, bağlantı açar, şemayı kurar.
/// </summary>
// "static class" = bu sınıftan nesne ÜRETİLEMEZ (new Veritabani() yazamazsın).
// Sadece  Veritabani.BaglantiAc()  gibi doğrudan sınıf üzerinden çağrılır.
// C'deki "bir .c dosyasındaki global fonksiyonlar topluluğu" gibi düşün.
// Durum (state) tutmayan yardımcı fonksiyonlar için ideal.
public static class Veritabani
{
    // ------------------------------------------------------------------
    //  1) VERİTABANI DOSYASI NEREDE DURACAK?
    // ------------------------------------------------------------------
    //
    //  Üç seçenek vardı:
    //    (a) .exe'nin yanında  -> Program Files'a kurulursa yazma izni yok, patlar.
    //    (b) %APPDATA%         -> güvenli ama baban o klasörü asla bulamaz.
    //    (c) Belgelerim        -> hem her zaman yazılabilir, hem baban bulabilir.
    //
    //  (c)'yi seçtik. Yedek alması da kolay olacak: "Belgeler\ApartmanTakip"
    //  klasörünü USB'ye kopyala, bitti. Tek dosya olmasının güzelliği bu.
    // ------------------------------------------------------------------

    /// <summary>Veritabanı dosyasının bulunduğu klasör. Örn: C:\Users\...\Belgeler\ApartmanTakip</summary>
    // "=>" ile tanımlanmış property: her erişimde yeniden hesaplanır.
    // Path.Combine kullanıyoruz, elle "klasor + "\\" + dosya" yazmıyoruz.
    // Sebebi: Path.Combine ayıraçları (\ veya /) işletim sistemine göre doğru
    // koyar ve çift ayıraç gibi hataları önler. Elle string birleştirmek
    // klasik bir hata kaynağıdır.
    public static string Klasor => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "ApartmanTakip");

    /// <summary>Veritabanı dosyasının tam yolu.</summary>
    public static string DosyaYolu => Path.Combine(Klasor, "aidat.db");

    // ------------------------------------------------------------------
    //  DAİRE SIRALAMA ÖLÇÜTÜ
    // ------------------------------------------------------------------
    //  Daire numarası TEXT bir sütun (çünkü "A/1", "Dükkan 2" gibi
    //  değerler olabiliyor). Düz metin sıralaması yanlış sonuç verir:
    //      1, 10, 11, 2, 3     ("10" alfabetik olarak "2"den küçüktür)
    //
    //  İlk denememiz  CAST(DaireNo AS INTEGER)  idi. Sayılar düzeldi ama
    //  yeni bir sorun çıktı: SQLite, sayıyla başlamayan metni sessizce 0
    //  kabul ediyor. Sonuç:
    //      A/1, 1, 2, 3, 10    (dükkan en başa geçti)
    //
    //  Doğru sıra için üç ölçüt gerekiyor:
    //    1) Sayıyla başlayanlar önce gelsin      -> GLOB testi
    //    2) Sayı değerine göre sırala            -> CAST
    //    3) Eşitlik durumunda alfabetik          -> ham DaireNo
    //  Sonuç:  1, 2, 3, 10, A/1  ✓
    //
    //  GLOB nedir? SQLite'ın desen eşleştirme operatörü. LIKE'a benzer ama
    //  Unix joker karakterlerini kullanır ve büyük/küçük harf duyarlıdır:
    //      *        -> herhangi bir karakter dizisi   (LIKE'taki %)
    //      ?        -> tek karakter                   (LIKE'taki _)
    //      [0-9]    -> köşeli parantez içi aralık     (LIKE'ta YOK)
    //  Yani  DaireNo GLOB '[0-9]*'  = "rakamla başlıyor mu?" demek.
    //  Sonuç 1 (doğru) veya 0 (yanlış) olur; DESC ile 1'ler öne gelir.
    //
    //  MSSQL'de GLOB yoktur; oradaki karşılığı  DaireNo LIKE '[0-9]%'  olurdu
    //  (MSSQL, LIKE içinde köşeli parantez aralığını destekler — SQLite desteklemez).
    //
    //  Neden sabit (const) olarak burada duruyor?
    //  Bu ölçüt dört ayrı sorguda kullanılıyor (daire listesi, tahakkuk
    //  listesi, ödeme listesi, aylık durum raporu). Dördüne ayrı ayrı
    //  yazsaydık, bugünkü hatayı dört yerde düzeltmek gerekirdi — ve
    //  birini unutmak işten bile değildi.
    // ------------------------------------------------------------------

    /// <summary>Daire numarasını insanların beklediği sırada dizen ORDER BY ifadesi.</summary>
    public const string DaireSiralamasi =
        "(DaireNo GLOB '[0-9]*') DESC, CAST(DaireNo AS INTEGER), DaireNo";

    /// <summary>ADO.NET bağlantı metni (connection string).</summary>
    // MSSQL'de "Server=.;Database=Aidat;Trusted_Connection=True;" yazardın.
    // SQLite'ta sunucu kavramı olmadığı için sadece dosya yolu yeterli.
    // Dosya yoksa SQLite ilk bağlantıda kendisi oluşturur — ayrıca
    // "CREATE DATABASE" çalıştırmana gerek yok.
    private static string BaglantiMetni => $"Data Source={DosyaYolu}";

    // ------------------------------------------------------------------
    //  2) BAĞLANTI AÇMA
    // ------------------------------------------------------------------

    /// <summary>
    /// Kullanıma hazır, AÇIK bir veritabanı bağlantısı döndürür.
    /// Çağıran taraf bunu mutlaka "using" ile sarmalıdır.
    /// </summary>
    public static SqliteConnection BaglantiAc()
    {
        // Klasör yoksa oluştur. CreateDirectory zaten varsa hata vermez,
        // sessizce geçer — o yüzden önce Exists kontrolü yapmaya gerek yok.
        Directory.CreateDirectory(Klasor);

        var baglanti = new SqliteConnection(BaglantiMetni);
        baglanti.Open();

        // ★ KRİTİK: SQLite'ta foreign key kısıtları VARSAYILAN OLARAK KAPALIDIR.
        // Bu, geriye dönük uyumluluk için böyle bırakılmış tarihsel bir karar.
        // Açmazsan, olmayan bir DaireId'ye tahakkuk ekleyebilirsin ve
        // veritabanı hiç itiraz etmez — sessizce bozuk veri birikir.
        // Bu PRAGMA her bağlantı için ayrı ayrı çalıştırılmalıdır;
        // dosyaya bir kez yazılıp kalıcı olan bir ayar DEĞİLDİR.
        using (var pragma = baglanti.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();
        }

        return baglanti;
    }

    // ------------------------------------------------------------------
    //  ★ "using" ANAHTAR KELİMESİ — İKİNCİ ANLAMI
    // ------------------------------------------------------------------
    //  Yukarıda dosyanın en başındaki  using Microsoft.Data.Sqlite;  satırının
    //  #include gibi olduğunu söylemiştim. Ama az önce  using (var pragma = ...)
    //  şeklinde bambaşka bir kullanım gördün. Aynı kelime, tamamen farklı iş.
    //
    //  Bu ikinci hâli KAYNAK YÖNETİMİ içindir. Blok bittiğinde nesnenin
    //  Dispose() metodu OTOMATİK çağrılır — hata fırlatılsa bile, erken
    //  return yapılsa bile. Yani:
    //
    //      using (var x = new SqliteCommand()) { ... }
    //
    //  şunun kısa yazımıdır:
    //
    //      var x = new SqliteCommand();
    //      try     { ... }
    //      finally { x.Dispose(); }
    //
    //  C++ KÖPRÜSÜ: bu tam olarak RAII'dir. C++'ta yığın (stack) üzerindeki
    //  nesnenin destructor'ı kapsam bitince nasıl otomatik çalışıyorsa,
    //  C#'ta da using bloğu bittiğinde Dispose() öyle çalışır.
    //
    //  Neden gerekli? Garbage Collector belleği temizler ama DOSYA
    //  TUTAMAÇLARINI, veritabanı bağlantılarını, soketleri ne zaman
    //  bırakacağını bilmez — hatta hiç bırakmayabilir. Bunları elle
    //  serbest bırakmak gerekir, using de bunu unutmana engel olur.
    //
    //  Bu projede göreceğin kısa yazım:  using var x = ...;  (parantezsiz)
    //  Bu, "x'i içinde bulunduğu metot bitene kadar tut, sonra Dispose et"
    //  demektir. Ayrı bir blok açmadığı için kodu daha az girintili tutar.
    // ------------------------------------------------------------------

    // ------------------------------------------------------------------
    //  3) TABLO ŞEMASI
    // ------------------------------------------------------------------

    /// <summary>
    /// Uygulama her açıldığında çağrılır. Tablolar yoksa oluşturur,
    /// varsa hiçbir şey yapmaz. Mevcut veriye asla dokunmaz.
    /// </summary>
    public static void Hazirla()
    {
        using var baglanti = BaglantiAc();

        TablolariOlustur(baglanti);
        GocleriUygula(baglanti);
    }

    /// <summary>Tablolar ve indeksler yoksa oluşturur.</summary>
    private static void TablolariOlustur(SqliteConnection baglanti)
    {
        using var komut = baglanti.CreateCommand();

        // Aşağıdaki  """  ile başlayan yapıya "raw string literal" denir.
        // İçindeki tırnak, ters bölü, satır sonu gibi karakterler kaçış
        // gerektirmez — metni olduğu gibi yazarsın. SQL yazarken hayat kurtarır.
        // (C'de her satırı "..." \n" diye birleştirmek zorunda kalırdın.)
        komut.CommandText = """
            -- ================================================================
            --  DAİRELER — apartmandaki bağımsız bölümler
            -- ================================================================
            CREATE TABLE IF NOT EXISTS Daireler (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                DaireNo     TEXT    NOT NULL UNIQUE,
                KatNo       INTEGER NOT NULL DEFAULT 0,
                SahipAdi    TEXT    NOT NULL DEFAULT '',
                Telefon     TEXT    NOT NULL DEFAULT '',
                AylikAidat  REAL    NOT NULL DEFAULT 0,
                Aciklama    TEXT    NOT NULL DEFAULT '',
                Aktif       INTEGER NOT NULL DEFAULT 1
            );
            -- CREATE TABLE IF NOT EXISTS  -> MSSQL'deki
            --   IF NOT EXISTS (SELECT * FROM sys.tables ...) CREATE TABLE ...
            -- kalıbının tek satırlık hâli. Uygulama her açılışta bunu
            -- çalıştırır; tablo varsa sessizce atlar, yoksa kurar.
            --
            -- INTEGER PRIMARY KEY AUTOINCREMENT -> MSSQL'deki IDENTITY(1,1).
            -- UNIQUE on DaireNo -> aynı kapı numarası iki kez girilemez.
            --   Bunu C# tarafında "önce SELECT ile var mı diye bak" şeklinde
            --   de yapabilirdik ama veritabanına yaptırmak daha sağlamdır:
            --   iki işlem aynı anda çalışsa bile kural asla delinmez.
            -- Aktif INTEGER -> SQLite'ta BIT/BOOLEAN yok, 0 = false, 1 = true.

            -- ================================================================
            --  TAHAKKUKLAR — "bu daire, bu ay, şu kadar borçlandı"
            -- ================================================================
            CREATE TABLE IF NOT EXISTS Tahakkuklar (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                DaireId   INTEGER NOT NULL,
                Yil       INTEGER NOT NULL,
                Ay        INTEGER NOT NULL CHECK (Ay BETWEEN 1 AND 12),
                Tutar     REAL    NOT NULL,
                Aciklama  TEXT    NOT NULL DEFAULT '',

                FOREIGN KEY (DaireId) REFERENCES Daireler(Id) ON DELETE CASCADE,
                UNIQUE (DaireId, Yil, Ay)
            );
            -- UNIQUE (DaireId, Yil, Ay) -> bileşik (composite) benzersizlik.
            --   Aynı daireye aynı ay için İKİ KEZ borç çıkarılmasını engeller.
            --   Baban yanlışlıkla "Ağustos tahakkuku oluştur"a iki kez bassa
            --   bile borçlar ikiye katlanmaz. Bu tür kuralları arayüzde değil
            --   veritabanında tutmak en güvenlisidir — arayüzde bir yerden
            --   atlarsın, veritabanı asla atlamaz.
            --
            -- ON DELETE CASCADE -> daire silinirse tahakkukları da silinsin.
            --   MSSQL ile birebir aynı davranış. AMA: bunun çalışması için
            --   yukarıdaki PRAGMA foreign_keys = ON şart. Unutursan SQLite
            --   kuralı sessizce yok sayar.

            -- ================================================================
            --  ÖDEMELER — daireden tahsil edilen paralar
            -- ================================================================
            CREATE TABLE IF NOT EXISTS Odemeler (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                DaireId      INTEGER NOT NULL,
                Yil          INTEGER NOT NULL,
                Ay           INTEGER NOT NULL CHECK (Ay BETWEEN 1 AND 12),
                Tutar        REAL    NOT NULL,
                OdemeTarihi  TEXT    NOT NULL,
                Aciklama     TEXT    NOT NULL DEFAULT '',

                FOREIGN KEY (DaireId) REFERENCES Daireler(Id) ON DELETE CASCADE
            );
            -- Burada UNIQUE YOK — bilerek. Bir daire aynı ayın borcunu
            -- parça parça ödeyebilir (300 TL bugün, 450 TL haftaya).
            -- Tahakkukta tek satır olması gerekirken ödemede birden fazla
            -- satır olması normaldir.
            --
            -- OdemeTarihi TEXT -> 'YYYY-MM-DD' biçiminde. Bu biçimde
            -- alfabetik sıralama = kronolojik sıralama olduğu için
            -- ORDER BY doğrudan çalışır.

            -- ================================================================
            --  GİDERLER — apartman kasasından yapılan harcamalar
            -- ================================================================
            CREATE TABLE IF NOT EXISTS Giderler (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Tarih     TEXT    NOT NULL,
                Kategori  TEXT    NOT NULL,
                Aciklama  TEXT    NOT NULL DEFAULT '',
                Tutar     REAL    NOT NULL
            );
            -- Bu tablonun hiçbir tabloya FK'si yok — giderler daireye değil,
            -- apartmanın tamamına aittir. Bağımsız durur.

            -- ================================================================
            --  İNDEKSLER — sorgu hızlandırıcılar
            -- ================================================================
            CREATE INDEX IF NOT EXISTS IX_Tahakkuk_Daire  ON Tahakkuklar (DaireId);
            CREATE INDEX IF NOT EXISTS IX_Tahakkuk_Donem  ON Tahakkuklar (Yil, Ay);
            CREATE INDEX IF NOT EXISTS IX_Odeme_Daire     ON Odemeler    (DaireId);
            CREATE INDEX IF NOT EXISTS IX_Odeme_Donem     ON Odemeler    (Yil, Ay);
            CREATE INDEX IF NOT EXISTS IX_Gider_Tarih     ON Giderler    (Tarih);
            -- İndeks mantığı MSSQL ile aynı: WHERE ve JOIN'de sık kullanılan
            -- sütunlar için arama ağacı kurar, tam tablo taramasını önler.
            --
            -- Dürüst olalım: 20 daireli bir apartmanda bu indeksler hiçbir
            -- ölçülebilir fark yaratmayacak — SQLite 20 satırı zaten göz
            -- açıp kapayana kadar tarar. Yine de koyuyoruz çünkü (1) doğru
            -- alışkanlık, (2) 10 yıl veri birikince fark etmeye başlar,
            -- (3) sonradan eklemek için kodu tekrar açmak gerekir.
            """;

        // ExecuteNonQuery = "geriye satır döndürmeyen komut çalıştır".
        // CREATE / INSERT / UPDATE / DELETE için bunu kullanırız.
        // Dönüş değeri etkilenen satır sayısıdır (CREATE için anlamsız, atlıyoruz).
        // Veri OKUMAK için ise ExecuteReader kullanacağız — onu birazdan göreceksin.
        komut.ExecuteNonQuery();
    }

    // ------------------------------------------------------------------
    //  4) GÖÇLER (migrations) — mevcut veritabanını yeni şemaya uydurma
    // ------------------------------------------------------------------
    //
    //  PROBLEM NEDİR?
    //  Yukarıdaki CREATE TABLE komutlarında "IF NOT EXISTS" yazıyor. Yani
    //  tablo zaten varsa SQLite hiçbir şey yapmaz — DDL'i değiştirsen bile.
    //
    //  Dolayısıyla şemayı değiştirdiğinde iki farklı dünya oluşur:
    //    • Uygulamayı İLK KEZ açan biri  -> yeni, doğru şemayı alır.
    //    • Zaten veritabanı olan biri    -> eski şemayla kalır.
    //
    //  İkincisi babanın bilgisayarı olacak. Program eski sütunları arayıp
    //  bulamayınca ya çöker ya da yanlış veri okur.
    //
    //  ÇÖZÜM: GÖÇ (migration)
    //  "Veritabanı şu anda hangi hâlde?" diye bakıp eksik değişiklikleri
    //  uygulamak. Bu yüzden göç kodları şu iki kurala uymak ZORUNDADIR:
    //
    //    1) IDEMPOTENT olmalı: iki kez çalışsa da sonuç aynı olmalı.
    //       (Uygulama her açılışta bu metodu çağırıyor.)
    //    2) VERİ KAYBETMEMELİ: sadece gerçekten gereksiz olanı silmeli.
    //
    //  Büyük projelerde bu işi Entity Framework Migrations veya FluentMigrator
    //  gibi araçlar yapar; her değişikliğe sıra numarası verip hangisinin
    //  uygulandığını ayrı bir tabloda tutarlar. Bizim ölçeğimizde elle
    //  yazılmış birkaç kontrol fazlasıyla yeterli — ama fikir aynı.
    // ------------------------------------------------------------------

    /// <summary>
    /// Eski sürümlerden kalma veritabanlarını güncel şemaya uydurur.
    /// Her açılışta çalışır; yapılacak bir şey yoksa hiçbir şey yapmaz.
    /// </summary>
    private static void GocleriUygula(SqliteConnection baglanti)
    {
        // ---- Göç 1: "OturanAdi" sütununun kaldırılması ----
        //
        // Bu sütun projenin ilk gününde eklenmişti (kiracı adı). Sonra
        // takibin ev sahibi üzerinden yürüteceğine karar verildi ve
        // kaldırıldı. Ama o arada uygulamayı açmış olan makinelerde sütun
        // hâlâ duruyor.
        //
        // ALTER TABLE ... DROP COLUMN, SQLite 3.35 (2021) ile geldi.
        // Kullandığımız Microsoft.Data.Sqlite paketi çok daha yeni bir
        // SQLite sürümü taşıdığı için sorun yok.
        //
        // MSSQL FARKI: MSSQL'de ALTER TABLE çok yetenekliyken SQLite'ta
        // oldukça kısıtlıdır. Sütun tipi değiştirme, kısıt ekleme/kaldırma
        // gibi işlemler doğrudan yapılamaz; klasik çözüm "yeni tabloyu
        // oluştur, veriyi kopyala, eskisini sil, yenisini yeniden adlandır"
        // dörtlüsüdür. Neyse ki sütun EKLEME ve SİLME destekleniyor.
        if (SutunVarMi(baglanti, "Daireler", "OturanAdi"))
        {
            using var komut = baglanti.CreateCommand();
            komut.CommandText = "ALTER TABLE Daireler DROP COLUMN OturanAdi;";
            komut.ExecuteNonQuery();
        }

        // ---- Göç 2: Dairelere "Aciklama" (serbest not) sütunu ----
        //
        // Bu göç, birincinin TERSİ yönde: sütun SİLMİYOR, EKLİYOR.
        // Ekleme yapan göçler çok daha güvenlidir çünkü mevcut veriye
        // dokunmazlar; eski satırlar varsayılan değeri alır.
        //
        // NOT NULL DEFAULT '' -> mevcut satırlarda bu sütun boş metin olur.
        // DEFAULT vermeseydik SQLite "NOT NULL sütun ekliyorsun ama eski
        // satırlara ne yazayım?" diye hata verirdi. NOT NULL bir sütunu
        // sonradan eklerken DEFAULT ZORUNLUDUR.
        if (!SutunVarMi(baglanti, "Daireler", "Aciklama"))
        {
            using var komut = baglanti.CreateCommand();
            komut.CommandText = "ALTER TABLE Daireler ADD COLUMN Aciklama TEXT NOT NULL DEFAULT '';";
            komut.ExecuteNonQuery();
        }

        // Yeni göçler buraya eklenir. Silme değil, EKLEME yapan göçler
        // (yeni sütun, yeni tablo) çok daha güvenlidir — mevcut veriye
        // dokunmazlar. Silme yapan bir göç yazarken iki kez düşün.
    }

    /// <summary>Belirtilen tabloda o adda bir sütun var mı?</summary>
    private static bool SutunVarMi(SqliteConnection baglanti, string tablo, string sutun)
    {
        using var komut = baglanti.CreateCommand();

        // PRAGMA table_info(...) -> tablonun sütunlarını satır satır listeler.
        // MSSQL'deki  SELECT * FROM INFORMATION_SCHEMA.COLUMNS  karşılığı.
        // Dönen sütunlar: cid | name | type | notnull | dflt_value | pk
        //
        // DİKKAT: PRAGMA komutlarında tablo adı PARAMETRE OLARAK verilemez.
        //   komut.CommandText = "PRAGMA table_info($tablo)";   // ✗ çalışmaz
        // Bu yüzden burada metni birleştirmek zorundayız. Peki SQL injection
        // riski? Yok — çünkü tablo adı kullanıcıdan gelmiyor, bu dosyanın
        // içinde sabit yazılı ("Daireler"). Kural şu: tehlikeli olan metin
        // birleştirmenin kendisi değil, KULLANICI VERİSİNİ birleştirmektir.
        komut.CommandText = $"PRAGMA table_info({tablo});";

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            // Sütun adı 1 numaralı alanda ("name").
            // StringComparison.OrdinalIgnoreCase -> büyük/küçük harf duyarsız,
            // kültürden bağımsız karşılaştırma. Kültüre duyarlı karşılaştırma
            // kullanırsak Türkçe'nin meşhur "I/ı" sorununa yakalanırız:
            // Türkçe kültürde "ID".ToLower() -> "ıd" olur ve eşleşme kaçar.
            // Teknik isimleri karşılaştırırken hep Ordinal kullanılır.
            if (string.Equals(okuyucu.GetString(1), sutun, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    // ------------------------------------------------------------------
    //  5) TİP DÖNÜŞÜM YARDIMCILARI
    // ------------------------------------------------------------------
    //  SQLite ile C# arasında birebir karşılığı olmayan üç tip var:
    //  para (decimal), tarih (DateTime) ve mantıksal (bool).
    //  Bu dönüşümleri kodun her yerine dağıtmak yerine burada, TEK YERDE
    //  topluyoruz. Böylece biçim değiştirmek gerekirse tek dosya düzenlenir.
    //  Buna "Single Source of Truth" (tek doğruluk kaynağı) denir.
    // ------------------------------------------------------------------

    /// <summary>C# tarihini SQLite'ın anlayacağı 'YYYY-MM-DD' metnine çevirir.</summary>
    // "yyyy-MM-dd" içindeki BÜYÜK MM önemli: "MM" ay, "mm" DAKİKA demektir.
    // Bunu karıştırmak klasik bir hatadır; sessizce yanlış veri üretir.
    public static string TariheMetin(DateTime tarih) => tarih.ToString("yyyy-MM-dd");

    /// <summary>SQLite'tan gelen 'YYYY-MM-DD' metnini C# tarihine çevirir.</summary>
    // CultureInfo.InvariantCulture -> "kültürden bağımsız" ayrıştırma yap.
    // Bu ÇOK önemli: Windows'un dili Türkçe olduğu için varsayılan kültürde
    // tarih biçimi "gg.AA.yyyy"dir. InvariantCulture demezsek "2026-08-15"
    // metni Türkçe kültürle ayrıştırılmaya çalışılır ve program çalıştığı
    // makinenin diline göre farklı davranır. Aynı tuzak sayı ayrıştırmada da
    // var: Türkçe'de ondalık ayırıcı virgül, İngilizce'de nokta.
    public static DateTime MetinTarih(string metin) =>
        DateTime.ParseExact(metin, "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>C# decimal'ini SQLite'a yazılacak double'a çevirir.</summary>
    // Neden elle çeviriyoruz?
    // Microsoft.Data.Sqlite'a doğrudan bir decimal parametre verirsen,
    // kütüphane onu METİN olarak saklar. O zaman SQL'de SUM(Tutar) çalışmaz
    // (metin toplanamaz, sessizce 0 döner). Açıkça double'a çevirerek
    // sütunun REAL kalmasını ve SUM/AVG'nin çalışmasını garantiliyoruz.
    //
    // (double) yazımına "explicit cast" denir — C'deki (double)x ile aynı.
    // decimal -> double dönüşümü veri kaybettirebileceği için C# bunu
    // otomatik yapmaz, senden açıkça istemeni bekler. Doğru bir katılık.
    public static double ParayaSayi(decimal tutar) => (double)tutar;

    /// <summary>SQLite'tan okunan double'ı C# decimal'ine çevirir ve kuruşa yuvarlar.</summary>
    // Math.Round(..., 2) -> REAL'den gelen 749.9999999999999 gibi mikro
    // sapmaları temizler ve 750.00 yapar. Yukarıdaki PARA BİRİMİ notunda
    // anlattığım hata payını burada, tek noktada süpürüyoruz.
    public static decimal SayiyaPara(double sayi) => Math.Round((decimal)sayi, 2);
}
