// ============================================================================
//  RaporDeposu.cs  —  Birden fazla tabloyu birleştiren sorgular
// ============================================================================
//
//  Diğer depolar tek bir tabloyla ilgilenir (DaireDeposu -> Daireler).
//  Burası farklı: hiçbir tabloya ait değil, SORULARA ait.
//
//  "Ağustos 2026'da kim ödedi, kim ödemedi?" sorusunun cevabı üç tabloda
//  dağınık duruyor. Onu tek bir tabloya çevirmek bu dosyanın işi.
//
// ============================================================================

using ApartmanTakip.Modeller;

namespace ApartmanTakip.Veri;

/// <summary>Çok tablolu sorgular ve özet hesaplar.</summary>
public static class RaporDeposu
{
    /// <summary>
    /// Belirtilen ay için her dairenin durumunu (borç / ödenen / kalan) getirir.
    /// </summary>
    public static List<AyDurumu> AylikDurum(int yil, int ay)
    {
        var sonuc = new List<AyDurumu>();

        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        // ==================================================================
        //  ★★★ BU PROJENİN EN ÖNEMLİ SORGUSU ★★★
        //  Aşağıdaki açıklamaları satır satır oku, SQL bilgin burada
        //  tam olarak devreye giriyor.
        // ==================================================================
        komut.CommandText = $"""
            SELECT
                d.Id,
                d.DaireNo,
                d.SahipAdi,
                COALESCE(t.Tutar,        0) AS Tahakkuk,
                COALESCE(o.ToplamOdenen, 0) AS Odenen,
                COALESCE(o.OdemeSayisi,  0) AS OdemeSayisi
            FROM Daireler d

            LEFT JOIN Tahakkuklar t
                   ON t.DaireId = d.Id
                  AND t.Yil = $yil
                  AND t.Ay  = $ay

            LEFT JOIN (
                    SELECT DaireId,
                           SUM(Tutar) AS ToplamOdenen,
                           COUNT(*)   AS OdemeSayisi
                    FROM Odemeler
                    WHERE Yil = $yil AND Ay = $ay
                    GROUP BY DaireId
                 ) o
                   ON o.DaireId = d.Id

            WHERE d.Aktif = 1
               OR t.Id IS NOT NULL
               OR o.DaireId IS NOT NULL

            ORDER BY {Veritabani.DaireSiralamasi};
            """;

        // ------------------------------------------------------------------
        //  SORGUYU PARÇA PARÇA AÇALIM
        // ------------------------------------------------------------------
        //
        //  1) NEDEN "FROM Daireler" ile başlıyoruz?
        //     Çünkü listede HER daire görünmeli — ödemeyenler dahil.
        //     Hatta asıl ilgilendiğimiz onlar. Ödemeler tablosundan
        //     başlasaydık, hiç ödeme yapmamış daire sonuçta hiç çıkmazdı.
        //     Kural: raporun ana ekseni, "hepsi görünmeli" dediğin tablodur.
        //
        //  2) NEDEN "LEFT JOIN", düz "JOIN" değil?
        //     JOIN (yani INNER JOIN) sadece EŞLEŞENLERİ getirir.
        //     Tahakkuku olmayan bir daire eşleşmez ve listeden düşer.
        //     LEFT JOIN ise soldaki tablonun (Daireler) TÜM satırlarını
        //     korur; sağda eşleşme yoksa o sütunlara NULL koyar.
        //
        //         Daireler        Tahakkuklar (Ağustos)
        //         --------        ---------------------
        //         Daire 1   ----> 750 TL
        //         Daire 2   ----> 750 TL
        //         Daire 3   ----> (yok)  --> LEFT JOIN ile NULL olarak gelir
        //
        //     MSSQL'de birebir aynı davranır, yeni bir şey yok.
        //
        //  3) JOIN koşulundaki  AND t.Yil = $yil  neden WHERE'de değil?
        //     ★ Bu, LEFT JOIN'in en sık yapılan hatasıdır. Şöyle yazsaydık:
        //
        //         LEFT JOIN Tahakkuklar t ON t.DaireId = d.Id
        //         WHERE t.Yil = $yil AND t.Ay = $ay
        //
        //     WHERE, JOIN'den SONRA çalışır. Tahakkuku olmayan dairenin
        //     t.Yil değeri NULL'dur; "NULL = 2026" karşılaştırması ise
        //     true değil, NULL döner — yani satır elenir. Sonuç: LEFT JOIN
        //     sessizce INNER JOIN'e dönüşür ve ÖDEMEYENLER LİSTEDEN KAYBOLUR.
        //
        //     Filtreyi ON'a koyunca eleme JOIN sırasında yapılır ve soldaki
        //     satırlar korunur. Kural: LEFT JOIN'de SAĞ tabloya ait filtreler
        //     ON'a, SOL tabloya ait filtreler WHERE'e yazılır.
        //
        //  4) NEDEN ALT SORGU (subquery) var?
        //     Bir daire aynı ayı parça parça ödeyebilir -> birden çok satır.
        //     Odemeler'e doğrudan LEFT JOIN atsaydık daire satırı çoğalır,
        //     tahakkuk da her kopyada tekrar sayılırdı (klasik "fan-out"
        //     hatası: 750 TL borç, iki ödeme satırı yüzünden 1500 görünür).
        //
        //     Bu yüzden ödemeleri ÖNCE daire başına topluyoruz
        //     (GROUP BY DaireId), sonra bu tek satırlık özeti join'liyoruz.
        //     Tahakkuklar'da bu sorun yok çünkü UNIQUE (DaireId, Yil, Ay)
        //     kısıtı zaten en fazla bir satır olmasını garantiliyor.
        //
        //  5) COALESCE ne yapıyor?
        //     "İlk NULL olmayan değeri ver." Eşleşme olmayan yerlerde
        //     NULL yerine 0 koyuyoruz ki C# tarafında null kontrolü
        //     yapmak zorunda kalmayalım.
        //     MSSQL'deki ISNULL(x, 0) ile aynı iş — ama COALESCE standart
        //     SQL olduğu için her motorda çalışır, tercih edilmelidir.
        //
        //  6) WHERE'deki üçlü koşul neden var?
        //     Sadece "d.Aktif = 1" yazsaydık şu senaryo bozulurdu:
        //     Haziran'da aktif olan bir daire Ağustos'ta pasife alındı.
        //     Haziran raporuna baktığında o daire kaybolurdu — hâlbuki
        //     Haziran'da borcu vardı ve belki ödemişti. Geçmiş rapor
        //     değişmemelidir.
        //     Bu yüzden: "aktifse VEYA o ay tahakkuku varsa VEYA o ay
        //     ödemesi varsa listeye gir."
        // ------------------------------------------------------------------

        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            sonuc.Add(new AyDurumu
            {
                DaireId     = okuyucu.GetInt32(0),
                DaireNo     = okuyucu.GetString(1),
                SahipAdi    = okuyucu.GetString(2),
                Tahakkuk    = Veritabani.SayiyaPara(okuyucu.GetDouble(3)),
                Odenen      = Veritabani.SayiyaPara(okuyucu.GetDouble(4)),
                OdemeSayisi = okuyucu.GetInt32(5)
            });
        }

        return sonuc;
    }
}
