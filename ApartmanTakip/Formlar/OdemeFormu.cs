// ============================================================================
//  OdemeFormu.cs  —  Bir dairenin belirli aya ait ödemeleri
// ============================================================================
//
//  Bu diyalog iki iş birden yapar:
//    1. Yeni ödeme kaydeder
//    2. O aya ait mevcut ödemeleri listeler ve silmeye izin verir
//
//  Neden ikisi tek ekranda? Çünkü baban "3 numara ödedi mi?" diye
//  baktığında, ödemeyi girmeden önce zaten girilmiş bir kayıt olup
//  olmadığını görmek ister. İki ayrı ekran açtırmak gereksiz adım olurdu.
//
//  ÖNEMLİ FARK — bu diyalog diğerinden başka türlü çalışıyor:
//  DaireDuzenleFormu kaydetme işini ÇAĞIRANA bırakıyordu. Burada ise
//  ekleme ve silme ANINDA veritabanına yazılıyor. Sebep: kullanıcı arka
//  arkaya birkaç ödeme girebilir ve her birinin sonucunu (kalan borcun
//  azaldığını) hemen görmesi gerekir.
//
// ============================================================================

using ApartmanTakip.Modeller;
using ApartmanTakip.Veri;

namespace ApartmanTakip.Formlar;

/// <summary>Seçili dairenin seçili aydaki ödemelerini yöneten diyalog.</summary>
public class OdemeFormu : Form
{
    private readonly AyDurumu _durum;
    private readonly int _yil;
    private readonly int _ay;

    private readonly Label _lblBaslik = new();
    private readonly Label _lblOzet = new();
    private readonly NumericUpDown _numTutar = new();
    private readonly DateTimePicker _dtTarih = new();
    private readonly TextBox _txtAciklama = new();
    private readonly Button _btnKaydet = new();
    private readonly DataGridView _tabloOdemeler = new();
    private readonly Button _btnSil = new();
    private readonly Button _btnKapat = new();

    /// <summary>Bu daire ve aya ait mevcut ödemeler.</summary>
    private List<Odeme> _odemeler = new();

    public OdemeFormu(AyDurumu durum, int yil, int ay)
    {
        _durum = durum;
        _yil = yil;
        _ay = ay;

        EkraniKur();
        OdemeleriYukle();
    }

    // ==================================================================
    //  EKRAN
    // ==================================================================

    private void EkraniKur()
    {
        Text = $"Ödeme — Daire {_durum.DaireNo}";
        Font = new Font("Segoe UI", 10F);
        Width = 620;
        Height = 660;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(18)
        };
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // başlık
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // özet
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // yeni ödeme
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // liste etiketi
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // ödeme listesi
        duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // alt butonlar

        // ---- Başlık ----
        // Kullanıcı hangi daire ve hangi ay üzerinde çalıştığını her an
        // görmeli. Yanlış aya ödeme girmek, bulunması en zor hatalardan biri.
        _lblBaslik.Text = $"Daire {_durum.DaireNo}" +
                          (string.IsNullOrWhiteSpace(_durum.SahipAdi) ? "" : $" — {_durum.SahipAdi}");
        _lblBaslik.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        _lblBaslik.AutoSize = true;
        _lblBaslik.Margin = new Padding(0, 0, 0, 2);

        _lblOzet.Font = new Font("Segoe UI", 10.5F);
        _lblOzet.AutoSize = true;
        _lblOzet.Margin = new Padding(0, 0, 0, 14);

        // ---- Yeni ödeme bölümü ----
        var kutu = new GroupBox
        {
            Text = $"  Yeni Ödeme — {Tahakkuk.AyAdlari[_ay - 1]} {_yil}  ",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 12),
            Margin = new Padding(0, 0, 0, 16)
        };
        // GroupBox = etrafında çerçeve ve başlık olan kap. İlgili
        // kontrolleri görsel olarak gruplar. Kullanıcı "burası ayrı bir
        // iş" diye algılar — özellikle iki bölümlü ekranlarda faydalı.

        var kutuIci = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Regular)  // başlıktan kalın devralmasın
        };
        kutuIci.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        kutuIci.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
            kutuIci.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _numTutar.Minimum = 0.01m;          // 0 TL'lik ödeme kaydetmenin anlamı yok
        _numTutar.Maximum = 1_000_000;
        _numTutar.DecimalPlaces = 2;
        _numTutar.Increment = 50;
        _numTutar.ThousandsSeparator = true;
        _numTutar.TextAlign = HorizontalAlignment.Right;
        _numTutar.Font = new Font("Segoe UI", 12F, FontStyle.Bold);

        // Tarih seçici. Format.Short -> Windows'un bölgesel ayarına göre
        // "16.08.2026" gibi görünür. Kullanıcı elle yazmak yerine takvimden
        // seçebilir; hatalı tarih girme ihtimali sıfır.
        _dtTarih.Format = DateTimePickerFormat.Short;
        _dtTarih.Value = DateTime.Today;
        _dtTarih.Font = new Font("Segoe UI", 10F);

        _txtAciklama.MaxLength = 200;
        _txtAciklama.PlaceholderText = "Örn: Elden alındı / Havale - Ziraat";

        _btnKaydet.Text = "Ödemeyi Kaydet";
        _btnKaydet.Width = 200;
        _btnKaydet.Height = 44;
        _btnKaydet.BackColor = Color.FromArgb(16, 137, 62);
        _btnKaydet.ForeColor = Color.White;
        _btnKaydet.FlatStyle = FlatStyle.Flat;
        _btnKaydet.FlatAppearance.BorderSize = 0;
        _btnKaydet.Cursor = Cursors.Hand;
        _btnKaydet.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        _btnKaydet.Margin = new Padding(0, 10, 0, 0);
        _btnKaydet.Click += OdemeKaydet;

        AlanEkle(kutuIci, 0, "Tutar (TL)", _numTutar);
        AlanEkle(kutuIci, 1, "Tarih", _dtTarih);
        AlanEkle(kutuIci, 2, "Açıklama", _txtAciklama);
        kutuIci.Controls.Add(_btnKaydet, 1, 3);

        kutu.Controls.Add(kutuIci);

        // ---- Mevcut ödemeler listesi ----
        var lblListe = new Label
        {
            Text = "Bu aya girilmiş ödemeler",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        TabloyuKur();

        // ---- Alt butonlar ----
        var altSerit = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0)
        };

        _btnKapat.Text = "Kapat";
        _btnKapat.Width = 120;
        _btnKapat.Height = 42;
        _btnKapat.Cursor = Cursors.Hand;
        _btnKapat.DialogResult = DialogResult.OK;

        _btnSil.Text = "Seçili Ödemeyi Sil";
        _btnSil.Width = 180;
        _btnSil.Height = 42;
        _btnSil.Cursor = Cursors.Hand;
        _btnSil.Enabled = false;
        _btnSil.Margin = new Padding(10, 0, 0, 0);
        _btnSil.Click += OdemeSil;

        altSerit.Controls.Add(_btnKapat);
        altSerit.Controls.Add(_btnSil);

        duzen.Controls.Add(_lblBaslik,      0, 0);
        duzen.Controls.Add(_lblOzet,        0, 1);
        duzen.Controls.Add(kutu,            0, 2);
        duzen.Controls.Add(lblListe,        0, 3);
        duzen.Controls.Add(_tabloOdemeler,  0, 4);
        duzen.Controls.Add(altSerit,        0, 5);

        Controls.Add(duzen);

        // Esc ile kapansın. AcceptButton'ı BİLEREK ayarlamıyoruz:
        // Enter'a basınca kaza ile ödeme kaydedilmesini istemiyoruz.
        // Para işlemlerinde kullanıcının bilinçli olarak butona basması iyidir.
        CancelButton = _btnKapat;
    }

    private static void AlanEkle(TableLayoutPanel tablo, int satir, string etiket, Control kontrol)
    {
        tablo.Controls.Add(new Label
        {
            Text = etiket,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 10, 8, 10)
        }, 0, satir);

        kontrol.Dock = DockStyle.Fill;
        kontrol.Margin = new Padding(0, 6, 0, 6);
        tablo.Controls.Add(kontrol, 1, satir);
    }

    private void TabloyuKur()
    {
        _tabloOdemeler.Dock = DockStyle.Fill;
        _tabloOdemeler.ReadOnly = true;
        _tabloOdemeler.AllowUserToAddRows = false;
        _tabloOdemeler.AllowUserToDeleteRows = false;
        _tabloOdemeler.RowHeadersVisible = false;
        _tabloOdemeler.MultiSelect = false;
        _tabloOdemeler.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _tabloOdemeler.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _tabloOdemeler.BorderStyle = BorderStyle.FixedSingle;
        _tabloOdemeler.BackgroundColor = Color.White;
        _tabloOdemeler.RowTemplate.Height = 32;
        _tabloOdemeler.EnableHeadersVisualStyles = false;
        _tabloOdemeler.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
        _tabloOdemeler.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _tabloOdemeler.AutoGenerateColumns = false;

        _tabloOdemeler.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Tarih",
            DataPropertyName = nameof(Odeme.OdemeTarihi),
            FillWeight = 70,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                // "d" -> kısa tarih biçimi. Windows Türkçe olduğu için
                // 16.08.2026 şeklinde görünür. Saat kısmı gizlenir.
                Format = "d",
                Alignment = DataGridViewContentAlignment.MiddleCenter
            }
        });

        _tabloOdemeler.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Tutar",
            DataPropertyName = nameof(Odeme.Tutar),
            FillWeight = 65,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N2",
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            }
        });

        _tabloOdemeler.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Açıklama",
            DataPropertyName = nameof(Odeme.Aciklama),
            FillWeight = 150
        });

        _tabloOdemeler.SelectionChanged += (gonderen, olay) =>
            _btnSil.Enabled = SeciliOdeme() is not null;
    }

    // ==================================================================
    //  VERİ
    // ==================================================================

    /// <summary>Ödemeleri veritabanından okur, listeyi ve özeti tazeler.</summary>
    private void OdemeleriYukle()
    {
        try
        {
            _odemeler = OdemeDeposu.DaireOdemeleri(_durum.DaireId, _yil, _ay);

            _tabloOdemeler.DataSource = null;
            _tabloOdemeler.DataSource = _odemeler;

            OzetiGuncelle();
        }
        catch (Exception hata)
        {
            HataGoster("Ödemeler yüklenemedi.", hata);
        }
    }

    /// <summary>Borç/ödenen/kalan özetini ve tutar kutusunun ön değerini ayarlar.</summary>
    private void OzetiGuncelle()
    {
        // Ödenen tutarı veritabanından gelen _durum.Odenen yerine
        // ELİMİZDEKİ listeden hesaplıyoruz. Neden? Çünkü kullanıcı bu
        // diyalogda ödeme eklemiş/silmiş olabilir; _durum ise diyalog
        // açıldığı andaki fotoğraf, güncelliğini yitirdi.
        decimal odenen = _odemeler.Sum(o => o.Tutar);
        decimal kalan = _durum.Tahakkuk - odenen;

        if (!_durum.TahakkukVar)
        {
            _lblOzet.Text = $"{Tahakkuk.AyAdlari[_ay - 1]} {_yil} — bu ay için tahakkuk çıkarılmamış.";
            _lblOzet.ForeColor = Color.Gray;
        }
        else
        {
            _lblOzet.Text = $"{Tahakkuk.AyAdlari[_ay - 1]} {_yil}   ·   " +
                            $"Borç: {_durum.Tahakkuk:N2} TL   ·   " +
                            $"Ödenen: {odenen:N2} TL   ·   " +
                            $"Kalan: {kalan:N2} TL";

            // Kalan 1 kuruştan azsa borç kapanmış demektir (para
            // karşılaştırmasında epsilon kuralı — bkz. Veritabani.cs).
            _lblOzet.ForeColor = kalan <= 0.005m
                ? Color.FromArgb(27, 94, 32)      // yeşil: kapandı
                : Color.FromArgb(183, 28, 28);    // kırmızı: borç var
        }

        // ---- Tutar kutusuna kalan borcu ön değer olarak yaz ----
        // Çoğu ödeme borcun tamamı kadar olur. Kullanıcı sadece "Kaydet"e
        // basacak, rakam yazmayacak. Bu tür küçük kolaylıklar, günde
        // 20 kayıt giren biri için büyük fark yaratır.
        //
        // Math.Clamp şart: kalan negatif olabilir (fazla ödeme) ya da
        // Maximum'u aşabilir. Sınır dışı bir değer atamak NumericUpDown'da
        // ArgumentOutOfRangeException fırlatır ve program çöker.
        _numTutar.Value = Math.Clamp(
            kalan > 0 ? kalan : _numTutar.Minimum,
            _numTutar.Minimum,
            _numTutar.Maximum);
    }

    private Odeme? SeciliOdeme() => _tabloOdemeler.CurrentRow?.DataBoundItem as Odeme;

    // ==================================================================
    //  EYLEMLER
    // ==================================================================

    private void OdemeKaydet(object? gonderen, EventArgs olay)
    {
        // Tahakkuk yoksa uyar ama ENGELLEME. Peşin ödeyen biri olabilir;
        // baban tahakkuku sonra çıkarır. Kullanıcıyı bilgilendirip kararı
        // ona bırakmak, kapıyı tamamen kapatmaktan iyidir.
        if (!_durum.TahakkukVar)
        {
            var uyari = MessageBox.Show(this,
                $"{Tahakkuk.AyAdlari[_ay - 1]} {_yil} için bu daireye henüz " +
                "aidat borcu çıkarılmamış.\n\n" +
                "Ödemeyi yine de kaydetmek istiyor musun? (Borcu sonradan " +
                "çıkardığında bu ödeme otomatik olarak mahsup edilecek.)",
                "Tahakkuk Yok",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (uyari != DialogResult.Yes) return;
        }

        var odeme = new Odeme
        {
            DaireId     = _durum.DaireId,
            Yil         = _yil,
            Ay          = _ay,
            Tutar       = _numTutar.Value,        // ikisi de decimal, dönüşüm yok
            OdemeTarihi = _dtTarih.Value.Date,    // saat kısmını at, sadece gün
            Aciklama    = _txtAciklama.Text.Trim()
        };

        try
        {
            OdemeDeposu.Ekle(odeme);

            // Formu bir sonraki giriş için temizle. Kullanıcı arka arkaya
            // birkaç ödeme girebilir; eski açıklamanın kutuda kalması
            // yanlış veri kaydetmeye yol açar.
            _txtAciklama.Clear();

            OdemeleriYukle();   // liste ve özet tazelensin
        }
        catch (Exception hata)
        {
            HataGoster("Ödeme kaydedilemedi.", hata);
        }
    }

    private void OdemeSil(object? gonderen, EventArgs olay)
    {
        var secili = SeciliOdeme();
        if (secili is null) return;

        // Silme geri alınamaz — mutlaka onay sor, varsayılan "Hayır" olsun.
        var cevap = MessageBox.Show(this,
            $"{secili.OdemeTarihi:d} tarihli {secili.Tutar:N2} TL tutarındaki " +
            "ödeme kaydı silinecek.\n\nBu işlem geri alınamaz. Devam edilsin mi?",
            "Ödemeyi Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (cevap != DialogResult.Yes) return;

        try
        {
            OdemeDeposu.Sil(secili.Id);
            OdemeleriYukle();
        }
        catch (Exception hata)
        {
            HataGoster("Ödeme silinemedi.", hata);
        }
    }

    private void HataGoster(string baslik, Exception hata)
    {
        MessageBox.Show(this,
            $"{baslik}\n\nTeknik ayrıntı:\n{hata.Message}",
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
