// ============================================================================
//  Odeme.cs  —  Bir daireden tahsil edilen para kaydı
// ============================================================================
//
//  Tahakkuk.cs'te anlattığım defter mantığının ikinci yarısı:
//      TAHAKKUK -> borç doğdu
//      ÖDEME    -> borç kapandı   <-- bu dosya
//
//  Önemli tasarım kararı: bir ödeme HANGİ AYA sayılacağını kendisi taşır
//  (Yil + Ay alanları). Yani Ağustos'ta gelip Haziran borcunu kapatan bir
//  daire için:
//      OdemeTarihi = 2026-08-15   (parayı fiilen ne zaman verdi)
//      Yil/Ay      = 2026 / 6     (hangi ayın borcuna sayılıyor)
//
//  Bu ikisini ayırmak muhasebede standarttır ve gerçek hayatta şart:
//  baban "Haziran'ı kim ödemedi?" diye sorduğunda doğru cevabı alması lazım,
//  "Haziran'da kasaya kim para getirdi?" değil.
//
// ============================================================================

namespace ApartmanTakip.Modeller;

/// <summary>
/// Bir daireden alınan tek bir aidat tahsilatı.
/// Veritabanındaki "Odemeler" tablosunun bir satırıdır.
/// </summary>
public class Odeme
{
    /// <summary>Birincil anahtar.</summary>
    public int Id { get; set; }

    /// <summary>Parayı hangi daire ödedi? Daireler.Id'ye bakan yabancı anahtar.</summary>
    public int DaireId { get; set; }

    /// <summary>Bu ödemenin sayılacağı yıl.</summary>
    public int Yil { get; set; }

    /// <summary>Bu ödemenin sayılacağı ay (1–12).</summary>
    public int Ay { get; set; }

    /// <summary>Ödenen tutar (TL). Kısmi ödeme olabileceği için tahakkuktan farklı olabilir.</summary>
    public decimal Tutar { get; set; }

    /// <summary>Paranın fiilen alındığı tarih.</summary>
    // C#'ta DateTime hem tarihi hem saati tutar. Biz saat kısmını kullanmıyoruz
    // ama tip olarak DateTime en pratiği (takvim kontrolü, karşılaştırma,
    // formatlama hepsi hazır geliyor).
    //
    // SQLite'ta DATETIME diye bir sütun tipi YOKTUR. (MSSQL'den en büyük farkı
    // bu olabilir.) Tarihi TEXT olarak 'YYYY-MM-DD' biçiminde saklıyoruz.
    // Neden bu biçim? Çünkü ISO-8601'de alfabetik sıralama = kronolojik sıralama.
    // Yani  ORDER BY OdemeTarihi  hiçbir çevirme yapmadan doğru çalışır:
    //      '2026-01-05' < '2026-08-15'   (metin karşılaştırması, ama doğru sonuç)
    // '15.08.2026' gibi Türkçe biçimde saklasaydık sıralama bozulurdu.
    //
    //  = DateTime.Today  varsayılanı: yeni bir Odeme nesnesi bugünün tarihiyle
    //  başlasın (kullanıcı çoğu zaman bugünü girecek, iş yükünü azaltıyoruz).
    //  DateTime.Today saati 00:00:00 verir; DateTime.Now ise o anki saati de verir.
    public DateTime OdemeTarihi { get; set; } = DateTime.Today;

    /// <summary>Serbest not. Örn: "Elden alındı", "Havale - Ziraat".</summary>
    public string Aciklama { get; set; } = string.Empty;

    // ------------------------------------------------------------------
    //  Ekranda göstermek için JOIN ile doldurulan alanlar
    //  (Bu sütunlar Odemeler tablosunda yok — bkz. Tahakkuk.cs'teki açıklama)
    // ------------------------------------------------------------------

    /// <summary>Ödemeyi yapan dairenin kapı numarası.</summary>
    public string DaireNo { get; set; } = string.Empty;

    /// <summary>Ödemeyi yapan kişinin adı.</summary>
    public string OdeyenAd { get; set; } = string.Empty;

    /// <summary>"Ağustos 2026" gibi okunabilir dönem etiketi.</summary>
    // Ay adları dizisini Tahakkuk sınıfından ödünç alıyoruz.
    // "static" olduğu için nesne oluşturmadan  Tahakkuk.AyAdlari  diye
    // doğrudan sınıf üzerinden erişebiliyoruz — aynı diziyi ikinci kez
    // yazmaya gerek yok. Kod tekrarını (duplication) böyle önlüyoruz.
    public string DonemAdi => $"{Tahakkuk.AyAdlari[Ay - 1]} {Yil}";
}
