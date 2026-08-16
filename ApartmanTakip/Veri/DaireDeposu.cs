// ============================================================================
//  DaireDeposu.cs  —  Daireler tablosuna erişim (ekle / oku / güncelle / sil)
// ============================================================================
//
//  "DEPO" (Repository) DESENİ NEDİR?
//  Bir tabloya ait TÜM SQL sorgularını tek bir sınıfta toplarız. Kuralımız:
//
//      SQL sadece "Veri" klasöründeki dosyalarda bulunur.
//      Form dosyalarında (arayüz) TEK BİR SQL satırı bile geçmez.
//
//  Neden bu kadar katıyız?
//    • Sorguyu değiştirmen gerektiğinde nereye bakacağını bilirsin.
//    • Aynı sorguyu 5 ayrı formda kopyalamazsın — birini düzeltip diğerini
//      unutma riski ortadan kalkar.
//    • Yarın SQLite'tan MSSQL'e geçmek istersen sadece bu klasörü
//      değiştirirsin, arayüzün tek satırına dokunmazsın.
//
//  Buna "katmanlı mimari" (layered architecture) denir. Katmanlar:
//      Formlar (arayüz)  ->  Depolar (veri erişimi)  ->  SQLite (veri)
//  Oklar tek yönlü: arayüz depoyu tanır, depo arayüzü TANIMAZ.
//
// ============================================================================

using Microsoft.Data.Sqlite;
using ApartmanTakip.Modeller;

namespace ApartmanTakip.Veri;

/// <summary>
/// Daireler tablosu üzerindeki tüm veritabanı işlemleri.
/// </summary>
public static class DaireDeposu
{
    // ------------------------------------------------------------------
    //  OKUMA
    // ------------------------------------------------------------------

    /// <summary>
    /// Daireleri kapı numarasına göre sıralı olarak getirir.
    /// </summary>
    /// <param name="sadeceAktif">
    /// true ise pasife çekilmiş (boş/kapalı) daireler listeye dahil edilmez.
    /// </param>
    // "List&lt;Daire&gt;" -> Daire nesnelerinden oluşan, boyutu kendiliğinden
    // büyüyen bir liste. Köşeli parantez içindeki tipe "generic parametre"
    // denir; C++'taki  std::vector<Daire>  ile aynı fikirdir.
    // Avantajı: içine yanlışlıkla bir Gider koyamazsın, derleyici engeller.
    //
    // "bool sadeceAktif = true" -> varsayılan parametre değeri.
    // C++'taki  void f(bool x = true)  ile birebir aynı. Çağıran taraf
    // Listele() yazarsa true kabul edilir, Listele(false) yazarsa hepsi gelir.
    public static List<Daire> Listele(bool sadeceAktif = true)
    {
        var sonuc = new List<Daire>();

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // WHERE kısmını koşullu kuruyoruz. Dikkat: burada kullanıcıdan gelen
        // hiçbir veri metne yapıştırılmıyor — sadece bizim yazdığımız iki
        // sabit metinden biri seçiliyor. Bu güvenlidir.
        // Kullanıcı verisi söz konusu olduğunda ASLA böyle yapmayacağız;
        // sebebini Ekle() metodunda uzun uzun anlatıyorum.
        var filtre = sadeceAktif ? "WHERE Aktif = 1" : "";

        komut.CommandText = $"""
            SELECT Id, DaireNo, KatNo, SahipAdi, OturanAdi, Telefon, AylikAidat, Aktif
            FROM Daireler
            {filtre}
            ORDER BY CAST(DaireNo AS INTEGER), DaireNo;
            """;
        // ORDER BY neden bu kadar tuhaf?
        // DaireNo bir METİN sütunu (çünkü "A/3" gibi değerler olabiliyor).
        // Metin olarak sıralarsan sonuç şöyle olur:  1, 10, 11, 2, 3
        // — çünkü alfabetik sıralamada "10" < "2"dir. Baban bunu görünce
        // haklı olarak "bu ne biçim liste" der.
        //
        // Çözüm: önce sayıya çevirip ona göre sırala.
        // SQLite'ta CAST('12' AS INTEGER) -> 12, CAST('A/3' AS INTEGER) -> 0
        // (sayıyla başlamayan metinler sessizce 0 olur, hata vermez).
        // İkinci ölçüt olarak ham DaireNo koyduk ki 0'a düşen "A/3", "B/1"
        // gibi değerler kendi aralarında alfabetik sıralansın.
        //
        // MSSQL'de CAST aynı şekilde çalışır ama sayısal olmayan metinde
        // HATA fırlatır — SQLite ise sessizce 0 döner. Bu, iki motor
        // arasındaki dikkat edilmesi gereken bir davranış farkı.

        // ExecuteReader -> satır satır okuma imleci (cursor) döndürür.
        // MSSQL'deki SqlDataReader ile birebir aynı mantık.
        // Tüm sonucu belleğe birden yüklemez, satırları akış hâlinde verir.
        using var okuyucu = komut.ExecuteReader();

        // okuyucu.Read() -> bir sonraki satıra geçer, satır varsa true döner.
        // C'deki  while (fgets(...) != NULL)  döngüsüyle aynı ritim.
        while (okuyucu.Read())
        {
            sonuc.Add(SatiriDaireyeCevir(okuyucu));
        }

        return sonuc;
    }

    /// <summary>
    /// Id'ye göre tek bir daire getirir. Bulunamazsa null döner.
    /// </summary>
    // Dönüş tipindeki SORU İŞARETİ önemli:  Daire?  demek "bu metot null
    // döndürebilir" demek. Projede <Nullable>enable</Nullable> açık olduğu
    // için derleyici bunu takip eder: çağıran taraf null kontrolü yapmadan
    // sonucu kullanmaya kalkarsa UYARI verir.
    //
    // C/C++ KÖPRÜSÜ: C'de "Daire* bul()" yazsan, fonksiyonun NULL
    // dönebileceği bilgisi sadece dokümantasyonda kalırdı; unutup
    // dereference edersen segfault. C#'ta bu bilgi TİP SİSTEMİNİN parçası,
    // derleyici seni derleme anında uyarır.
    public static Daire? Getir(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = """
            SELECT Id, DaireNo, KatNo, SahipAdi, OturanAdi, Telefon, AylikAidat, Aktif
            FROM Daireler
            WHERE Id = $id;
            """;
        komut.Parameters.AddWithValue("$id", id);

        using var okuyucu = komut.ExecuteReader();

        // Tek satır bekliyoruz. Read() false dönerse kayıt yok demektir.
        return okuyucu.Read() ? SatiriDaireyeCevir(okuyucu) : null;
    }

    /// <summary>
    /// Verilen daire numarası başka bir daire tarafından kullanılıyor mu?
    /// </summary>
    /// <param name="daireNo">Kontrol edilecek kapı numarası.</param>
    /// <param name="haricId">
    /// Kontrol dışı bırakılacak daire Id'si. Düzenleme sırasında dairenin
    /// kendi numarasıyla çakışmasını önlemek için kullanılır.
    /// Yeni kayıt için 0 geçilir (hiçbir kaydın Id'si 0 değildir).
    /// </param>
    public static bool DaireNoKullanimda(string daireNo, int haricId = 0)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // COUNT(*) yerine EXISTS de kullanılabilirdi ama tek satırlık bir
        // tabloda fark etmez; COUNT daha okunaklı.
        //
        // Id <> $haricId  -> "şu kayıt hariç". SQL'de <> ile != aynı şeydir;
        // <> standart olan, != çoğu motorda ek olarak desteklenen biçim.
        komut.CommandText = """
            SELECT COUNT(*)
            FROM Daireler
            WHERE DaireNo = $daireNo COLLATE NOCASE
              AND Id <> $haricId;
            """;
        // COLLATE NOCASE -> büyük/küçük harf duyarsız karşılaştır.
        // "a/3" ile "A/3" aynı daire sayılsın, kullanıcı ikisini birden
        // ekleyemesin. (MSSQL'de varsayılan karşılaştırma zaten genelde
        // duyarsızdır; SQLite'ta ise varsayılan DUYARLIDIR, açıkça
        // belirtmen gerekir. Dikkat edilmesi gereken bir fark.)
        //
        // NOT: SQLite'ın NOCASE'i sadece ASCII harfleri kapsar; Türkçe'ye
        // özgü İ/ı gibi harflerde beklendiği gibi çalışmaz. Daire numaraları
        // için sorun değil, ama isim aramasında bunu aklında tut.

        komut.Parameters.AddWithValue("$daireNo", daireNo.Trim());
        komut.Parameters.AddWithValue("$haricId", haricId);

        // COUNT(*) her zaman tek satır tek sütun döndürür -> ExecuteScalar.
        // Yine Convert.ToInt32 kullanıyoruz: SQLite sayıyı long olarak verir,
        // doğrudan (int) cast'i unboxing hatası fırlatır.
        return Convert.ToInt32(komut.ExecuteScalar()!) > 0;
    }

    // ------------------------------------------------------------------
    //  YAZMA
    // ------------------------------------------------------------------

    /// <summary>
    /// Yeni daire ekler ve veritabanının atadığı Id'yi döndürür.
    /// </summary>
    public static int Ekle(Daire daire)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ==============================================================
        //  ★★★ PARAMETRELİ SORGU — EN ÖNEMLİ GÜVENLİK KURALI ★★★
        // ==============================================================
        //  Aşağıda $daireNo, $katNo gibi YER TUTUCULAR kullanıyoruz.
        //  Kullanıcının girdiği değerleri SQL metnine ASLA yapıştırmıyoruz.
        //
        //  Yasak olan (SQL Injection açığı):
        //      komut.CommandText = "INSERT INTO Daireler (SahipAdi) " +
        //                          "VALUES ('" + daire.SahipAdi + "')";
        //
        //  Kullanıcı ad alanına şunu yazarsa ne olur?
        //      Ali'); DROP TABLE Daireler; --
        //
        //  Oluşan metin:
        //      INSERT INTO Daireler (SahipAdi) VALUES ('Ali'); DROP TABLE Daireler; --')
        //
        //  Veritabanı bunu İKİ ayrı komut olarak görür ve tablonu siler.
        //
        //  Parametre kullandığında bu imkansızdır. Çünkü değer, SQL metninin
        //  bir parçası olarak GÖNDERİLMEZ. Sorgu ve veri ayrı kanallardan
        //  gider; veritabanı $daireNo'nun yerine gelen şeyi ne olursa olsun
        //  "düz bir değer" olarak muamele eder, asla kod olarak yorumlamaz.
        //  Yani içinde noktalı virgül, tırnak, DROP TABLE olsa bile sadece
        //  o metni kaydeder.
        //
        //  C/C++ KÖPRÜSÜ: bu, printf(kullaniciGirdisi) ile
        //  printf("%s", kullaniciGirdisi) arasındaki farkın aynısı.
        //  İlkinde kullanıcı "%n" yazıp belleğine yazabilir; ikincisinde
        //  girdi sadece veri olarak işlenir. Aynı ders, farklı alan.
        //
        //  "Ama bunu sadece babam kullanacak, saldırgan yok ki?"
        //  Doğru — ama injection'ın ikinci yüzü var: kaza. Baban ad alanına
        //  "Ali'nin dairesi" yazsa, o tek tırnak SQL'i bozar ve program
        //  hata verir. Parametre bunu da çözüyor. Yani güvenlik bir yana,
        //  sırf DOĞRU ÇALIŞSIN diye bile parametre kullanmak zorundasın.
        //
        //  NOT: SQLite'ta yer tutucu öneki  $  (veya  @  veya  :  ) olabilir.
        //  MSSQL'de sadece  @  kullanılır. Biz tutarlılık için hep $ kullanıyoruz.
        // ==============================================================
        komut.CommandText = """
            INSERT INTO Daireler (DaireNo, KatNo, SahipAdi, OturanAdi, Telefon, AylikAidat, Aktif)
            VALUES ($daireNo, $katNo, $sahipAdi, $oturanAdi, $telefon, $aylikAidat, $aktif);

            SELECT last_insert_rowid();
            """;
        // last_insert_rowid() -> MSSQL'deki SCOPE_IDENTITY() karşılığı.
        // AUTOINCREMENT ile üretilen son Id'yi verir. Bunu okumadan
        // yeni eklenen kaydın Id'sini bilemeyiz.

        komut.Parameters.AddWithValue("$daireNo",   daire.DaireNo.Trim());
        komut.Parameters.AddWithValue("$katNo",     daire.KatNo);
        komut.Parameters.AddWithValue("$sahipAdi",  daire.SahipAdi.Trim());
        komut.Parameters.AddWithValue("$oturanAdi", daire.OturanAdi.Trim());
        komut.Parameters.AddWithValue("$telefon",   daire.Telefon.Trim());
        // Para: decimal -> double çevrimi. Veritabani.cs'teki PARA BİRİMİ
        // notunda anlattığım gibi, doğrudan decimal verirsek metin olarak
        // saklanır ve SUM() bozulur.
        komut.Parameters.AddWithValue("$aylikAidat", Veritabani.ParayaSayi(daire.AylikAidat));
        // bool -> INTEGER: SQLite'ta boolean tipi yok, 1/0 yazıyoruz.
        komut.Parameters.AddWithValue("$aktif",      daire.Aktif ? 1 : 0);

        // .Trim() -> baştaki/sondaki boşlukları kırpar.
        // Kullanıcı "  Ahmet " yazarsa veritabanına "Ahmet" gider.
        // Bunu YAZARKEN yapmak, okurken yapmaktan iyidir: veri bir kez
        // temiz kaydedilir, sonraki her arama/karşılaştırma doğru çalışır.

        // ExecuteScalar -> sonucun İLK SATIRININ İLK SÜTUNUNU döndürür.
        // Tek bir değer (COUNT, SUM, son Id) okurken kullanılır.
        // Dönüş tipi "object?" olduğu için önce dönüştürmemiz gerekiyor.
        var yeniId = komut.ExecuteScalar();

        // Convert.ToInt32 kullanıyoruz, doğrudan (int) cast DEĞİL. Neden?
        // last_insert_rowid() SQLite'ta 64 bitlik bir tam sayı (long) döner.
        // object içindeki bir long'u doğrudan (int) diye cast etmeye
        // kalkarsan InvalidCastException alırsın — çünkü C#'ta unboxing
        // (kutudan çıkarma) tipin BİREBİR aynı olmasını ister, otomatik
        // daraltma yapmaz. Convert.ToInt32 ise gerçek bir dönüşüm yapar.
        //
        // "!" işareti (null-forgiving operator): "biliyorum ki bu null
        // değil, uyarma" demek. Burada güvenli çünkü SELECT
        // last_insert_rowid() her zaman bir satır döndürür.
        return Convert.ToInt32(yeniId!);
    }

    /// <summary>Mevcut bir dairenin bilgilerini günceller.</summary>
    public static void Guncelle(Daire daire)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = """
            UPDATE Daireler SET
                DaireNo    = $daireNo,
                KatNo      = $katNo,
                SahipAdi   = $sahipAdi,
                OturanAdi  = $oturanAdi,
                Telefon    = $telefon,
                AylikAidat = $aylikAidat,
                Aktif      = $aktif
            WHERE Id = $id;
            """;
        // WHERE Id = $id satırını asla unutma. Unutursan UPDATE tablodaki
        // TÜM satırlara uygulanır ve tek komutla bütün daire kayıtlarını
        // birbirinin aynısı yaparsın. Bu, SQL'in en meşhur felaketidir.

        komut.Parameters.AddWithValue("$id",         daire.Id);
        komut.Parameters.AddWithValue("$daireNo",    daire.DaireNo.Trim());
        komut.Parameters.AddWithValue("$katNo",      daire.KatNo);
        komut.Parameters.AddWithValue("$sahipAdi",   daire.SahipAdi.Trim());
        komut.Parameters.AddWithValue("$oturanAdi",  daire.OturanAdi.Trim());
        komut.Parameters.AddWithValue("$telefon",    daire.Telefon.Trim());
        komut.Parameters.AddWithValue("$aylikAidat", Veritabani.ParayaSayi(daire.AylikAidat));
        komut.Parameters.AddWithValue("$aktif",      daire.Aktif ? 1 : 0);

        komut.ExecuteNonQuery();
    }

    /// <summary>
    /// Daireyi kalıcı olarak siler. Tahakkuk ve ödeme geçmişi de gider!
    /// Genelde bunun yerine PasifeAl() tercih edilmelidir.
    /// </summary>
    public static void Sil(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ON DELETE CASCADE sayesinde bu dairenin tahakkukları ve ödemeleri
        // de otomatik silinir. Tek satırlık komut, üç tabloyu temizler.
        // (Hatırlatma: bu ancak PRAGMA foreign_keys = ON ise çalışır —
        //  BaglantiAc() bunu her bağlantıda hallediyor.)
        komut.CommandText = "DELETE FROM Daireler WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    /// <summary>
    /// Daireyi listeden kaldırır ama geçmiş kayıtlarını korur.
    /// Boşalan daireler için doğru yöntem budur.
    /// </summary>
    // Buna "soft delete" (yumuşak silme) denir: satırı silmek yerine
    // bir bayrağı kapatırsın. Muhasebe verisinde neredeyse her zaman
    // doğru tercih budur — geçmiş yıl raporları bozulmasın diye.
    public static void PasifeAl(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = "UPDATE Daireler SET Aktif = 0 WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    // ------------------------------------------------------------------
    //  ÖZEL YARDIMCI
    // ------------------------------------------------------------------

    /// <summary>
    /// Okuyucunun bulunduğu satırı bir Daire nesnesine dönüştürür.
    /// </summary>
    // "private" -> bu metot sadece bu sınıfın içinden çağrılabilir.
    // Dışarıya açmıyoruz çünkü sadece bu dosyanın iç işleyişine ait.
    //
    // Neden ayrı bir metot? Çünkü Listele() ve Getir() aynı dönüşümü yapıyor.
    // Tek yerde tutunca, tabloya yeni bir sütun eklediğinde sadece burayı
    // ve SELECT satırlarını güncellemen yetiyor.
    private static Daire SatiriDaireyeCevir(SqliteDataReader okuyucu)
    {
        // GetInt32(0), GetString(1) ... içindeki sayılar SÜTUN SIRA NUMARASI.
        // SELECT'te yazdığımız sıraya karşılık gelirler:
        //     0=Id  1=DaireNo  2=KatNo  3=SahipAdi
        //     4=OturanAdi  5=Telefon  6=AylikAidat  7=Aktif
        //
        // DİKKAT — bu kırılgan bir bağlantı: SELECT'teki sütun sırasını
        // değiştirirsen buradaki sayıları da değiştirmen gerekir, yoksa
        // program hata vermeden YANLIŞ VERİ okur (telefonu isim sanır gibi).
        // Bu yüzden yukarıdaki iki SELECT'te de sütunları AYNI SIRAYLA
        // yazdım ve "SELECT *" kullanmadım. SELECT * kullansaydık sıra
        // tablo şemasına bağlı olurdu ve kontrolümüzden çıkardı.
        //
        // Alternatif olarak  okuyucu.GetOrdinal("DaireNo")  ile sütunu
        // adından bulabilirsin — daha güvenli ama biraz daha yavaş ve
        // uzun. Bu boyutta bir projede sıra numarası gayet yeterli.
        return new Daire
        {
            // Aşağıdaki  { ... }  yapısına "object initializer" denir.
            // new Daire() yapıp sonra tek tek  d.Id = ...  yazmanın kısa hâli.
            // Nesne oluşturma ile doldurma tek ifadede biter.
            Id         = okuyucu.GetInt32(0),
            DaireNo    = okuyucu.GetString(1),
            KatNo      = okuyucu.GetInt32(2),
            SahipAdi   = okuyucu.GetString(3),
            OturanAdi  = okuyucu.GetString(4),
            Telefon    = okuyucu.GetString(5),
            // REAL sütunu double olarak okuyup decimal'e çeviriyoruz.
            AylikAidat = Veritabani.SayiyaPara(okuyucu.GetDouble(6)),
            // INTEGER 0/1 -> bool. SQLite'ta boolean olmadığı için
            // bu çevrimi elle yapıyoruz.
            Aktif      = okuyucu.GetInt32(7) == 1
        };
    }
}
