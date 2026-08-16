// ============================================================================
//  AyDurumu.cs  —  "Şu ay bu daire ödedi mi?" sorusunun cevabı
// ============================================================================
//
//  Bu sınıf diğerlerinden FARKLI: bir tabloya karşılık gelmez.
//  Üç tablonun (Daireler + Tahakkuklar + Odemeler) birleştirilmesiyle
//  ortaya çıkan bir SORGU SONUCUDUR.
//
//  Böyle sınıflara "DTO" (Data Transfer Object) veya "projeksiyon" denir.
//  Veritabanındaki bir varlığı (entity) değil, bir SORUYA verilen cevabı
//  temsil ederler.
//
//  MSSQL KÖPRÜSÜ: bir VIEW ya da stored procedure'ün döndürdüğü sonuç
//  kümesini düşün. Kendi tablosu yoktur ama sütunları vardır.
//
//  Ekranda göreceğin satır bu:
//
//   Daire | Ev Sahibi     | Tahakkuk | Ödenen | Kalan  | Durum
//   ------+---------------+----------+--------+--------+---------
//   3     | Ahmet Yılmaz  |   750,00 | 750,00 |   0,00 | Ödedi
//   4     | Ayşe Demir    |   750,00 | 300,00 | 450,00 | Kısmi
//   5     | Mehmet Kaya   |   750,00 |   0,00 | 750,00 | Ödemedi
//
// ============================================================================

namespace ApartmanTakip.Modeller;

/// <summary>Bir dairenin belirli bir aydaki aidat durumu.</summary>
public class AyDurumu
{
    /// <summary>Daireler.Id — ödeme eklerken hangi daire olduğunu bilmek için.</summary>
    public int DaireId { get; set; }

    /// <summary>Dairenin kapı numarası.</summary>
    public string DaireNo { get; set; } = string.Empty;

    /// <summary>Daire sahibinin adı.</summary>
    public string SahipAdi { get; set; } = string.Empty;

    /// <summary>Bu ay için çıkarılan borç. Tahakkuk yapılmadıysa 0.</summary>
    public decimal Tahakkuk { get; set; }

    /// <summary>Bu ay için yapılan ödemelerin TOPLAMI.</summary>
    // Neden "toplam"? Çünkü bir daire aynı ayı parça parça ödeyebilir:
    // 300 TL bugün, 450 TL haftaya. SQL tarafında SUM() ile topluyoruz.
    public decimal Odenen { get; set; }

    /// <summary>Bu ay yapılan ödeme adedi. 0 ise hiç ödeme yapılmamış.</summary>
    public int OdemeSayisi { get; set; }

    // ------------------------------------------------------------------
    //  HESAPLANAN ÖZELLİKLER
    //  Bunlar veritabanından gelmez; yukarıdaki sayılardan türetilir.
    //  SQL'de de hesaplatabilirdik ama C# tarafında yapmak daha iyi:
    //  kural tek yerde durur ve değiştirmesi kolaydır.
    // ------------------------------------------------------------------

    /// <summary>Kalan borç. Fazla ödeme yapılmışsa negatif olur (alacak).</summary>
    public decimal Kalan => Tahakkuk - Odenen;

    /// <summary>Bu ay için borç çıkarılmış mı?</summary>
    public bool TahakkukVar => Tahakkuk > 0;

    /// <summary>
    /// Borç tamamen kapandı mı?
    /// </summary>
    // ★ PARA KARŞILAŞTIRMASI — Veritabani.cs'teki kurala dikkat:
    //   if (Kalan == 0)                 ✗ REAL'den gelen 0.0000001 yüzünden kaçabilir
    //   if (Kalan <= 0.005m)            ✓ "yarım kuruştan az" = kapandı say
    //
    // C'de float karşılaştırırken kullandığın epsilon mantığının aynısı.
    // 0.005 seçtik çünkü ekranda 2 haneye yuvarlıyoruz; bundan küçük bir
    // fark kullanıcıya zaten "0,00" olarak görünür.
    public bool Odendi => TahakkukVar && Kalan <= 0.005m;

    /// <summary>Kısmi ödeme yapılmış mı? (Bir şeyler ödemiş ama bitmemiş.)</summary>
    public bool KismiOdeme => TahakkukVar && Odenen > 0 && !Odendi;

    /// <summary>Ekranda gösterilecek durum metni.</summary>
    // switch ifadesi (switch expression) — C'deki switch/case'in ifade hâli.
    // Fark: C'de switch bir DEYİMDİR (statement), bir değer üretmez;
    // her case'de break yazman gerekir, unutursan alttakine düşer (fallthrough).
    // C#'ta bu yazım bir DEĞER ÜRETİR ve fallthrough diye bir şey yoktur.
    //
    // Okunuşu: yukarıdan aşağı ilk DOĞRU olan koşulun sağındaki değer döner.
    // "_" en sondaki "hiçbiri tutmazsa" durumudur (C'deki default).
    public string Durum => this switch
    {
        { TahakkukVar: false } => "Tahakkuk yok",
        { Odendi: true }       => "Ödedi",
        { KismiOdeme: true }   => "Kısmi ödeme",
        _                      => "Ödemedi"
    };
    // { TahakkukVar: false } yapısına "property pattern" denir:
    // "nesnenin TahakkukVar özelliği false mu?" diye sorar.
    // Uzun hâli şu olurdu:
    //     if (!TahakkukVar) return "Tahakkuk yok";
    //     else if (Odendi) return "Ödedi";
    //     ...
    // Aynı iş, daha az gürültü.
}
