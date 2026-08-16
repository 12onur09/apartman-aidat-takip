# Dersler — Bu Proje Nasıl Kuruldu

Bu dosya, projenin sıfırdan buraya nasıl geldiğini adım adım anlatır.
Amaç sadece "ne yapıldı"yı değil, **"neden öyle yapıldı"**yı da göstermek.

Hedef kitle: C, C++ ve MSSQL bilen, C# öğrenen biri.
Her yeni kavram bildiğin bir şeyle karşılaştırılarak anlatılıyor.

---

## İçindekiler

1. [Adım 0 — Ortam tespiti ve teknoloji seçimi](#adım-0--ortam-tespiti-ve-teknoloji-seçimi)
2. [Adım 1 — Proje iskeletini kurmak](#adım-1--proje-iskeletini-kurmak)
3. [Adım 2 — Katmanlı mimari](#adım-2--katmanlı-mimari)
4. [Adım 3 — Model sınıfları](#adım-3--model-sınıfları)
5. [Adım 4 — Veritabanı şeması](#adım-4--veritabanı-şeması)
6. [Adım 5 — Veri erişim katmanı](#adım-5--veri-erişim-katmanı)
7. [Adım 6 — Git ve GitHub](#adım-6--git-ve-github)
8. [C# ↔ C/C++ hızlı karşılaştırma](#c--cc-hızlı-karşılaştırma)
9. [MSSQL ↔ SQLite hızlı karşılaştırma](#mssql--sqlite-hızlı-karşılaştırma)

---

## Adım 0 — Ortam tespiti ve teknoloji seçimi

Kod yazmadan önce makinede ne olduğuna baktık:

```powershell
dotnet --list-sdks     # .NET 8 ve .NET 10 kurulu
sqllocaldb info        # SQL Server yok
```

Bu iki sonuç bütün teknoloji seçimini belirledi.

### Neden C#?

Bildiğin diller C, C++ ve MSSQL. C# bunların kesişiminde duruyor:

- Sözdizimi C ailesinden — süslü parantez, `if/for/while`, tipler, `//` yorumlar.
  İlk gün yazdığın kodun %70'i sana tanıdık gelecek.
- Bellek yönetimi yok. `malloc`/`free`, `new`/`delete`, dangling pointer,
  bellek sızıntısı — bunların hiçbiriyle uğraşmayacaksın. Garbage Collector
  (çöp toplayıcı) kullanılmayan nesneleri kendisi temizler.
- Windows masaüstü uygulaması yazmanın en kısa yolu. Arayüz kütüphanesi
  (WinForms) .NET ile birlikte hazır geliyor, ayrıca bir şey kurmuyorsun.

### Neden SQLite, MSSQL değil?

MSSQL'i biliyorsun ama makinede kurulu değildi. Kurmanın maliyeti:

| | SQL Server Express | SQLite |
|---|---|---|
| İndirme | ~700 MB | 0 — pakete gömülü |
| Kurulum | Sihirbaz, servis, port | Yok |
| Babanın PC'sine | Ayrıca kurulum gerekli | Sadece exe'yi kopyala |
| Arka planda | Windows servisi çalışır | Hiçbir şey çalışmaz |
| Yedek alma | Backup komutu / job | **Dosyayı kopyala** |
| Veri | Sunucuda | `aidat.db` adlı tek dosya |

Tek kullanıcılı, 20 daireli bir uygulama için SQL Server bir tankla markete
gitmek olurdu. Ve en önemlisi: **SQL bilgin aynen geçerli.** SELECT, INSERT,
UPDATE, DELETE, JOIN, GROUP BY, HAVING, alt sorgular, CTE — hepsi çalışıyor.
Farklar listesi bu dosyanın sonunda.

### Neden WinForms, WPF değil?

WPF daha modern görünüyor ama arayüzü XAML denen ayrı bir işaretleme diliyle
yazıyorsun ve "MVVM" adlı bir mimari kalıbı öğrenmen gerekiyor. İki yeni şey
birden. WinForms'ta ise butonu sürükleyip bırakıyorsun, çift tıklıyorsun, açılan
metodun içine kodunu yazıyorsun. Kod ile ekran arasındaki bağ apaçık.

Babanın kullanacağı ekranlar sade olacak — WPF'in getireceği görsel zarafete
ihtiyaç yok, öğrenme maliyetine ise hiç gerek yok.

---

## Adım 1 — Proje iskeletini kurmak

```bash
dotnet new winforms --name ApartmanTakip --framework net8.0
dotnet new sln --name ApartmanTakip --format sln
dotnet sln ApartmanTakip.sln add ApartmanTakip/ApartmanTakip.csproj
dotnet add ApartmanTakip/ApartmanTakip.csproj package Microsoft.Data.Sqlite
```

### Bu dört komut ne yaptı?

**`.csproj` — proje dosyası.** C/C++'taki `Makefile` veya `CMakeLists.txt`
karşılığı. Neyin nasıl derleneceğini anlatır:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>          <!-- Konsol penceresi açma -->
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>              <!-- null takibini aç -->
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.11" />
  </ItemGroup>
</Project>
```

Makefile'dan en büyük farkı: **hangi dosyaların derleneceğini yazmıyorsun.**
Klasördeki bütün `.cs` dosyaları otomatik dahil edilir. Yeni dosya eklediğinde
proje dosyasına dokunmana gerek yok.

**`.sln` — çözüm dosyası.** Birden fazla projeyi bir arada tutan kapsayıcı.
Şu an tek projemiz var, yani şart değil; ama ileride "ApartmanTakip.Testler"
diye bir test projesi eklersek ikisini birlikte açmayı sağlar.

**`PackageReference`** — bağımlılık bildirimi. C++'ta bir kütüphane
kullanmak için header'ı indirir, include yolunu ayarlar, `.lib` dosyasını
linker'a verirdin. C#'ta tek satır yazıyorsun; `dotnet build` paketi
nuget.org'dan indirip bağlıyor. Bu yüzden `packages/` klasörünü
`.gitignore`'a koyduk — `.csproj`'daki isim ve sürüm bilgisi yeterli,
paketleri depoya koymaya gerek yok.

### `ImplicitUsings` nedir?

Açık olduğunda, `System`, `System.Collections.Generic`, `System.Linq` gibi
en sık kullanılan isim alanları her dosyaya otomatik eklenir. Bu yüzden
`List<Daire>` yazarken dosyanın başına `using System.Collections.Generic;`
yazmadık — zaten oradaydı.

---

## Adım 2 — Katmanlı mimari

Klasör yapısını rastgele seçmedik:

```
ApartmanTakip/
├── Modeller/     ← Veriyi TAŞIYAN sınıflar. Mantık yok, SQL yok.
├── Veri/         ← SQL'in yaşadığı tek yer.
└── (Formlar)     ← Arayüz. Buradan asla SQL yazılmaz.
```

Bağımlılık yönü **tek yönlüdür**:

```
Formlar  ──►  Veri  ──►  SQLite
   │           │
   └───────────┴──►  Modeller
```

Formlar `Veri`'yi tanır ama `Veri` formları **tanımaz**. Neden bu kadar katıyız?

**1. Sorgunun nerede olduğunu bilirsin.** "Daire listesi neden yanlış
sıralanıyor?" sorusunun cevabı tek bir dosyada: `Veri/DaireDeposu.cs`.
Beş forma dağılmış SQL'i aramaya çalışmazsın.

**2. Kod tekrarı olmaz.** Aynı sorguyu iki ekranda kullanacaksan iki kez
yazmazsın. İki kez yazarsan birini düzeltip diğerini unutursun — bu bir
"ne zaman" meselesidir, "olur mu" meselesi değil.

**3. Motoru değiştirebilirsin.** Yarın MSSQL'e geçmek istersen sadece
`Veri/` klasörünü değiştirirsin. Arayüzün tek satırına dokunmazsın.

Bu ayrımın adı **separation of concerns** (ilgi alanlarının ayrılması).
C'de de yaparsın aslında: `.h` dosyasına arayüzü, `.c` dosyasına
uygulamayı koyarsın. Aynı fikrin daha büyük ölçekli hâli.

---

## Adım 3 — Model sınıfları

Dosyalar: `Modeller/Daire.cs`, `Tahakkuk.cs`, `Odeme.cs`, `Gider.cs`

Model = veritabanı tablosunun bir satırının C# karşılığı. Fonksiyonlar
arasında 8 ayrı değişken taşımak yerine tek bir nesne taşırsın.

### `class` — C'deki `struct`'ın büyümüş hâli

```csharp
public class Daire
{
    public int    Id      { get; set; }
    public string DaireNo { get; set; } = string.Empty;
}
```

C'de yazacağın karşılığı:

```c
struct Daire {
    int  id;
    char daireNo[32];
};
```

**Kritik fark: class heap'te yaşar ve referansla taşınır.**

```csharp
void Degistir(Daire d) { d.KatNo = 5; }

var daire = new Daire { KatNo = 1 };
Degistir(daire);
// daire.KatNo artık 5 — ÇÜNKÜ kopyalanmadı!
```

C'de bu davranışı almak için `void Degistir(struct Daire *d)` yazman
gerekirdi. C#'ta `class` her zaman böyle çalışır — sanki her yerde otomatik
pointer geçiriyorsun gibi. Ama pointer aritmetiği yok, `->` yok, `free()` yok.

> Değer semantiği (kopyalanan tip) istiyorsan C#'ta `struct` anahtar kelimesi
> de var ve o gerçekten C'deki gibi kopyalanır. Modeller için `class` doğru
> tercih çünkü nesneler büyük ve sürekli kopyalanmalarını istemiyoruz.

### `{ get; set; }` — property

```csharp
public int Id { get; set; }
```

Derleyici arka planda şunu üretir:

```csharp
private int _id;
public  int  get_Id()        { return _id; }
public  void set_Id(int v)   { _id = v; }
```

Yani C++'ta elle yazdığın getter/setter çifti. Ama kullanırken metot gibi
değil, düz değişken gibi yazarsın:

```csharp
daire.Id = 5;        // set_Id(5) çalışır
int x = daire.Id;    // get_Id() çalışır
```

**Neden düz `public int Id;` (field) değil?** Çünkü ileride araya kural
koymak istersen (`if (value < 0) throw ...`) property'nin içini
değiştirirsin ve onu kullanan hiçbir kodu değiştirmen gerekmez. Field'a
sonradan kural ekleyemezsin — eklersen bütün çağıran kodu kırarsın.

### Hesaplanan property

```csharp
public string Etiket => $"Daire {DaireNo} — {GorunenAd}";
```

`set` yok, sadece `get`. Veritabanında saklanmaz, her okunduğunda
hesaplanır. `$"..."` yapısına **string interpolation** denir:

```c
printf("%s - %d", ad, no);        // C
```
```csharp
$"{ad} - {no}"                     // C#
```

Format belirteci (`%s`/`%d`) yazmıyorsun, dolayısıyla yanlış yazma riski yok.

### `string DaireNo { get; set; } = string.Empty;` — nullable

Projede `<Nullable>enable</Nullable>` açık. Bu, C#'ın **"bu değişken null
olabilir mi?"** sorusunu derleme anında takip etmesini sağlar.

`null` ≈ C'deki `NULL` pointer. Dereference edersen C'de segfault alırsın,
C#'ta `NullReferenceException` fırlar. Fark: C# bunu **derleme anında**
yakalamaya çalışır.

```csharp
string  ad;   // null OLAMAZ  — başlangıç değeri vermezsen derleyici uyarır
string? ad;   // null OLABİLİR — kullanmadan önce kontrol etmen istenir
```

`= string.Empty` yazarak "burası asla null olmayacak, en kötü boş metin
olacak" garantisini veriyoruz. Bu yüzden kodun hiçbir yerinde
`if (daire.SahipAdi != null)` kontrolü görmeyeceksin — gerek yok.

### `bool` C'deki gibi değil

```csharp
if (5)          // DERLEME HATASI — C'de çalışırdı
if (x = 5)      // DERLEME HATASI — C'nin klasik bug'ı, C#'ta imkansız
```

C#'ta `bool` sadece `true`/`false` alır, sayıya çevrilmez. C'nin en meşhur
hata kaynaklarından biri dilin seviyesinde kapatılmış.

### Tasarım kararı: neden `Tahakkuklar` tablosu var?

Bu, projedeki en önemli tasarım kararı. Borcu şöyle hesaplamak cazip gelir:

```
borç = (geçen ay sayısı × aylık aidat) − ödenenler     ❌ YANLIŞ
```

Bu formül gerçek hayatta çöker:

- Aidat yıl içinde zamlanır (Ocak 500 TL, Temmuz 750 TL)
- Daire yıl ortasında boşalıp dolar
- Çatı tamiri için tek seferlik 2000 TL ek toplama olur
- Yönetim bir daireyi bir ay muaf tutar

Bunun yerine her ayın borcunu **ayrı bir satır** olarak yazıyoruz:

```
TAHAKKUK = borç doğdu    (Ağustos geldi, 3 no'lu daire 750 TL borçlandı)
ÖDEME    = borç kapandı  (3 no'lu daire 750 TL yatırdı)

BORÇ = SUM(Tahakkuklar.Tutar) − SUM(Odemeler.Tutar)
```

Yukarıdaki dört durumun hepsi bu modelde doğal çözülüyor, ve **geçmişe
dönük "o ay ne kadardı?" sorusunun cevabı kayıtlarda duruyor.**

Muhasebede bu yaklaşıma **ledger** (defter) denir: veriyi silip
güncellemek yerine olayları sırayla yazarsın.

### İkinci karar: `decimal`, `double` değil

C#'ta ondalık için üç tip var: `float`, `double`, `decimal`.
**Para için her zaman `decimal`.**

`float` ve `double`, C'dekiyle aynı IEEE-754 ikili kayan nokta tipleri.
İkili tabanda `0.1` tam olarak yazılamaz — onluk tabanda `1/3`'ü
yazamadığın gibi:

```csharp
double a = 0.1 + 0.2;     // 0.30000000000000004
a == 0.3                  // false!
```

20 daireden 750.10 TL toplarsın, ekranda 15002.00 yerine 15001.99 yazar,
baban sana "hesap tutmuyor" der.

`decimal` **onluk tabanda** çalışır (128 bit, 28-29 anlamlı basamak).
`0.1`'i tam saklar. Karşılığında `double`'dan yavaş — ama 20 daireyle
uğraşıyoruz, doğruluk hızdan çok daha değerli.

```csharp
decimal x = 750.50m;   // sonundaki "m" şart (m = money)
decimal y = 750.50;    // HATA — derleyici bunu double sanar
```

**SQLite tarafı:** SQLite'ta `DECIMAL` tipi yok. `REAL` olarak saklıyoruz.
Hassasiyeti ~15-17 anlamlı basamak; apartman aidatı en fazla altı haneli,
yani hata payı 0.0000001 TL mertebesinde. Okurken `Math.Round(..., 2)` ile
temizliyoruz.

**Tek kural:** para karşılaştırırken asla `==` kullanma.

```csharp
if (borc == 0)                  // ❌ 0.0000001 kalabilir
if (Math.Abs(borc) < 0.01m)     // ✅ "1 kuruştan az"
```

C'de float karşılaştırırken uyguladığın epsilon kuralının aynısı.

---

## Adım 4 — Veritabanı şeması

Dosya: `Veri/Veritabani.cs`

### Veritabanı nerede duruyor?

```csharp
public static string Klasor => Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    "ApartmanTakip");
```

→ `C:\Users\<kullanıcı>\Belgeler\ApartmanTakip\aidat.db`

Üç seçenek vardı:

| Yer | Sorun |
|---|---|
| `.exe`'nin yanında | Program Files'a kurulursa yazma izni yok, patlar |
| `%APPDATA%` | Güvenli ama baban o klasörü asla bulamaz |
| **Belgeler** | ✅ Hem yazılabilir hem baban bulabilir |

Yedek alması da kolay: o klasörü USB'ye kopyala, bitti. Tek dosya olmanın
güzelliği bu.

`Path.Combine` kullanıyoruz, elle `klasor + "\\" + dosya` yazmıyoruz —
ayıraçları doğru koyar, çift ayıraç gibi hataları önler.

### `using` — aynı kelime, iki farklı anlam

Bu, C#'ta ilk başta en çok kafa karıştıran şeylerden biri.

**1) Dosya başında — `#include` gibi ama değil:**

```csharp
using Microsoft.Data.Sqlite;
```

`#include` dosyanın metnini kopyalar (preprocessor işi). C#'taki `using`
**hiçbir şey kopyalamaz**; sadece "bu isim alanındaki sınıfları tam adını
yazmadan kullanabilirim" der. Derlenen çıktıyı değiştirmez, sadece yazım
kolaylığı.

**2) Kod içinde — RAII:**

```csharp
using var baglanti = Veritabani.BaglantiAc();
```

Blok bittiğinde `Dispose()` **otomatik** çağrılır — hata fırlatılsa bile,
erken `return` yapılsa bile. Şunun kısa yazımı:

```csharp
var baglanti = Veritabani.BaglantiAc();
try     { ... }
finally { baglanti.Dispose(); }
```

**C++ köprüsü: bu tam olarak RAII.** Stack'teki nesnenin destructor'ı
kapsam bitince nasıl çalışıyorsa, `using` de öyle çalışır.

**Neden gerekli?** Garbage Collector belleği temizler ama dosya
tutamaçlarını, veritabanı bağlantılarını, soketleri ne zaman bırakacağını
bilmez — hatta hiç bırakmayabilir. `using` bunu unutmana engel olur.

### `PRAGMA foreign_keys = ON` — atlanırsa veri sessizce bozulur

```csharp
pragma.CommandText = "PRAGMA foreign_keys = ON;";
```

**SQLite'ta foreign key kısıtları varsayılan olarak KAPALIDIR.** Geriye
dönük uyumluluk için alınmış tarihsel bir karar.

Açmazsan olmayan bir `DaireId`'ye tahakkuk ekleyebilirsin ve veritabanı hiç
itiraz etmez. `ON DELETE CASCADE` de çalışmaz. Sessizce bozuk veri birikir.

**Ve bu ayar her bağlantı için ayrı ayrı çalıştırılmalıdır** — dosyaya bir
kez yazılıp kalıcı olan bir ayar değildir. Bu yüzden `BaglantiAc()`
metodunun içine gömdük; artık unutmak imkansız.

MSSQL'den gelenlerin en sık düştüğü tuzak budur.

### Şema

```sql
CREATE TABLE IF NOT EXISTS Daireler (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    DaireNo     TEXT    NOT NULL UNIQUE,
    KatNo       INTEGER NOT NULL DEFAULT 0,
    SahipAdi    TEXT    NOT NULL DEFAULT '',
    Telefon     TEXT    NOT NULL DEFAULT '',
    AylikAidat  REAL    NOT NULL DEFAULT 0,
    Aktif       INTEGER NOT NULL DEFAULT 1
);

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
```

Dikkat edilecek noktalar:

**`CREATE TABLE IF NOT EXISTS`** — MSSQL'deki
`IF NOT EXISTS (SELECT * FROM sys.tables ...)` kalıbının tek satırlık hâli.
Uygulama her açılışta çalıştırır; tablo varsa sessizce atlar.

**`UNIQUE (DaireId, Yil, Ay)`** — bileşik benzersizlik. Aynı daireye aynı ay
için iki kez borç çıkarılmasını engeller. Baban "Ağustos tahakkuku oluştur"a
iki kez bassa bile borçlar ikiye katlanmaz.

> Bu kuralı C# tarafında "önce SELECT ile var mı diye bak" şeklinde de
> yazabilirdik. Ama veritabanına yaptırmak **her zaman** daha sağlamdır:
> arayüzde bir yerden atlarsın, veritabanı asla atlamaz.

**`Odemeler` tablosunda UNIQUE yok** — bilerek. Bir daire aynı ayın borcunu
parça parça ödeyebilir (300 TL bugün, 450 TL haftaya).

**Tarih `TEXT` olarak, `'YYYY-MM-DD'` biçiminde.** SQLite'ta tarih tipi yok.
Bu biçimi seçmemizin sebebi: **ISO-8601'de alfabetik sıralama = kronolojik
sıralama.**

```
'2026-01-05' < '2026-08-15'    ✅ metin karşılaştırması, doğru sonuç
'15.08.2026' < '05.01.2026'    ❌ Türkçe biçimde sıralama bozulur
```

Yani `ORDER BY OdemeTarihi` hiçbir çevirme yapmadan doğru çalışıyor.

### Tip dönüşümleri tek yerde

```csharp
public static string   TariheMetin(DateTime t) => t.ToString("yyyy-MM-dd");
public static DateTime MetinTarih(string m)    => DateTime.ParseExact(...);
public static double   ParayaSayi(decimal t)   => (double)t;
public static decimal  SayiyaPara(double s)    => Math.Round((decimal)s, 2);
```

Bu dört metot kodun her yerine dağıtılmadı, tek dosyada toplandı. Biçim
değiştirmek gerekirse tek yer düzenlenir. Buna **Single Source of Truth**
(tek doğruluk kaynağı) denir.

İki incelik:

**`"yyyy-MM-dd"` içindeki büyük `MM`** — `MM` ay, `mm` **dakika** demektir.
Karıştırmak sessizce yanlış veri üretir.

**`CultureInfo.InvariantCulture`** — Windows'un dili Türkçe olduğu için
varsayılan kültürde tarih biçimi `gg.AA.yyyy`, ondalık ayırıcı ise virgül.
InvariantCulture demezsen **program çalıştığı makinenin diline göre farklı
davranır.** Bu, çok can yakan ve bulması zor bir hata sınıfıdır.

---

## Adım 5 — Veri erişim katmanı

Dosya: `Veri/DaireDeposu.cs`

### Depo (Repository) deseni

Bir tabloya ait tüm SQL'i tek sınıfta topluyoruz. Metotlar:

```csharp
List<Daire> Listele(bool sadeceAktif = true)
Daire?      Getir(int id)
int         Ekle(Daire daire)      // yeni Id'yi döndürür
void        Guncelle(Daire daire)
void        Sil(int id)
void        PasifeAl(int id)
```

`List<Daire>` — C++'taki `std::vector<Daire>`. Köşeli parantez içindeki
tipe **generic parametre** denir; içine yanlışlıkla bir `Gider` koyamazsın,
derleyici engeller.

`bool sadeceAktif = true` — varsayılan parametre. C++'taki ile birebir aynı.

### ⚠️ Parametreli sorgu — en önemli güvenlik kuralı

```csharp
komut.CommandText = """
    INSERT INTO Daireler (DaireNo, SahipAdi)
    VALUES ($daireNo, $sahipAdi);
    """;
komut.Parameters.AddWithValue("$daireNo",  daire.DaireNo.Trim());
komut.Parameters.AddWithValue("$sahipAdi", daire.SahipAdi.Trim());
```

**Asla yapılmayacak olan:**

```csharp
komut.CommandText = "INSERT INTO Daireler (SahipAdi) VALUES ('"
                    + daire.SahipAdi + "')";     // ❌❌❌
```

Kullanıcı ad alanına şunu yazarsa:

```
Ali'); DROP TABLE Daireler; --
```

Oluşan metin:

```sql
INSERT INTO Daireler (SahipAdi) VALUES ('Ali'); DROP TABLE Daireler; --')
```

Veritabanı bunu **iki ayrı komut** olarak görür ve tablonu siler.

Parametre kullandığında bu **imkansızdır**. Çünkü değer, SQL metninin bir
parçası olarak gönderilmez. Sorgu ve veri **ayrı kanallardan** gider;
veritabanı `$sahipAdi` yerine geleni ne olursa olsun "düz bir değer" olarak
işler, asla kod olarak yorumlamaz.

**C köprüsü:** bu tam olarak şu farkın aynısı:

```c
printf(kullaniciGirdisi);         // ❌ kullanıcı "%n" yazıp belleğe yazabilir
printf("%s", kullaniciGirdisi);   // ✅ girdi sadece veri
```

> **"Ama bunu sadece babam kullanacak, saldırgan yok ki?"**
>
> Doğru — ama injection'ın ikinci yüzü var: **kaza.** Baban ad alanına
> `Ali'nin dairesi` yazsa, o tek tırnak SQL'i bozar ve program hata verir.
> Yani güvenliği bir kenara bıraksan bile, sırf **doğru çalışsın** diye
> parametre kullanmak zorundasın.

SQLite'ta yer tutucu öneki `$`, `@` veya `:` olabilir. MSSQL'de sadece `@`.
Biz tutarlılık için hep `$` kullanıyoruz.

### Okuma: `ExecuteReader`

```csharp
using var okuyucu = komut.ExecuteReader();
while (okuyucu.Read())
{
    sonuc.Add(SatiriDaireyeCevir(okuyucu));
}
```

`ExecuteReader` satır satır ilerleyen bir imleç (cursor) döndürür — tüm
sonucu belleğe birden yüklemez. MSSQL'deki `SqlDataReader` ile aynı.

`Read()` bir sonraki satıra geçer, satır varsa `true` döner. C'deki
`while (fgets(...) != NULL)` ile aynı ritim.

### Üç çalıştırma metodu

| Metot | Ne zaman | Döndürdüğü |
|---|---|---|
| `ExecuteNonQuery()` | INSERT / UPDATE / DELETE / CREATE | Etkilenen satır sayısı |
| `ExecuteScalar()` | Tek değer (COUNT, SUM, son Id) | İlk satırın ilk sütunu |
| `ExecuteReader()` | Çok satır okuma | Satır imleci |

### `last_insert_rowid()` ve bir tip tuzağı

```csharp
var yeniId = komut.ExecuteScalar();
return Convert.ToInt32(yeniId!);
```

`last_insert_rowid()` — MSSQL'deki `SCOPE_IDENTITY()` karşılığı.

**Neden `(int)yeniId` değil de `Convert.ToInt32`?** Çünkü SQLite bunu 64
bitlik `long` olarak döndürür. `object` içindeki bir `long`'u doğrudan
`(int)` diye cast edersen `InvalidCastException` alırsın — C#'ta **unboxing**
(kutudan çıkarma) tipin birebir aynı olmasını ister, otomatik daraltma
yapmaz. `Convert.ToInt32` ise gerçek bir dönüşüm yapar.

Bu, C'den gelenlerin sık düştüğü bir tuzak: C'de `(int)someLong` sessizce
çalışır, C#'ta `object` üzerinden yapılırsa çalışmaz.

### `Daire?` — null dönebilen metot

```csharp
public static Daire? Getir(int id)
```

Soru işareti "bu metot null döndürebilir" demek. Çağıran taraf kontrol
yapmadan kullanmaya kalkarsa **derleyici uyarır**.

C'de `Daire* bul()` yazsan, NULL dönebileceği bilgisi sadece
dokümantasyonda kalırdı; unutup dereference edersen segfault. C#'ta bu
bilgi **tip sisteminin parçası.**

### Sıralamadaki incelik

```sql
ORDER BY CAST(DaireNo AS INTEGER), DaireNo
```

`DaireNo` bir metin sütunu (çünkü `"A/3"` gibi değerler olabiliyor). Metin
olarak sıralarsan: `1, 10, 11, 2, 3` — çünkü alfabetik olarak `"10" < "2"`.

Çözüm: önce sayıya çevirip ona göre sırala. `CAST('A/3' AS INTEGER)` SQLite'ta
sessizce `0` döner. İkinci ölçüt olarak ham `DaireNo` koyduk ki 0'a düşenler
kendi aralarında alfabetik sıralansın.

> **Davranış farkı:** MSSQL'de `CAST('A/3' AS INTEGER)` **hata fırlatır**,
> SQLite sessizce 0 döner. İki motor arasında dikkat edilmesi gereken bir nokta.

### `SELECT *` neden kullanmadık?

```csharp
Id = okuyucu.GetInt32(0),
DaireNo = okuyucu.GetString(1),
```

Bu sayılar sütun sıra numaraları. SELECT'te yazdığımız sıraya bağlılar.
`SELECT *` kullansaydık sıra **tablo şemasına** bağlı olurdu ve
kontrolümüzden çıkardı — biri tabloya ortadan bir sütun eklese, program
hata vermeden **yanlış veri okurdu** (telefonu isim sanmak gibi).

Sütunları açıkça yazınca sıra bizim elimizde.

### Soft delete

```csharp
public static void PasifeAl(int id)   // UPDATE Daireler SET Aktif = 0
```

Satırı silmek yerine bayrağı kapatıyoruz. Muhasebe verisinde neredeyse her
zaman doğru tercih budur — **geçmiş yıl raporları bozulmasın diye.**

`Sil()` metodu da var ama `ON DELETE CASCADE` yüzünden o dairenin tüm
tahakkuk ve ödeme geçmişini de siler. Dokümantasyonunda bu uyarı yazılı.

---

## Adım 6 — Git ve GitHub

```bash
git init -b main
git add -A
git commit -F mesaj.txt
```

### `.gitignore` — neyi takip ETMEYECEĞİZ

Temel kural: **üretilebilen hiçbir şeyi depoya koyma.**

| Desen | Neden hariç |
|---|---|
| `bin/`, `obj/` | Derleme çıktısı, saniyeler içinde yeniden üretilir |
| `.vs/`, `*.user` | Senin makinene özel editör ayarları |
| `packages/` | `.csproj`'da adı ve sürümü yazılı, `restore` indirir |
| **`*.db`** | **Babanın gerçek verisi — isimler, telefonlar, ödemeler** |

Son satır kritik. Veritabanı zaten Belgeler'de oluşuyor, yani buraya
düşmemeli — ama kazara bir kopya proje klasörüne düşerse diye güvenlik ağı.

> **Git'te silmek yetmez.** Bir dosyayı bir kez commit'leyip push'ladıysan,
> sonra silsen bile **geçmişte durmaya devam eder.** Herkes
> `git log -p` ile görebilir. Bu yüzden depoyu **private** yaptık.

### Neden `-F mesaj.txt` ile commit?

Uzun ve çok satırlı commit mesajını `-m` ile yazmaya çalıştığımızda
PowerShell metni tırnaklardan böldü ve git argümanları dosya adı sandı.
Mesajı bir dosyaya yazıp `-F` ile vermek Windows'ta en güvenilir yol.

### İyi bir commit mesajı

```
Kısa özet — 50 karakteri geçmesin, emir kipi ("ekle", "düzelt")

Boş satır. Sonra NE yapıldığı değil, NEDEN yapıldığı.
Kodun kendisi "ne" yaptığını zaten söylüyor; commit mesajı
"neden bu karar alındı"yı anlatmalı.
```

Bizim ilk commit'te tasarım kararlarını (tahakkuk tablosu, decimal seçimi)
mesaja yazmamızın sebebi bu. Altı ay sonra "burada neden decimal
kullanmışım?" dediğinde cevap `git log`'da duruyor olacak.

---

## Adım 7 — Şema değişikliği ve göçler

Proje ilerlerken "Oturan" (kiracı) alanını kaldırmaya karar verdik. Basit
görünen bu istek, gerçek bir yazılım probleminin kapısını açıyor.

### Problem: `IF NOT EXISTS` iki dünya yaratır

Şema kodumuzda `CREATE TABLE IF NOT EXISTS` yazıyor. Yani **tablo zaten
varsa SQLite hiçbir şey yapmaz** — sen DDL'i değiştirsen bile.

Sonuç iki farklı dünya:

| Kim | Ne alır |
|---|---|
| Uygulamayı **ilk kez** açan | Yeni, doğru şema |
| Zaten veritabanı **olan** | Eski şema — değişiklikten habersiz |

İkincisi babanın bilgisayarı olacak. Program eski sütunları arayıp
bulamayınca ya çöker ya da yanlış veri okur.

> Bu, "bende çalışıyordu" cümlesinin en sık sebeplerinden biridir. Senin
> makinende veritabanını silip baştan oluşturursun, sorun görünmez —
> kullanıcıda patlar.

### Çözüm: göç (migration)

"Veritabanı şu anda hangi hâlde?" diye bakıp eksik değişiklikleri uygulamak.

```csharp
private static void GocleriUygula(SqliteConnection baglanti)
{
    if (SutunVarMi(baglanti, "Daireler", "OturanAdi"))
    {
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "ALTER TABLE Daireler DROP COLUMN OturanAdi;";
        komut.ExecuteNonQuery();
    }
}
```

Göç kodunun uyması gereken iki kural:

1. **Idempotent olmalı** — iki kez çalışsa da sonuç aynı olmalı. Uygulama
   her açılışta bu metodu çağırıyor; `if (SutunVarMi(...))` kontrolü bunu
   sağlıyor.
2. **Veri kaybetmemeli** — sadece gerçekten gereksiz olanı silmeli.

Büyük projelerde bu işi Entity Framework Migrations veya FluentMigrator
gibi araçlar yapar: her değişikliğe sıra numarası verir, hangisinin
uygulandığını ayrı bir tabloda tutarlar. Bizim ölçeğimizde elle yazılmış
birkaç kontrol yeterli — ama fikir birebir aynı.

### `PRAGMA table_info` ve bir istisna

```csharp
komut.CommandText = $"PRAGMA table_info({tablo});";
```

MSSQL'deki `SELECT * FROM INFORMATION_SCHEMA.COLUMNS` karşılığı.

Burada metin birleştirme yapıyoruz — az önce "asla yapma" dediğimiz şeyi.
Sebep: **PRAGMA komutlarında parametre kullanılamaz.** Peki injection riski?

Yok. Çünkü `tablo` değişkeni kullanıcıdan gelmiyor; bu dosyanın içinde
sabit yazılı (`"Daireler"`). Kural şudur:

> Tehlikeli olan metin birleştirmenin kendisi değil,
> **kullanıcı verisini** birleştirmektir.

### `ALTER TABLE` — MSSQL'den en büyük fark

MSSQL'de `ALTER TABLE` çok yeteneklidir. SQLite'ta oldukça kısıtlıdır:

| İşlem | MSSQL | SQLite |
|---|---|---|
| Sütun ekle | ✅ | ✅ |
| Sütun sil | ✅ | ✅ (3.35+, 2021) |
| Sütun yeniden adlandır | ✅ | ✅ (3.25+) |
| **Sütun tipi değiştir** | ✅ | ❌ |
| **Kısıt ekle/kaldır** | ✅ | ❌ |

Desteklenmeyen işlemler için klasik çözüm dörtlüsü:

```
1. Yeni şemayla geçici tablo oluştur
2. INSERT INTO yeni SELECT ... FROM eski
3. DROP TABLE eski
4. ALTER TABLE yeni RENAME TO eski
```

### Sıra numarası tuzağı — bu değişiklikte yaşandı

Veri okuma kodumuz sütunlara **sıra numarasıyla** erişiyor:

```csharp
SahipAdi   = okuyucu.GetString(3),
OturanAdi  = okuyucu.GetString(4),   // ← bu satır silindi
Telefon    = okuyucu.GetString(5),   // ← artık 4 olmalı
AylikAidat = ...GetDouble(6),        // ← artık 5 olmalı
Aktif      = ...GetInt32(7) == 1     // ← artık 6 olmalı
```

`SELECT`'ten bir sütun çıkardığında **sonraki bütün numaralar kayar.**
Güncellemeyi unutursan program **hata vermez** — telefonu aidat sanıp
sessizce yanlış veri okur veya tip uyuşmazlığında çöker.

Bu yüzden `DaireDeposu.cs` içinde sütun numaralarının hemen üstünde bir
uyarı yorumu duruyor. Alternatifi `okuyucu.GetOrdinal("Telefon")` ile
sütunu **adından** bulmaktır: biraz daha yavaş ama kaymaya bağışık.

### Ders: alan eklemek ucuz değildir

Kullanılmayan bir alan zararsız sanılır ama değildir:

- Her ekranda yer kaplar
- Her formda "bunu doldurmalı mıyım?" diye düşündürür
- Her sorguda taşınır
- Ve kaldırmak, yukarıdaki bütün işi gerektirir

**İhtiyaç netleşmeden alan ekleme.** Sonradan eklemek, sonradan
çıkarmaktan her zaman kolaydır.

---

## C# ↔ C/C++ hızlı karşılaştırma

| Konu | C / C++ | C# |
|---|---|---|
| Bellek | `malloc`/`free`, `new`/`delete` | Garbage Collector, elle bırakma yok |
| Kaynak (dosya, soket) | RAII / destructor | `using` bloğu → `Dispose()` |
| Header | `#include "x.h"` | Yok — `using` sadece isim kısaltma |
| Derleme birimi | `.c` başına ayrı | Tüm proje birlikte |
| Yapı | `struct` (kopyalanır) | `class` (referans), `struct` (kopyalanır) |
| Getter/setter | Elle yazılır | `{ get; set; }` |
| Boş gösterici | `NULL` pointer | `null` + derleyici takibi (`T?`) |
| Dizi | `T[]`, sınır kontrolü yok | `T[]`, **sınır aşımı exception** |
| Dinamik dizi | `std::vector<T>` | `List<T>` |
| Metin | `char*`, `std::string` | `string` (değişmez/immutable) |
| Metin birleştirme | `sprintf`, `<<` | `$"{a} - {b}"` |
| `if (5)` | Çalışır | **Derleme hatası** |
| `if (x = 5)` | Sessizce atar (bug) | **Derleme hatası** |
| Hata yönetimi | Dönüş kodu / `errno` | `try`/`catch` + exception |
| Şablon | `template<typename T>` | `class Depo<T>` (generic) |
| Namespace | `namespace X { }` | `namespace X;` |
| Giriş noktası | `int main()` | `static void Main()` |
| Derleme | `gcc`, `make` | `dotnet build` |

**Sınır aşımı farkı önemli:** C'de `dizi[100]` yazarsan program bozuk belleğe
erişir ve belki hiç fark etmezsin — belki bir hafta sonra alakasız bir yerde
çöker. C#'ta anında `IndexOutOfRangeException` fırlar ve tam satırı söyler.

---

## MSSQL ↔ SQLite hızlı karşılaştırma

| Konu | MSSQL | SQLite |
|---|---|---|
| Mimari | Ayrı Windows servisi | Yok — sadece bir `.db` dosyası |
| Bağlantı | Sunucu + kimlik doğrulama | Dosya yolu |
| Otomatik ID | `IDENTITY(1,1)` | `INTEGER PRIMARY KEY AUTOINCREMENT` |
| Son eklenen ID | `SCOPE_IDENTITY()` | `last_insert_rowid()` |
| Tarih tipi | `DATETIME`, `DATE` | **Yok** — `TEXT` `'YYYY-MM-DD'` |
| Para tipi | `DECIMAL(18,2)` | **Yok** — `REAL` |
| Boolean | `BIT` | **Yok** — `INTEGER` 0/1 |
| İlk N satır | `SELECT TOP 10 ...` | `SELECT ... LIMIT 10` |
| Metin birleştir | `a + b`, `CONCAT(a,b)` | `a \|\| b` |
| Foreign key | Hep açık | **Her bağlantıda açman gerekir** |
| Parametre öneki | `@ad` | `$ad`, `@ad` veya `:ad` |
| Geçersiz CAST | Hata fırlatır | Sessizce 0 döner |
| Şema sorgulama | `sys.tables` | `sqlite_master` |
| Tablo değiştirme | Zengin `ALTER TABLE` | Çok kısıtlı `ALTER TABLE` |
| Eşzamanlı yazma | Satır seviyesi kilit | **Tek yazar** (dosya kilidi) |

Aynı kalanlar: `SELECT`, `INSERT`, `UPDATE`, `DELETE`, `JOIN` (INNER/LEFT),
`GROUP BY`, `HAVING`, `ORDER BY`, `DISTINCT`, alt sorgular, `WITH` (CTE),
`CASE WHEN`, `COUNT`/`SUM`/`AVG`/`MIN`/`MAX`, `UNION`, transaction'lar
(`BEGIN`/`COMMIT`/`ROLLBACK`), indeksler, `CHECK` ve `UNIQUE` kısıtları.

Yani SQL bilginin belki %90'ı doğrudan geçerli.

---

## Sırada ne var

- [ ] `TahakkukDeposu` — aylık borç çıkarma, toplu tahakkuk
- [ ] `OdemeDeposu` — tahsilat kaydı
- [ ] `GiderDeposu` — harcama kaydı
- [ ] `RaporDeposu` — borç listesi, kasa durumu (burada `JOIN` ve
      `GROUP BY` ağırlıklı çalışacağız)
- [ ] Arayüz ekranları
