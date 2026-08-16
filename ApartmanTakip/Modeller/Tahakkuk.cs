// ============================================================================
//  Tahakkuk.cs  —  "Bu daire, bu ay, şu kadar borçlandı" kaydı
// ============================================================================
//
//  TAHAKKUK NE DEMEK?
//  Muhasebe terimi: "borcun doğması" demek. Ödeme ile karıştırma:
//
//      TAHAKKUK = borç doğdu    (Ağustos ayı geldi, 3 no'lu daire 750 TL borçlandı)
//      ÖDEME    = borç kapandı  (3 no'lu daire 750 TL yatırdı)
//
//  BORÇ = toplam tahakkuk − toplam ödeme
//
//  NEDEN AYRI BİR TABLO? Neden borcu "kaç ay geçti × aidat" diye hesaplamıyoruz?
//  Çünkü o formül gerçek hayatta çöker:
//    • Aidat yıl içinde zamlanır (Ocak 500 TL, Temmuz 750 TL).
//    • Bir daire yıl ortasında boşalıp dolabilir.
//    • Bazı aylarda ek toplama olur (çatı tamiri için tek seferlik 2000 TL).
//    • Yönetim bir daireyi bir ay muaf tutabilir.
//  Her ayın borcunu tek tek satır olarak yazınca bunların hepsi doğal çözülür,
//  ve geçmişe dönük "o ay ne kadardı?" sorusunun cevabı kayıtlarda durur.
//
//  Bu, muhasebede "append-only ledger" (sadece ekleme yapılan defter)
//  yaklaşımıdır: veriyi silip güncellemek yerine olayları sırayla yazarsın.
//
// ============================================================================

namespace ApartmanTakip.Modeller;

/// <summary>
/// Bir daireye, belirli bir ay için çıkarılan borç kaydı.
/// Veritabanındaki "Tahakkuklar" tablosunun bir satırıdır.
/// </summary>
public class Tahakkuk
{
    /// <summary>Birincil anahtar (PRIMARY KEY).</summary>
    public int Id { get; set; }

    /// <summary>Hangi daireye ait? Daireler.Id'ye bakan yabancı anahtar (FOREIGN KEY).</summary>
    // MSSQL KÖPRÜSÜ: burada bildiğin FK mantığı aynen geçerli.
    // Şemada  FOREIGN KEY (DaireId) REFERENCES Daireler(Id) ON DELETE CASCADE
    // tanımlı; yani bir daire silinirse onun tahakkukları da otomatik silinir.
    // TEK FARK: SQLite'ta foreign key kontrolü VARSAYILAN OLARAK KAPALIDIR.
    // Her bağlantıda  PRAGMA foreign_keys = ON;  çalıştırmak zorundasın.
    // Bunu Veritabani.cs içinde hallediyoruz — orada tekrar hatırlatacağım.
    public int DaireId { get; set; }

    /// <summary>Borcun ait olduğu yıl. Örn: 2026.</summary>
    public int Yil { get; set; }

    /// <summary>Borcun ait olduğu ay. 1 = Ocak ... 12 = Aralık.</summary>
    // DİKKAT — C/C++ alışkanlığı tuzağı:
    // Dizi indeksleri 0'dan başlar ama biz burada ayı 1–12 olarak tutuyoruz,
    // 0–11 değil. Sebep: veritabanındaki veriyi bir insan (baban ya da sen)
    // SQL ile açıp okuduğunda "Ay = 8" görüp doğrudan "Ağustos" anlaması.
    // 0-tabanlı tutsaydık her okumada kafadan +1 yapmak gerekirdi.
    // Şemada  CHECK (Ay BETWEEN 1 AND 12)  kısıtı var; hatalı değer girilirse
    // veritabanı satırı reddeder.
    public int Ay { get; set; }

    /// <summary>Bu ay için çıkarılan borç tutarı (TL).</summary>
    public decimal Tutar { get; set; }

    /// <summary>
    /// Serbest not. Normal aidat için boş kalır; özel durumlarda doldurulur.
    /// Örn: "Çatı onarımı ek payı".
    /// </summary>
    public string Aciklama { get; set; } = string.Empty;

    // ------------------------------------------------------------------
    //  Sadece ekranda göstermek için kullanılan yardımcı alanlar
    // ------------------------------------------------------------------

    /// <summary>
    /// Dairenin kapı numarası. Veritabanında BU TABLODA yoktur —
    /// sorguda Daireler tablosuna JOIN atıp doldururuz.
    /// </summary>
    // Neden böyle yapıyoruz?
    // Ekranda tahakkuk listesi gösterirken kullanıcı "DaireId = 7" görmek
    // istemez, "Daire 3" görmek ister. Her satır için ayrıca veritabanına
    // "7 numaralı dairenin adı ne?" diye sormak yerine (buna N+1 sorgu
    // problemi denir ve yavaştır) tek bir JOIN'li sorguda hepsini çekeriz:
    //
    //     SELECT t.*, d.DaireNo
    //     FROM Tahakkuklar t
    //     JOIN Daireler d ON d.Id = t.DaireId;
    //
    // Bu, bildiğin MSSQL JOIN'i ile birebir aynı — SQLite'ta da aynı çalışır.
    public string DaireNo { get; set; } = string.Empty;

    /// <summary>"Ağustos 2026" gibi okunabilir dönem etiketi.</summary>
    // Buradaki  AyAdlari[Ay - 1]  ifadesindeki  -1  şu yüzden:
    // Ay'ı 1–12 tutuyoruz ama C# dizileri 0'dan başlıyor (C ile aynı).
    // Yani Ocak = 1 ama AyAdlari[0]. İşte 0-tabanlı/1-tabanlı çevirisini
    // TEK BİR YERDE, burada yapıyoruz. Kodun her yerine dağıtmıyoruz ki
    // "bir yerde +1 unuttum" tarzı hatalar çıkmasın.
    public string DonemAdi => $"{AyAdlari[Ay - 1]} {Yil}";

    /// <summary>Ay numarasını Türkçe ada çevirmek için sabit dizi.</summary>
    // "static"   = bu dizi sınıfa aittir, her Tahakkuk nesnesi için ayrı bir
    //              kopya oluşturulmaz. Bellekte tek kopya durur.
    //              (C'deki dosya seviyesindeki static değişkene benzer mantık.)
    // "readonly" = nesne oluşturulduktan sonra bu değişkene YENİ bir dizi
    //              atanamaz. C++'taki  const char* const  gibi düşün.
    //
    // ÖNEMLİ İNCELİK: readonly sadece "değişkene başka dizi atanamaz" demek.
    // Dizinin İÇİNDEKİ elemanlar hâlâ değiştirilebilir (AyAdlari[0] = "X" legal).
    // C++'taki const'un aksine C#'ta derin (deep) immutability yok.
    // Burada sorun değil çünkü bu diziyi hiçbir yerde değiştirmiyoruz.
    public static readonly string[] AyAdlari =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    };
}
