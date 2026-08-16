// ============================================================================
//  OdemeDeposu.cs  —  Tahsilat kayıtları
// ============================================================================
//
//  Bir ödeme İKİ tarih bilgisi taşır, karıştırma:
//
//      OdemeTarihi -> parayı fiilen ne zaman verdi   (2026-08-15)
//      Yil / Ay    -> hangi ayın borcuna sayılıyor   (2026 / 6)
//
//  Ağustos'ta gelip Haziran borcunu kapatan biri için ikisi farklıdır.
//  Baban "Haziran'ı kim ödemedi?" diye sorduğunda doğru cevabı alması için
//  bu ayrım şart.
//
// ============================================================================

using ApartmanTakip.Modeller;

namespace ApartmanTakip.Veri;

/// <summary>Odemeler tablosu üzerindeki işlemler.</summary>
public static class OdemeDeposu
{
    /// <summary>Yeni ödeme kaydeder ve oluşan Id'yi döndürür.</summary>
    public static int Ekle(Odeme odeme)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = """
            INSERT INTO Odemeler (DaireId, Yil, Ay, Tutar, OdemeTarihi, Aciklama)
            VALUES ($daireId, $yil, $ay, $tutar, $tarih, $aciklama);

            SELECT last_insert_rowid();
            """;

        komut.Parameters.AddWithValue("$daireId",  odeme.DaireId);
        komut.Parameters.AddWithValue("$yil",      odeme.Yil);
        komut.Parameters.AddWithValue("$ay",       odeme.Ay);
        komut.Parameters.AddWithValue("$tutar",    Veritabani.ParayaSayi(odeme.Tutar));
        // Tarihi 'YYYY-MM-DD' metnine çeviriyoruz — SQLite'ta tarih tipi yok.
        // Dönüşümü tek yerde (Veritabani.cs) tuttuğumuz için burada
        // biçim hatası yapma ihtimalimiz yok.
        komut.Parameters.AddWithValue("$tarih",    Veritabani.TariheMetin(odeme.OdemeTarihi));
        komut.Parameters.AddWithValue("$aciklama", odeme.Aciklama.Trim());

        return Convert.ToInt32(komut.ExecuteScalar()!);
    }

    /// <summary>Bir ödeme kaydını siler (yanlış girilmiş kayıtlar için).</summary>
    public static void Sil(int id)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = "DELETE FROM Odemeler WHERE Id = $id;";
        komut.Parameters.AddWithValue("$id", id);
        komut.ExecuteNonQuery();
    }

    /// <summary>
    /// Belirtilen daire ve ay için yapılmış ödemeleri getirir.
    /// Kısmi ödemeler yüzünden birden fazla olabilir.
    /// </summary>
    public static List<Odeme> DaireOdemeleri(int daireId, int yil, int ay)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = """
            SELECT o.Id, o.DaireId, o.Yil, o.Ay, o.Tutar, o.OdemeTarihi, o.Aciklama,
                   d.DaireNo, d.SahipAdi
            FROM Odemeler o
            JOIN Daireler d ON d.Id = o.DaireId
            WHERE o.DaireId = $daireId AND o.Yil = $yil AND o.Ay = $ay
            ORDER BY o.OdemeTarihi, o.Id;
            """;
        // ORDER BY OdemeTarihi -> tarih TEXT olduğu hâlde doğru sıralanır,
        // çünkü 'YYYY-MM-DD' biçiminde alfabetik sıra = kronolojik sıra.
        // İkinci ölçüt Id: aynı gün yapılan iki ödeme, girilme sırasında kalsın.

        komut.Parameters.AddWithValue("$daireId", daireId);
        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        return Oku(komut);
    }

    /// <summary>Belirtilen ayda yapılan tüm ödemeleri getirir.</summary>
    public static List<Odeme> Listele(int yil, int ay)
    {
        using var baglanti = Veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();

        komut.CommandText = $"""
            SELECT o.Id, o.DaireId, o.Yil, o.Ay, o.Tutar, o.OdemeTarihi, o.Aciklama,
                   d.DaireNo, d.SahipAdi
            FROM Odemeler o
            JOIN Daireler d ON d.Id = o.DaireId
            WHERE o.Yil = $yil AND o.Ay = $ay
            ORDER BY {Veritabani.DaireSiralamasi}, o.OdemeTarihi;
            """;

        komut.Parameters.AddWithValue("$yil", yil);
        komut.Parameters.AddWithValue("$ay", ay);

        return Oku(komut);
    }

    /// <summary>Komutu çalıştırıp satırları Odeme nesnelerine dönüştürür.</summary>
    // İki metot da aynı sütunları aynı sırayla seçiyor, o yüzden okuma
    // kodunu tek yerde topladık. Sütun eklersen sadece burayı ve iki
    // SELECT'i güncellersin.
    private static List<Odeme> Oku(Microsoft.Data.Sqlite.SqliteCommand komut)
    {
        var sonuc = new List<Odeme>();

        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            sonuc.Add(new Odeme
            {
                //  0=Id 1=DaireId 2=Yil 3=Ay 4=Tutar
                //  5=OdemeTarihi 6=Aciklama 7=DaireNo 8=SahipAdi
                Id          = okuyucu.GetInt32(0),
                DaireId     = okuyucu.GetInt32(1),
                Yil         = okuyucu.GetInt32(2),
                Ay          = okuyucu.GetInt32(3),
                Tutar       = Veritabani.SayiyaPara(okuyucu.GetDouble(4)),
                OdemeTarihi = Veritabani.MetinTarih(okuyucu.GetString(5)),
                Aciklama    = okuyucu.GetString(6),
                DaireNo     = okuyucu.GetString(7),
                OdeyenAd    = okuyucu.GetString(8)
            });
        }

        return sonuc;
    }
}
