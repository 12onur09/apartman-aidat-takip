// ============================================================================
//  AylikDurumSayfasi.cs  —  "Bu ay kim ödedi, kim ödemedi?"
// ============================================================================
//
//  Uygulamanın kalbi burası. Baban ayın sonunda bu ekrana bakıp
//  kimden para alacağını görecek.
//
//  AKIŞ
//   1. Yıl ve ay seç
//   2. "Ayın Aidatını Çıkar" -> tüm aktif dairelere o ayın borcu yazılır
//   3. Para geldikçe "Ödeme Al" ile kaydet
//   4. Liste anlık olarak kimin ödediğini/ödemediğini gösterir
//
//  BU DOSYADA ÖĞRENECEKLERİN
//   • ComboBox ile seçim yaptırma
//   • Listeyi bellekte filtreleme (LINQ Where)
//   • Satırları duruma göre renklendirme
//   • Bir olayı geçici olarak susturmak (neden ve nasıl)
//
// ============================================================================

using ApartmanTakip.Modeller;
using ApartmanTakip.Veri;

namespace ApartmanTakip.Formlar;

/// <summary>"Aylık Durum" sekmesi: seçilen ayın ödeme tablosu.</summary>
public class AylikDurumSayfasi : UserControl
{
    private readonly NumericUpDown _numYil = new();
    private readonly ComboBox _cmbAy = new();
    private readonly Button _btnAyiAc = new();
    private readonly CheckBox _sadeceOdemeyenler = new();
    private readonly Label _ozet = new();
    private readonly DataGridView _tablo = new();
    private readonly Button _btnOdemeAl = new();
    private readonly Button _btnYenile = new();

    /// <summary>Veritabanından okunan ham liste (filtrelenmemiş).</summary>
    private List<AyDurumu> _tumSatirlar = new();

    // ------------------------------------------------------------------
    //  Olayları geçici olarak susturmak için bayrak.
    //  Neden gerekli olduğunu DonemiKur() içinde anlatıyorum.
    // ------------------------------------------------------------------
    private bool _kurulumSuruyor;

    public AylikDurumSayfasi()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;

        EkraniKur();
        DonemiKur();
        OlaylariBagla();

        Load += (gonderen, olay) => Yenile();
    }

    // ==================================================================
    //  1) EKRAN KURULUMU
    // ==================================================================

    private void EkraniKur()
    {
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14)
        };
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // dönem seçimi
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // filtre + özet
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // tablo
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // butonlar

        // ---- Satır 0: dönem seçimi ----
        var donemSeridi = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 10)
        };

        donemSeridi.Controls.Add(new Label
        {
            Text = "Dönem:",
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Margin = new Padding(0, 10, 10, 0)
        });

        // ---- Ay seçimi ----
        // DropDownList -> kullanıcı listeden SEÇER, elle yazamaz.
        // Varsayılan olan DropDown'da kutuya istediğini yazabilirdi;
        // "Ağustoss" gibi bir yazımı doğrulamak zorunda kalırdık.
        // Doğru kontrolü seçmek, doğrulama kodu yazmaktan iyidir.
        _cmbAy.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbAy.Width = 150;
        _cmbAy.Height = 34;
        _cmbAy.Font = new Font("Segoe UI", 11F);
        _cmbAy.Margin = new Padding(0, 4, 10, 0);
        // Ay adlarını Tahakkuk sınıfından alıyoruz — tek kaynak.
        _cmbAy.Items.AddRange(Tahakkuk.AyAdlari);

        // ---- Yıl seçimi ----
        _numYil.Minimum = 2000;
        _numYil.Maximum = 2100;
        _numYil.Width = 90;
        _numYil.Font = new Font("Segoe UI", 11F);
        _numYil.Margin = new Padding(0, 4, 24, 0);
        _numYil.TextAlign = HorizontalAlignment.Center;

        // ---- Ayı açma butonu ----
        _btnAyiAc.Text = "Ayın Aidatını Çıkar";
        _btnAyiAc.Width = 210;
        _btnAyiAc.Height = 40;
        _btnAyiAc.Font = new Font("Segoe UI", 10.5F);
        _btnAyiAc.BackColor = Color.FromArgb(0, 120, 215);
        _btnAyiAc.ForeColor = Color.White;
        _btnAyiAc.FlatStyle = FlatStyle.Flat;
        _btnAyiAc.FlatAppearance.BorderSize = 0;
        _btnAyiAc.Cursor = Cursors.Hand;
        _btnAyiAc.Margin = new Padding(0, 2, 0, 0);

        donemSeridi.Controls.Add(_cmbAy);
        donemSeridi.Controls.Add(_numYil);
        donemSeridi.Controls.Add(_btnAyiAc);

        // ---- Satır 1: filtre ve özet ----
        var ustSerit = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 8)
        };

        _sadeceOdemeyenler.Text = "Sadece ödemeyenleri göster";
        _sadeceOdemeyenler.AutoSize = true;
        _sadeceOdemeyenler.Margin = new Padding(0, 6, 24, 6);

        _ozet.AutoSize = true;
        _ozet.ForeColor = Color.DimGray;
        _ozet.Margin = new Padding(0, 8, 0, 6);

        ustSerit.Controls.Add(_sadeceOdemeyenler);
        ustSerit.Controls.Add(_ozet);

        // ---- Satır 2: tablo ----
        TabloyuKur();

        // ---- Satır 3: butonlar ----
        var butonSeridi = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 12, 0, 0)
        };

        _btnOdemeAl.Text = "Ödeme Al / Gör";
        _btnOdemeAl.Width = 190;
        _btnOdemeAl.Height = 46;
        _btnOdemeAl.Font = new Font("Segoe UI", 10.5F);
        _btnOdemeAl.BackColor = Color.FromArgb(16, 137, 62);   // yeşil: para girişi
        _btnOdemeAl.ForeColor = Color.White;
        _btnOdemeAl.FlatStyle = FlatStyle.Flat;
        _btnOdemeAl.FlatAppearance.BorderSize = 0;
        _btnOdemeAl.Cursor = Cursors.Hand;
        _btnOdemeAl.Margin = new Padding(0, 0, 10, 0);

        _btnYenile.Text = "Yenile";
        _btnYenile.Width = 130;
        _btnYenile.Height = 46;
        _btnYenile.Font = new Font("Segoe UI", 10.5F);
        _btnYenile.Cursor = Cursors.Hand;

        butonSeridi.Controls.Add(_btnOdemeAl);
        butonSeridi.Controls.Add(_btnYenile);

        duzen.Controls.Add(donemSeridi, 0, 0);
        duzen.Controls.Add(ustSerit,    0, 1);
        duzen.Controls.Add(_tablo,      0, 2);
        duzen.Controls.Add(butonSeridi, 0, 3);

        Controls.Add(duzen);
    }

    private void TabloyuKur()
    {
        _tablo.Dock = DockStyle.Fill;
        _tablo.ReadOnly = true;
        _tablo.AllowUserToAddRows = false;
        _tablo.AllowUserToDeleteRows = false;
        _tablo.RowHeadersVisible = false;
        _tablo.MultiSelect = false;
        _tablo.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _tablo.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _tablo.BorderStyle = BorderStyle.None;
        _tablo.BackgroundColor = Color.White;
        _tablo.RowTemplate.Height = 36;
        _tablo.ColumnHeadersHeight = 42;
        _tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
        _tablo.EnableHeadersVisualStyles = false;
        _tablo.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _tablo.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
        _tablo.AutoGenerateColumns = false;

        // Para sütunları için ortak stil. Aynı nesneyi üç sütunda
        // paylaşıyoruz — üçünü ayrı ayrı kurmaya gerek yok.
        var paraStili = new DataGridViewCellStyle
        {
            Format = "N2",                                        // 1.250,00
            Alignment = DataGridViewContentAlignment.MiddleRight
        };

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Daire",
            DataPropertyName = nameof(AyDurumu.DaireNo),
            FillWeight = 55
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Ev Sahibi",
            DataPropertyName = nameof(AyDurumu.SahipAdi),
            FillWeight = 170
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Borç",
            DataPropertyName = nameof(AyDurumu.Tahakkuk),
            FillWeight = 85,
            DefaultCellStyle = paraStili
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Ödenen",
            DataPropertyName = nameof(AyDurumu.Odenen),
            FillWeight = 85,
            DefaultCellStyle = paraStili
        });

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Kalan",
            DataPropertyName = nameof(AyDurumu.Kalan),
            FillWeight = 85,
            DefaultCellStyle = paraStili
        });
        // DİKKAT: "Kalan" ve "Durum", AyDurumu sınıfında sadece "get"i olan
        // hesaplanan özelliklerdir — veritabanında böyle sütunlar yok.
        // DataGridView bunu bilmez ve umursamaz; property'yi okur, gösterir.
        // Sadece düzenlemeye izin veremez (zaten tablo ReadOnly).

        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Durum",
            DataPropertyName = nameof(AyDurumu.Durum),
            FillWeight = 105,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            }
        });
    }

    /// <summary>Dönem seçicilerini bugünün tarihiyle başlatır.</summary>
    private void DonemiKur()
    {
        // ------------------------------------------------------------------
        //  ★ OLAYI GEÇİCİ SUSTURMA — sık karşılaşacağın bir problem
        // ------------------------------------------------------------------
        //  Aşağıda _cmbAy.SelectedIndex ve _numYil.Value değerlerini
        //  kod ile ayarlıyoruz. Ama bu kontrollerin "değiştin" olayları
        //  Yenile() metoduna bağlı (bkz. OlaylariBagla).
        //
        //  WinForms, değeri KİMİN değiştirdiğini ayırt etmez: kullanıcı
        //  tıklasa da, kod atasa da olay aynı şekilde tetiklenir.
        //  Yani aşağıdaki iki satır, ekran daha kurulmadan Yenile()'yi
        //  iki kez çağırırdı — biri gereksiz, ikisi de erken.
        //
        //  _kurulumSuruyor bayrağı bunu engelliyor: olay işleyicileri
        //  bayrak açıkken hiçbir şey yapmadan geri dönüyor.
        //
        //  Bu kalıba bazen "reentrancy guard" (yeniden girme koruması) denir.
        //  Kod ile arayüzü programlı olarak değiştirdiğin her yerde lazım olur.
        // ------------------------------------------------------------------
        _kurulumSuruyor = true;

        var bugun = DateTime.Today;
        _numYil.Value = bugun.Year;
        _cmbAy.SelectedIndex = bugun.Month - 1;   // Ay 1-12, dizi 0-11

        _kurulumSuruyor = false;
    }

    // ==================================================================
    //  2) OLAYLAR
    // ==================================================================

    private void OlaylariBagla()
    {
        _btnAyiAc.Click += AyiAc;
        _btnOdemeAl.Click += OdemeAl;
        _btnYenile.Click += (gonderen, olay) => Yenile();

        // Dönem değişince listeyi otomatik yenile — kullanıcı ayrıca
        // "Getir" butonuna basmak zorunda kalmasın.
        _cmbAy.SelectedIndexChanged += (gonderen, olay) => { if (!_kurulumSuruyor) Yenile(); };
        _numYil.ValueChanged        += (gonderen, olay) => { if (!_kurulumSuruyor) Yenile(); };

        // Filtre değişince veritabanına gitmeye gerek yok — elimizdeki
        // listeyi süzmek yeterli. Bu yüzden Yenile() değil, Suz() çağırıyoruz.
        _sadeceOdemeyenler.CheckedChanged += (gonderen, olay) => Suz();

        // Satıra çift tıklayınca ödeme ekranı açılsın.
        _tablo.CellDoubleClick += (gonderen, olay) =>
        {
            if (olay.RowIndex >= 0) OdemeAl(gonderen, olay);
        };

        _tablo.SelectionChanged += (gonderen, olay) =>
            _btnOdemeAl.Enabled = SeciliSatir() is not null;
    }

    // ==================================================================
    //  3) VERİ YÜKLEME VE GÖSTERİM
    // ==================================================================

    /// <summary>Seçili yıl.</summary>
    private int SeciliYil => (int)_numYil.Value;

    /// <summary>Seçili ay (1-12). Hiç seçim yoksa güvenli varsayılan: Ocak.</summary>
    // SelectedIndex, hiçbir şey seçili değilse -1 döner. -1 + 1 = 0 olur ve
    // veritabanındaki CHECK (Ay BETWEEN 1 AND 12) kısıtı devreye girip
    // hata fırlatırdı. Bu tek satır o durumu kapatıyor.
    private int SeciliAy => _cmbAy.SelectedIndex >= 0 ? _cmbAy.SelectedIndex + 1 : 1;

    /// <summary>Veritabanından okur ve tabloyu tazeler.</summary>
    public void Yenile()
    {
        try
        {
            _tumSatirlar = RaporDeposu.AylikDurum(SeciliYil, SeciliAy);
            Suz();
        }
        catch (Exception hata)
        {
            HataGoster("Aylık durum yüklenemedi.", hata);
        }
    }

    /// <summary>Filtreyi uygular ve tabloya basar. Veritabanına GİTMEZ.</summary>
    // Yenile() ile Suz() ayrımı önemli: filtre kutusuna her tıklandığında
    // veritabanını yeniden sorgulamanın anlamı yok, veri elimizde zaten.
    // Küçük bir uygulama için fark etmez ama doğru alışkanlık budur:
    // ağ/disk işlemini gerçekten gerektiğinde yap.
    private void Suz()
    {
        // Koşullu filtreleme. LINQ'un Where'i SQL'in WHERE'i gibi çalışır
        // ama bellekteki liste üzerinde.
        //
        // ToList() çağrısı şart: Where() hemen çalışmaz, "tembel" (lazy)
        // bir sorgu nesnesi döndürür. DataGridView'e bağlamak için gerçek
        // bir liste gerekiyor. Bu, LINQ'un en çok şaşırtan davranışıdır:
        // sorguyu yazmak onu ÇALIŞTIRMAZ; sonucu isteyince çalışır.
        var gosterilecek = _sadeceOdemeyenler.Checked
            ? _tumSatirlar.Where(s => !s.Odendi).ToList()
            : _tumSatirlar;

        _tablo.DataSource = null;
        _tablo.DataSource = gosterilecek;

        RenkleriUygula();
        OzetiGuncelle();

        _btnOdemeAl.Enabled = SeciliSatir() is not null;
    }

    /// <summary>Satırları duruma göre renklendirir.</summary>
    // Renk, sayı okumaktan hızlıdır. Baban listeye baktığında kırmızıları
    // görsün yeter — tek tek tutar karşılaştırmasın.
    //
    // Renkleri açık tonlarda seçtik: yazı okunabilir kalsın diye.
    private void RenkleriUygula()
    {
        foreach (DataGridViewRow satir in _tablo.Rows)
        {
            // "is not AyDurumu durum" -> satırın bağlı olduğu nesneyi al,
            // AyDurumu değilse bu satırı atla. Aynı anda tip kontrolü ve
            // dönüştürme yapıyor (pattern matching).
            if (satir.DataBoundItem is not AyDurumu durum) continue;

            if (!durum.TahakkukVar)
            {
                // Tahakkuk çıkarılmamış: nötr, soluk göster.
                satir.DefaultCellStyle.BackColor = Color.White;
                satir.DefaultCellStyle.ForeColor = Color.Gray;
            }
            else if (durum.Odendi)
            {
                satir.DefaultCellStyle.BackColor = Color.FromArgb(232, 245, 233);  // açık yeşil
                satir.DefaultCellStyle.ForeColor = Color.FromArgb(27, 94, 32);
            }
            else if (durum.KismiOdeme)
            {
                satir.DefaultCellStyle.BackColor = Color.FromArgb(255, 243, 224);  // açık turuncu
                satir.DefaultCellStyle.ForeColor = Color.FromArgb(180, 95, 6);
            }
            else
            {
                satir.DefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238);  // açık kırmızı
                satir.DefaultCellStyle.ForeColor = Color.FromArgb(183, 28, 28);
            }

            // Seçili satırın rengi ayrı ayarlanmazsa Windows'un mavi
            // seçim rengi yukarıdaki renkleri tamamen örter ve kullanıcı
            // seçtiği satırın durumunu göremez.
            satir.DefaultCellStyle.SelectionBackColor =
                ControlPaint.Dark(satir.DefaultCellStyle.BackColor, 0.12f);
            satir.DefaultCellStyle.SelectionForeColor = satir.DefaultCellStyle.ForeColor;
        }
    }

    /// <summary>Üstteki özet satırını günceller.</summary>
    private void OzetiGuncelle()
    {
        if (_tumSatirlar.Count == 0)
        {
            _ozet.Text = "Bu dönem için kayıt yok.";
            return;
        }

        // LINQ ile toplama — SQL'deki SUM/COUNT'un bellek üzerindeki hâli.
        decimal toplamBorc  = _tumSatirlar.Sum(s => s.Tahakkuk);
        decimal toplamOdenen = _tumSatirlar.Sum(s => s.Odenen);
        int odeyen  = _tumSatirlar.Count(s => s.Odendi);
        int odemeyen = _tumSatirlar.Count(s => s.TahakkukVar && !s.Odendi);
        int tahakkuksuz = _tumSatirlar.Count(s => !s.TahakkukVar);

        var metin = $"Borç: {toplamBorc:N2} TL   ·   " +
                    $"Tahsil: {toplamOdenen:N2} TL   ·   " +
                    $"Kalan: {toplamBorc - toplamOdenen:N2} TL      " +
                    $"({odeyen} ödedi, {odemeyen} ödemedi";

        // Tahakkuk çıkarılmamış daire varsa bunu ayrıca belirt — yoksa
        // kullanıcı "borç neden 0?" diye şaşırır.
        if (tahakkuksuz > 0)
            metin += $", {tahakkuksuz} tahakkuksuz";

        _ozet.Text = metin + ")";
    }

    /// <summary>Tabloda seçili satırın verisi; seçim yoksa null.</summary>
    private AyDurumu? SeciliSatir() => _tablo.CurrentRow?.DataBoundItem as AyDurumu;

    // ==================================================================
    //  4) EYLEMLER
    // ==================================================================

    /// <summary>"Ayın Aidatını Çıkar" butonu — toplu tahakkuk.</summary>
    private void AyiAc(object? gonderen, EventArgs olay)
    {
        int yil = SeciliYil;
        int ay = SeciliAy;
        string donem = $"{Tahakkuk.AyAdlari[ay - 1]} {yil}";

        var cevap = MessageBox.Show(this,
            $"{donem} dönemi için tüm aktif dairelere aidat borcu çıkarılacak.\n\n" +
            "Her daireye kendi aylık aidat tutarı yazılır. Zaten borcu " +
            "çıkarılmış daireler atlanır, yani bu işlemi birden fazla kez " +
            "çalıştırman sorun yaratmaz.\n\n" +
            "Devam edilsin mi?",
            "Ayın Aidatını Çıkar",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (cevap != DialogResult.Yes) return;

        try
        {
            int eklenen = TahakkukDeposu.AyiAc(yil, ay);
            Yenile();

            // Kullanıcıya NE OLDUĞUNU söyle. "İşlem tamamlandı" gibi boş bir
            // mesaj hiçbir şey anlatmaz; sayı vermek güven verir.
            var mesaj = eklenen switch
            {
                0 => $"{donem} için yeni tahakkuk oluşturulmadı.\n\n" +
                     "Muhtemel sebepler: bu ayın borcu zaten çıkarılmış, " +
                     "ya da aylık aidatı girilmiş aktif daire yok.",
                1 => $"{donem} için 1 daireye aidat borcu çıkarıldı.",
                _ => $"{donem} için {eklenen} daireye aidat borcu çıkarıldı."
            };

            MessageBox.Show(this, mesaj, "Tamamlandı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception hata)
        {
            HataGoster("Tahakkuk oluşturulamadı.", hata);
        }
    }

    /// <summary>"Ödeme Al / Gör" butonu — seçili daire için ödeme diyaloğu.</summary>
    private void OdemeAl(object? gonderen, EventArgs olay)
    {
        var secili = SeciliSatir();
        if (secili is null) return;

        using var diyalog = new OdemeFormu(secili, SeciliYil, SeciliAy);
        diyalog.ShowDialog(this);

        // Diyalogda ödeme eklenmiş VEYA silinmiş olabilir. İptal edilse
        // bile silme işlemi anında uygulanıyor, o yüzden DialogResult'a
        // bakmadan her durumda yeniliyoruz. Ucuz bir işlem.
        Yenile();
    }

    private void HataGoster(string baslik, Exception hata)
    {
        MessageBox.Show(this,
            $"{baslik}\n\nTeknik ayrıntı:\n{hata.Message}",
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
