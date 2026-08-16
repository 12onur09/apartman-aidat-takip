// ============================================================================
//  Gider.cs  —  Apartmanın kasadan yaptığı harcamalar
// ============================================================================
//
//  Buraya kadar daire BORÇLARINI (tahakkuk) ve TAHSİLATLARI (ödeme) modelledik.
//  Bu dosya paranın çıkış tarafı: kapıcı maaşı, elektrik, asansör bakımı...
//
//  Böylece kasa hesabı tam olarak kapanıyor:
//
//      KASA = toplam ödeme (giren)  −  toplam gider (çıkan)
//
//  Baban "kasada ne kadar var?" diye sorduğunda tek bir SQL ile cevap alacağız.
//
// ============================================================================

namespace ApartmanTakip.Modeller;

/// <summary>
/// Apartman kasasından yapılan tek bir harcama.
/// Veritabanındaki "Giderler" tablosunun bir satırıdır.
/// </summary>
public class Gider
{
    /// <summary>Birincil anahtar.</summary>
    public int Id { get; set; }

    /// <summary>Harcamanın yapıldığı tarih.</summary>
    public DateTime Tarih { get; set; } = DateTime.Today;

    /// <summary>Harcama türü. Örn: "Kapıcı Maaşı", "Elektrik", "Asansör Bakım".</summary>
    // Neden ayrı bir "Kategoriler" tablosu açıp FK vermedik?
    // Verebilirdik ve "normalizasyon" açısından daha doğru olurdu. Ama:
    //   • Tek kullanıcılı, küçük bir uygulama.
    //   • Baban kategori yönetmek için ayrı bir ekranla uğraşmasın.
    //   • Hazır kategorileri bir açılır listede (ComboBox) sunacağız, ama
    //     istediğinde kendi metnini de yazabilecek.
    // Bu bilinçli bir sadeleştirme. Mühendislikte buna "over-engineering'den
    // kaçınmak" denir: doğru çözüm her zaman en normalize olan değil,
    // problemin boyuna uyan çözümdür.
    public string Kategori { get; set; } = string.Empty;

    /// <summary>Harcamanın detayı. Örn: "Ağustos ayı, 2 kat boya dahil".</summary>
    public string Aciklama { get; set; } = string.Empty;

    /// <summary>Harcanan tutar (TL). Her zaman pozitif tutulur.</summary>
    // Gideri negatif sayı olarak saklamıyoruz (örn: -750). Neden?
    // Çünkü o zaman her ekranda "eksi mi göstereyim, mutlak değerini mi?"
    // diye karar vermek gerekir ve bir yerde işareti ters çevirmeyi unutursun.
    // Bunun yerine: tutar hep pozitif, "bu bir çıkıştır" bilgisi tablonun
    // KENDİSİNDE saklı. Kasa hesabında çıkarma işlemini tek bir yerde yaparız.
    public decimal Tutar { get; set; }

    /// <summary>
    /// Sık kullanılan gider kategorileri. Ekrandaki açılır listeyi doldurmak için.
    /// </summary>
    // Tahakkuk.AyAdlari'ndaki gibi static readonly — sınıfa ait tek kopya,
    // sonradan yeni bir dizi atanamaz.
    public static readonly string[] HazirKategoriler =
    {
        "Kapıcı Maaşı",
        "Elektrik",
        "Su",
        "Doğalgaz",
        "Asansör Bakım",
        "Temizlik Malzemesi",
        "Bahçe / Peyzaj",
        "Tamir / Onarım",
        "Sigorta",
        "Diğer"
    };
}
