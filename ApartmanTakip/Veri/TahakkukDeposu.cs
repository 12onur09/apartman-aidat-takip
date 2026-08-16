// ============================================================================
//  TahakkukDeposu.cs  —  Aylık borç kayıtları
// ============================================================================
//
//  HATIRLATMA (bkz. Modeller/Tahakkuk.cs):
//      TAHAKKUK = borç doğdu    ("Ağustos geldi, 3 no'lu daire 750 TL borçlandı")
//      ÖDEME    = borç kapandı
//
//  Bu dosyanın en önemli metodu AyiAc(): tek tuşla o ayın borcunu bütün
//  aktif dairelere yansıtır. Babanın her ay yapacağı tek işlem bu olacak.
//
// ============================================================================

using Microsoft.Data.Sqlite;
using ApartmanTakip.Modeller;

namespace ApartmanTakip.Veri;

/// <summary>Tahakkuklar tablosu üzerindeki işlemler.</summary>
public static class TahakkukDeposu
{
    // ==================================================================
    //  TOPLU TAHAKKUK — ayın borcunu tüm dairelere çıkar
    // ==================================================================

    /// <summary>
    /// Belirtilen ay için, tahakkuku olmayan tüm aktif dairelere
    /// kendi aylık aidatları kadar borç kaydı oluşturur.
    /// </summary>
    /// <returns>Kaç yeni tahakkuk oluşturulduğu.</returns>
    public static int AyiAc(int yil, int ay)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ------------------------------------------------------------------
        //  ★ INSERT ... SELECT — döngüsüz toplu ekleme
        // ------------------------------------------------------------------
        //  Bunu C# tarafında şöyle de yazabilirdik:
        //
        //      foreach (var daire in DaireDeposu.Listele())
        //          TahakkukDeposu.Ekle(new Tahakkuk { ... });
        //
        //  20 daire için 20 ayrı INSERT, 20 ayrı veritabanı gidiş-gelişi.
        //  Aşağıdaki tek komut ise hepsini veritabanının içinde halleder.
        //
        //  Bu, MSSQL'de de kullandığın bir kalıp — "set-based" (küme
        //  temelli) düşünme. SQL'de döngü kurmak yerine "şu koşula uyan
        //  satırların hepsine şunu yap" dersin. Hem çok daha hızlıdır hem
        //  de tek işlem olduğu için yarıda kalamaz.
        // ------------------------------------------------------------------
        komut.CommandText = """
            INSERT INTO Tahakkuklar (DaireId, Yil, Ay, Tutar, Aciklama)
            SELECT d.Id, $yil, $ay, d.AylikAidat, ''
            FROM Daireler d
            WHERE d.Aktif = 1
              AND d.AylikAidat > 0
              AND NOT EXISTS (
                    SELECT 1
                    FROM Tahakkuklar t
                    WHERE t.DaireId = d.Id
                      AND t.Yil = $yil
                      AND t.Ay  = $ay
              );
            """;
        // ------------------------------------------------------------------
        //  NOT EXISTS -> "zaten tahakkuku olanları atla"
        //
        //  Bu, metodu IDEMPOTENT yapar: baban "Ağustos'u Aç"a beş kez bassa
        //  bile borçlar beşe katlanmaz, ikinci seferden itibaren 0 kayıt
        //  eklenir. Göç kodunda konuştuğumuz aynı ilke.
        //
        //  İç sorguda "SELECT 1" yazdık, "SELECT *" değil. Neden?
        //  EXISTS sadece "satır var mı?" diye bakar, İÇERİĞİNE bakmaz.
        //  Sabit 1 yazmak niyeti açıkça belli eder. (Performansta fark yok,
        //  her iki motor da aynı planı üretir — bu bir okunabilirlik geleneği.)
        //
        //  Ayrıca tabloda UNIQUE (DaireId, Yil, Ay) kısıtı da var. Yani
        //  NOT EXISTS'i unutsaydık veritabanı yine engellerdi — ama bu kez
        //  hata fırlatarak. NOT EXISTS nazikçe atlıyor, UNIQUE ise son
        //  savunma hattı olarak duruyor. Katmanlı savunma.
        //
        //  AylikAidat > 0 -> aidatı 0 olan (muaf) daireler atlanır.
        //  0 TL'lik borç kaydı oluşturmanın anlamı yok; listeyi kirletir.
        // ------------------------------------------------------------------

        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        // ExecuteNonQuery burada ETKİLENEN SATIR SAYISINI döndürür —
        // yani kaç tahakkuk oluşturulduğunu. Kullanıcıya "12 daireye
        // tahakkuk çıkarıldı" diyebilmemizi sağlayan bilgi bu.
        //
        // NOT: Ayrıca BEGIN TRANSACTION yazmadık. Gerek yok: SQLite'ta
        // her tek komut zaten kendi işlemi (transaction) içinde çalışır.
        // Yani bu INSERT ya tamamen başarılı olur ya hiç olmaz — yarım
        // kalıp 8 daireye tahakkuk çıkıp 12'sine çıkmama durumu olamaz.
        // Açık transaction, BİRDEN FAZLA komutu tek parça yapmak
        // istediğinde gerekir.
        return komut.ExecuteNonQuery();
    }

    /// <summary>Belirtilen ayda kaç daireye tahakkuk çıkarılmış?</summary>
    public static int TahakkukSayisi(int yil, int ay)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = "SELECT COUNT(*) FROM Tahakkuklar WHERE Yil = $yil AND Ay = $ay;";
        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        return Convert.ToInt32(komut.ExecuteScalar()!);
    }

    // ==================================================================
    //  TEKİL İŞLEMLER
    // ==================================================================

    /// <summary>Tek bir daireye elle tahakkuk ekler (ek toplama vb. için).</summary>
    public static int Ekle(Tahakkuk tahakkuk)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = """
            INSERT INTO Tahakkuklar (DaireId, Yil, Ay, Tutar, Aciklama)
            VALUES ($daireId, $yil, $ay, $tutar, $aciklama);

            SELECT last_insert_rowid();
            """;

        komut.Parameters.AddWithValue("$daireId",  tahakkuk.DaireId);
        komut.Parameters.AddWithValue("$yil",      tahakkuk.Yil);
        komut.Parameters.AddWithValue("$ay",       tahakkuk.Ay);
        komut.Parameters.AddWithValue("$tutar",    Veritabani.ParayaSayi(tahakkuk.Tutar));
        komut.Parameters.AddWithValue("$aciklama", tahakkuk.Aciklama.Trim());

        return Convert.ToInt32(komut.ExecuteScalar()!);
    }

    /// <summary>Bir dairenin belirli aydaki tahakkuk tutarını günceller.</summary>
    public static void TutariGuncelle(int daireId, int yil, int ay, decimal yeniTutar, string aciklama)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ------------------------------------------------------------------
        //  ★ UPSERT — "varsa güncelle, yoksa ekle"
        // ------------------------------------------------------------------
        //  ON CONFLICT ... DO UPDATE yapısı, UNIQUE kısıtı ihlal edildiğinde
        //  hata fırlatmak yerine güncelleme yapılmasını sağlar.
        //
        //  Alternatifi şu üç adımdı:
        //      1. SELECT ile var mı diye bak
        //      2. Varsa UPDATE, yoksa INSERT
        //  Bu hem üç gidiş-geliş demek, hem de arada başka bir işlem
        //  araya girerse yarış durumu (race condition) oluşur.
        //  UPSERT tek komutta, atomik olarak halleder.
        //
        //  MSSQL KARŞILIĞI: MERGE deyimi. SQLite'ta MERGE yok ama
        //  ON CONFLICT aynı işi daha okunaklı yapar.
        //  "excluded" -> eklenmeye çalışılan (çakışan) satırı temsil eder.
        // ------------------------------------------------------------------
        komut.CommandText = """
            INSERT INTO Tahakkuklar (DaireId, Yil, Ay, Tutar, Aciklama)
            VALUES ($daireId, $yil, $ay, $tutar, $aciklama)
            ON CONFLICT (DaireId, Yil, Ay) DO UPDATE SET
                Tutar    = excluded.Tutar,
                Aciklama = excluded.Aciklama;
            """;

        komut.Parameters.AddWithValue("$daireId",  daireId);
        komut.Parameters.AddWithValue("$yil",      yil);
        komut.Parameters.AddWithValue("$ay",       ay);
        komut.Parameters.AddWithValue("$tutar",    Veritabani.ParayaSayi(yeniTutar));
        komut.Parameters.AddWithValue("$aciklama", aciklama.Trim());

        komut.ExecuteNonQuery();
    }

    /// <summary>Belirtilen ayın TÜM tahakkuklarını siler. Dikkatli kullan.</summary>
    /// <returns>Silinen kayıt sayısı.</returns>
    public static int AyiSil(int yil, int ay)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = "DELETE FROM Tahakkuklar WHERE Yil = $yil AND Ay = $ay;";
        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        return komut.ExecuteNonQuery();
    }

    // ==================================================================
    //  OKUMA
    // ==================================================================

    /// <summary>Belirtilen ayın tahakkuklarını daire bilgisiyle birlikte getirir.</summary>
    public static List<Tahakkuk> Listele(int yil, int ay)
    {
        var sonuc = new List<Tahakkuk>();

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // JOIN ile daire numarasını da çekiyoruz. Ekranda "DaireId: 7"
        // değil "Daire 3" göstermek için. Her satır için ayrıca sorgu
        // atmak (N+1 problemi) yerine tek sorguda hallediyoruz.
        komut.CommandText = $"""
            SELECT t.Id, t.DaireId, t.Yil, t.Ay, t.Tutar, t.Aciklama, d.DaireNo
            FROM Tahakkuklar t
            JOIN Daireler d ON d.Id = t.DaireId
            WHERE t.Yil = $yil AND t.Ay = $ay
            ORDER BY {Veritabani.DaireSiralamasi};
            """;
        // Buradaki JOIN, INNER JOIN'dir (SQL'de "JOIN" yazınca varsayılan
        // budur). Yani daire silinmişse tahakkuk da listeye girmez.
        // Sorun değil: ON DELETE CASCADE zaten daire silinince
        // tahakkukları da siliyor, öksüz satır kalamaz.

        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            sonuc.Add(new Tahakkuk
            {
                Id       = okuyucu.GetInt32(0),
                DaireId  = okuyucu.GetInt32(1),
                Yil      = okuyucu.GetInt32(2),
                Ay       = okuyucu.GetInt32(3),
                Tutar    = Veritabani.SayiyaPara(okuyucu.GetDouble(4)),
                Aciklama = okuyucu.GetString(5),
                DaireNo  = okuyucu.GetString(6)
            });
        }

        return sonuc;
    }

    /// <summary>
    /// Veritabanında tahakkuk veya ödeme kaydı bulunan yılları getirir.
    /// Yıl seçim kutusunu doldurmak için.
    /// </summary>
    public static List<int> KayitliYillar()
    {
        var sonuc = new List<int>();

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ------------------------------------------------------------------
        //  UNION — iki sorgunun sonucunu birleştirir
        //  UNION      -> tekrarları siler (DISTINCT gibi davranır)
        //  UNION ALL  -> tekrarları bırakır, daha hızlıdır
        //  Burada aynı yıl her iki tabloda da geçebileceği için UNION
        //  kullanıyoruz; tekrarları temizlemesini istiyoruz.
        //  MSSQL ile birebir aynı davranış.
        // ------------------------------------------------------------------
        komut.CommandText = """
            SELECT Yil FROM Tahakkuklar
            UNION
            SELECT Yil FROM Odemeler
            ORDER BY Yil DESC;
            """;

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            sonuc.Add(okuyucu.GetInt32(0));

        return sonuc;
    }
}
