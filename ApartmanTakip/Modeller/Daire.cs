// ============================================================================
//  Daire.cs  —  Bir apartman dairesini temsil eden model sınıfı
// ============================================================================
//
//  MODEL nedir?
//  Veritabanındaki bir tablo satırının C# tarafındaki karşılığıdır. SQL'den
//  gelen ham veriyi (sütunlar) programda taşınabilir tek bir nesneye çeviririz.
//  Böylece fonksiyonlar arasında 6 ayrı değişken yerine tek bir "Daire" gezdiririz.
//
//  C/C++ KÖPRÜSÜ:
//  Bu, C'deki  struct Daire { int id; char daireNo[20]; ... };  ile aynı fikirdir.
//  İki fark var:
//    1) C#'ta "class" heap'te yaşar ve referans (adres) ile taşınır — yani
//       Daire nesnesini bir fonksiyona verdiğinde kopyalanmaz, C'deki
//       "Daire*" (pointer) geçirmiş gibi olursun. Ama pointer aritmetiği yok,
//       ve free() çağırmana gerek yok: Garbage Collector işi bitince temizler.
//    2) Alanlara doğrudan "field" olarak değil, "property" olarak erişiriz.
//       Bunu birazdan açıklıyorum.
//
// ============================================================================

// "namespace" = kod dosyalarını isim çakışmasına karşı gruplayan kapsayıcı.
// C++'taki  namespace ApartmanTakip { ... }  ile birebir aynı mantık.
// Sondaki noktalı virgül "file-scoped namespace" demek: bu dosyadaki her şey
// bu namespace'in içinde, ekstra süslü parantez açmaya gerek yok.
namespace ApartmanTakip.Modeller;

/// <summary>
/// Apartmandaki tek bir daireyi temsil eder. Veritabanındaki "Daireler"
/// tablosunun bir satırına karşılık gelir.
/// </summary>
// Yukarıdaki /// ile başlayan bloğa "XML documentation comment" denir.
// Visual Studio / VS Code bunu okur ve sen başka bir dosyada "Daire" yazınca
// fare ile üstüne geldiğinde bu açıklamayı baloncukta gösterir. Bedavaya
// dokümantasyon — normal // yorumunda bu özellik yok.
public class Daire
{
    // ------------------------------------------------------------------
    //  PROPERTY (özellik) nedir?
    // ------------------------------------------------------------------
    //  Aşağıdaki  { get; set; }  yapısına "auto-property" denir.
    //  Derleyici arka planda senin için şunu üretir:
    //
    //      private int _id;                       // gizli alan (backing field)
    //      public  int  GetId()  { return _id; }  // okuyucu
    //      public  void SetId(int v) { _id = v; } // yazıcı
    //
    //  Yani C++'ta elle yazdığın getter/setter çiftini C# tek satıra indiriyor.
    //  Kullanırken metot gibi değil, düz değişken gibi yazarsın:
    //
    //      daire.Id = 5;              // set çalışır
    //      int x  = daire.Id;         // get çalışır
    //
    //  Neden düz "public int Id;" (field) yazmıyoruz da property kullanıyoruz?
    //  Çünkü ileride araya kural koymak istersen (örn. "tutar negatif olamaz")
    //  property'nin içini değiştirmen yeterli; onu kullanan hiçbir kodu
    //  değiştirmen gerekmez. Field'a sonradan kural ekleyemezsin.
    // ------------------------------------------------------------------

    /// <summary>
    /// Veritabanındaki birincil anahtar (PRIMARY KEY).
    /// Yeni bir daire oluştururken 0 bırakılır; INSERT sonrası SQLite'ın
    /// atadığı gerçek Id buraya yazılır.
    /// </summary>
    public int Id { get; set; }

    /// <summary>Dairenin kapı numarası. Örn: "1", "12", "A/3", "Dükkan 2".</summary>
    // Neden int değil de string (metin)?
    // Çünkü gerçek hayatta daire numarası her zaman sayı olmuyor: "A/3",
    // "Zemin", "Dükkan 2" gibi değerler olabilir. Sayıya çevirmeye
    // çalışsaydık bunlarda program patlardı.
    //
    //  = string.Empty  kısmına dikkat: buna "default value initializer" denir.
    //  Projede <Nullable>enable</Nullable> açık (csproj'a bak). Bu, C#'ın
    //  "bu değişken null olabilir mi?" diye takip etmesini sağlar. Bir string
    //  property'ye başlangıç değeri vermezsen derleyici "null kalabilir,
    //  sonra NullReferenceException alırsın" diye uyarır.
    //
    //  C/C++ KÖPRÜSÜ: null ≈ C'deki NULL pointer. Adresi olmayan bir
    //  pointer'ı dereference etmek nasıl segfault veriyorsa, C#'ta null bir
    //  nesnenin üyesine erişmek NullReferenceException fırlatır. Aradaki fark:
    //  C# bunu ÇALIŞMA ANINDA değil, DERLEME ANINDA yakalamaya çalışır.
    //  string.Empty ("" ile aynı şey) vererek "burası asla null olmayacak,
    //  en kötü boş metin olacak" garantisi veriyoruz.
    public string DaireNo { get; set; } = string.Empty;

    /// <summary>Dairenin bulunduğu kat. Zemin kat için 0, bodrum için negatif.</summary>
    public int KatNo { get; set; }

    /// <summary>Tapu sahibinin adı soyadı.</summary>
    public string SahipAdi { get; set; } = string.Empty;

    /// <summary>
    /// Dairede fiilen oturan kişi (kiracı). Sahibi oturuyorsa boş bırakılabilir.
    /// Aidatı genelde oturan öder, o yüzden ayrı tutuyoruz.
    /// </summary>
    public string OturanAdi { get; set; } = string.Empty;

    /// <summary>İletişim telefonu. Borç hatırlatması için lazım olacak.</summary>
    public string Telefon { get; set; } = string.Empty;

    /// <summary>
    /// Bu dairenin aylık aidat tutarı (TL).
    /// Daire başına ayrı tutuyoruz çünkü dükkanlar genelde farklı öder.
    /// </summary>
    // Para için "double" DEĞİL "decimal" kullanıyoruz. Bu C#'ta çok önemli bir
    // ayrım — sebebini Veritabani.cs içindeki "PARA BİRİMİ" notunda uzun uzun
    // anlattım, oraya mutlaka bak.
    public decimal AylikAidat { get; set; }

    /// <summary>
    /// Daire hâlâ takipte mi? Boş/kapalı daireleri silmek yerine pasife
    /// çekeriz ki geçmiş ödeme kayıtları kaybolmasın.
    /// </summary>
    // C#'ta bool ayrı bir tiptir ve SADECE true/false alır.
    // C/C++'taki gibi "0 = yanlış, 0 dışı = doğru" kuralı YOKTUR.
    //   if (5)      -> C'de çalışır, C#'ta DERLEME HATASI
    //   if (x = 5)  -> C'de sessizce atama yapar (klasik bug), C#'ta hata
    // Bu, C'deki en meşhur hatalardan birini C# tarafında imkansız kılıyor.
    //
    //  = true  demek: yeni bir Daire nesnesi oluşturulduğunda varsayılan
    //  olarak aktif olsun. (Yazmasaydık bool'un varsayılanı false olurdu.)
    public bool Aktif { get; set; } = true;

    // ------------------------------------------------------------------
    //  HESAPLANAN PROPERTY (computed property)
    // ------------------------------------------------------------------
    /// <summary>
    /// Listelerde göstermek için okunabilir etiket. Örn: "Daire 3 — Ahmet Yılmaz".
    /// </summary>
    // Buradaki fark: sadece "get" var, "set" yok. Yani bu property
    // veritabanında saklanmaz; her okunduğunda anında hesaplanır.
    //
    // "=>" işaretine "expression-bodied member" denir. Şunun kısa yazımıdır:
    //     public string Etiket { get { return $"Daire {DaireNo} — {...}"; } }
    //
    // "$" ile başlayan metne "string interpolation" denir. Süslü parantez
    // içindeki ifade metnin içine gömülür. C'deki printf("%s - %d", a, b)
    // yerine doğrudan $"{a} - {b}" yazıyorsun; hem daha okunaklı hem de
    // format belirteci (%s/%d) yanlış yazma riski yok.
    public string Etiket => $"Daire {DaireNo} — {GorunenAd}";

    /// <summary>
    /// Ekranda gösterilecek kişi adı: kiracı varsa kiracı, yoksa ev sahibi.
    /// </summary>
    // "??" operatörüne "null-coalescing" denir: soldaki null ise sağdakini ver.
    // Burada null yerine "boşluk" kontrolü yaptığımız için IsNullOrWhiteSpace
    // kullanıyoruz — bu metot hem null'ı, hem "", hem de "   " (sadece boşluk)
    // durumunu tek seferde yakalar.
    public string GorunenAd =>
        string.IsNullOrWhiteSpace(OturanAdi) ? SahipAdi : OturanAdi;
    //  Yukarıdaki  kosul ? aDegeri : bDegeri  yapısı "ternary operator".
    //  C ve C++'ta birebir aynı şekilde çalışır, yeni bir şey yok.
}
