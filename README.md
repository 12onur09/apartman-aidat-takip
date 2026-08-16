# Apartman Aidat Takip

Apartman yöneticisi için basit bir aidat ve gider takip uygulaması.
Tek kullanıcı, tek bilgisayar, kurulum gerektirmeyen yerel veritabanı.

> Bu proje aynı zamanda bir **C# öğrenme projesidir**. Kaynak dosyalardaki
> yorum satırları, her kavramı C / C++ ve MSSQL karşılıklarıyla karşılaştırarak
> anlatır. Kodu baştan sona okuyarak takip edebilirsin.
>
> **→ [DERSLER.md](DERSLER.md)** — projenin sıfırdan nasıl kurulduğunun adım
> adım anlatımı, alınan her kararın gerekçesi ve C↔C# / MSSQL↔SQLite
> karşılaştırma tabloları.

## Ne işe yarıyor

- Daire kayıtları (kapı no, kat, ev sahibi, telefon, aylık aidat)
- Aylık aidat tahakkuku — her daireye o ayın borcunu çıkarma
- Ödeme kaydı — kısmi ödeme ve geçmiş aya sayma desteğiyle
- Borç takibi — kim, hangi ay, ne kadar borçlu
- Gider takibi — kapıcı maaşı, elektrik, asansör bakımı vb.
- Kasa durumu — giren para eksi çıkan para

## Teknolojiler

| Katman | Seçim | Neden |
|---|---|---|
| Dil | C# (.NET 8) | C/C++ sözdizimine yakın, bellek yönetimi derdi yok |
| Arayüz | Windows Forms | Sürükle-bırak tasarımcı, öğrenme eğrisi yumuşak |
| Veritabanı | SQLite | Tek dosya, kurulum yok, SQL'i MSSQL ile neredeyse aynı |
| Veri erişimi | Ham SQL (ADO.NET) | ORM'in sakladığı SQL'i görerek öğrenmek için |

## Proje yapısı

```
ApartmanTakip/
├── Modeller/     Veriyi taşıyan sınıflar (tablo satırlarının C# karşılığı)
│   ├── Daire.cs
│   ├── Tahakkuk.cs      "bu daire, bu ay, şu kadar borçlandı"
│   ├── Odeme.cs         "bu daire, bu ay için şu kadar ödedi"
│   └── Gider.cs
├── Veri/         SQL'in yaşadığı katman — arayüzde tek satır SQL yoktur
│   ├── Veritabani.cs    Bağlantı, şema, tip dönüşümleri
│   └── DaireDeposu.cs   Daireler tablosu işlemleri
└── Program.cs    Uygulama giriş noktası
```

Kural: **SQL sadece `Veri/` klasöründe bulunur.** Formlar veritabanını
doğrudan tanımaz, sadece depo sınıflarını çağırır.

## Veri modeli

Borç hesabı `geçen ay sayısı × aidat` formülüyle **yapılmaz**. Bunun yerine
her ayın borcu ayrı bir satır olarak yazılır:

```
BORÇ = SUM(Tahakkuklar.Tutar) - SUM(Odemeler.Tutar)
```

Böylece aidat zammı, yıl ortasında boşalan daire, tek seferlik ek toplama
(çatı tamiri gibi) ve muafiyet durumları doğal olarak çözülür; geçmiş
dönemlerin tutarı kayıtlarda korunur.

## Veritabanı nerede

```
Belgeler\ApartmanTakip\aidat.db
```

Yedek almak için bu klasörü kopyalamak yeterlidir. Veritabanı dosyası
kişisel veri içerdiği için `.gitignore` ile depo dışında tutulur.

## Çalıştırma

```bash
dotnet run --project ApartmanTakip
```

Derlenmiş sürüm oluşturmak için:

```bash
dotnet publish ApartmanTakip -c Release -r win-x64 --self-contained false
```

## Durum

Geliştirme aşamasında. Tamamlananlar:

- [x] Proje iskeleti ve SQLite bağlantısı
- [x] Veritabanı şeması (Daireler, Tahakkuklar, Odemeler, Giderler)
- [x] Model sınıfları
- [x] Daire veri erişim katmanı
- [x] Daire listesi ekranı + ekleme/düzenleme diyaloğu
- [x] Şema göçü (migration) altyapısı
- [ ] Tahakkuk / Ödeme / Gider veri erişim katmanları
- [ ] Aylık aidat çıkarma ekranı
- [ ] Borç listesi ve kasa raporu
