// ============================================================================
//  DaireDuzenleFormu.cs  —  Daire ekleme / düzenleme diyaloğu
// ============================================================================
//
//  BU DOSYADA ÖĞRENECEKLERİN
//   1) Modal diyalog nasıl yazılır, sonucu çağırana nasıl bildirilir
//   2) DialogResult ve AcceptButton / CancelButton
//   3) Girdi doğrulama (validation) ve kullanıcıyı hataya düşürmeme
//   4) Aynı nesnenin hem giriş hem çıkış olarak kullanılması
//
//  ÇALIŞMA MANTIĞI
//  Bu form kendi başına veritabanına HİÇBİR ŞEY yazmaz. Sadece kullanıcıdan
//  bilgi toplar ve verilen Daire nesnesini doldurur. Kaydetme işini çağıran
//  taraf (AnaForm) yapar.
//
//  Neden böyle? Çünkü "ekran" ile "veri" ayrı sorumluluklardır. Bu form
//  yarın bambaşka bir yerde kullanılabilir; nereye kaydedileceğini bilmek
//  zorunda değil. Buna "tek sorumluluk ilkesi" (single responsibility) denir.
// ============================================================================

using ApartmanTakip.Modeller;
using ApartmanTakip.Veri;

namespace ApartmanTakip.Formlar;

/// <summary>Tek bir dairenin bilgilerini girmek/düzenlemek için modal diyalog.</summary>
public class DaireDuzenleFormu : Form
{
    // Üzerinde çalıştığımız nesne. Kullanıcı "Kaydet"e basarsa
    // bu nesnenin içi doldurulmuş olarak çağırana döner.
    private readonly Daire _daire;

    // Yeni kayıt mı, mevcut kaydın düzenlemesi mi? Başlık ve bazı
    // kontrollerin davranışı buna göre değişiyor.
    private readonly bool _yeniKayit;

    // ---- Giriş kontrolleri ----
    private readonly TextBox _txtDaireNo = new();
    private readonly NumericUpDown _numKat = new();
    private readonly TextBox _txtSahip = new();
    private readonly TextBox _txtTelefon = new();
    private readonly NumericUpDown _numAidat = new();
    private readonly TextBox _txtAciklama = new();
    private readonly CheckBox _chkAktif = new();
    private readonly Button _btnKaydet = new();
    private readonly Button _btnIptal = new();

    /// <param name="daire">Doldurulacak nesne. Düzenlemede mevcut değerlerle gelir.</param>
    /// <param name="yeniKayit">true ise başlık "Yeni Daire", false ise "Daire Düzenle".</param>
    public DaireDuzenleFormu(Daire daire, bool yeniKayit)
    {
        _daire = daire;
        _yeniKayit = yeniKayit;

        EkraniKur();
        DegerleriYukle();
    }

    // ==================================================================
    //  EKRAN KURULUMU
    // ==================================================================

    private void EkraniKur()
    {
        Text = _yeniKayit ? "Yeni Daire" : $"Daire Düzenle — {_daire.DaireNo}";
        Font = new Font("Segoe UI", 10F);
        Width = 480;
        Height = 520;

        // FormBorderStyle.FixedDialog -> kullanıcı pencereyi
        // boyutlandıramasın. Diyaloglarda standart davranış: içerik sabit,
        // esnemesine gerek yok.
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        // CenterParent -> diyalog, kendisini açan pencerenin ortasında çıksın.
        // (CenterScreen olsaydı ekranın ortasında açılır, kullanıcı gözünü
        // ana pencereden diyaloğa taşırken kaybederdi.)
        StartPosition = FormStartPosition.CenterParent;

        // ---- Alanların yerleşimi: 2 sütunlu tablo ----
        //  sol sütun  -> etiket ("Daire No:")
        //  sağ sütun  -> giriş kontrolü (TextBox vb.)
        var duzen = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 8,
            Padding = new Padding(18)
        };
        // Sol sütun sabit genişlikte, sağ sütun kalanı kapsın.
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Her satır içeriği kadar yer kaplasın. Stil tanımlamazsak
        // TableLayoutPanel satırları eşit bölmeye çalışır ve tek satırlık
        // bir metin kutusu gereksiz yere uzar.
        for (int i = 0; i < duzen.RowCount; i++)
            duzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // ---- Sayısal kontrollerin sınırları ----
        //
        //  NumericUpDown, kullanıcının sayı dışında bir şey yazmasını
        //  ENGELLER. TextBox kullanıp sonra int.Parse ile çevirmeye
        //  çalışsaydık, kullanıcı "abc" yazdığında hata yakalamamız
        //  gerekirdi. Doğru kontrolü seçmek, doğrulama kodu yazmaktan iyidir.
        _numKat.Minimum = -5;         // bodrum katlar için negatif
        _numKat.Maximum = 100;
        _numKat.Value = 1;

        // ★ NumericUpDown.Value zaten "decimal" tipindedir.
        // Para için decimal kullandığımızı hatırla (bkz. Veritabani.cs).
        // Yani aradan double geçmeden, hassasiyet kaybı olmadan okuyabiliyoruz.
        _numAidat.Minimum = 0;
        _numAidat.Maximum = 1_000_000;      // alt çizgi sadece okunabilirlik için:
                                            // 1_000_000 ile 1000000 aynı sayı.
        _numAidat.DecimalPlaces = 2;        // kuruş girilebilsin
        _numAidat.Increment = 50;           // ok tuşlarıyla 50'şer artsın
        _numAidat.ThousandsSeparator = true;
        _numAidat.TextAlign = HorizontalAlignment.Right;

        _txtDaireNo.MaxLength = 20;
        _txtSahip.MaxLength = 100;
        _txtTelefon.MaxLength = 25;

        // ---- Serbest not alanı ----
        // Multiline = true -> birden fazla satır yazılabilir.
        // ScrollBars.Vertical -> uzun notlarda kaydırma çubuğu çıksın.
        // WordWrap varsayılan olarak açık: satır sonuna gelince alt satıra geçer.
        _txtAciklama.Multiline = true;
        _txtAciklama.ScrollBars = ScrollBars.Vertical;
        _txtAciklama.Height = 70;
        _txtAciklama.MaxLength = 500;
        // PlaceholderText -> kutu boşken içinde soluk görünen ipucu metni.
        // Ayrı bir etiket koymaya gerek kalmadan ne yazılacağını anlatır.
        _txtAciklama.PlaceholderText = "Örn: Dükkan. Sahibi yurt dışında, oğlu ilgileniyor.";

        _chkAktif.Text = "Daire aktif (listede görünsün)";
        _chkAktif.AutoSize = true;

        // ---- Satırları ekle ----
        SatirEkle(duzen, 0, "Daire No *", _txtDaireNo);
        SatirEkle(duzen, 1, "Kat", _numKat);
        SatirEkle(duzen, 2, "Ev Sahibi", _txtSahip);
        SatirEkle(duzen, 3, "Telefon", _txtTelefon);
        SatirEkle(duzen, 4, "Aylık Aidat (TL)", _numAidat);
        SatirEkle(duzen, 5, "Açıklama / Not", _txtAciklama, sabitYukseklik: true);
        SatirEkle(duzen, 6, "", _chkAktif);

        // ---- Butonlar ----
        _btnKaydet.Text = "Kaydet";
        _btnKaydet.Width = 130;
        _btnKaydet.Height = 44;
        _btnKaydet.BackColor = Color.FromArgb(0, 120, 215);
        _btnKaydet.ForeColor = Color.White;
        _btnKaydet.FlatStyle = FlatStyle.Flat;
        _btnKaydet.FlatAppearance.BorderSize = 0;
        _btnKaydet.Cursor = Cursors.Hand;
        _btnKaydet.Click += Kaydet;

        _btnIptal.Text = "İptal";
        _btnIptal.Width = 110;
        _btnIptal.Height = 44;
        _btnIptal.Margin = new Padding(10, 0, 0, 0);
        _btnIptal.Cursor = Cursors.Hand;

        // ------------------------------------------------------------------
        //  ★ DialogResult — diyaloğun "cevabı"
        // ------------------------------------------------------------------
        //  Bir butonun DialogResult özelliğini ayarlarsan, o butona basılınca
        //  form OTOMATİK KAPANIR ve bu değer ShowDialog()'un dönüş değeri olur.
        //
        //  İptal butonuna bunu veriyoruz: iptalde yapılacak bir iş yok,
        //  doğrudan kapanabilir.
        //
        //  Kaydet butonuna VERMİYORUZ. Neden? Çünkü önce doğrulama yapmamız
        //  lazım. Otomatik kapansaydı, "Daire No boş" uyarısını gösterecek
        //  form çoktan kapanmış olurdu. Bunun yerine Kaydet() metodunun
        //  içinde, doğrulama geçerse DialogResult'ı elle atıyoruz.
        // ------------------------------------------------------------------
        _btnIptal.DialogResult = DialogResult.Cancel;

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,   // sağa yasla
            AutoSize = true,
            Margin = new Padding(0, 16, 0, 0)
        };
        // RightToLeft olduğu için ÖNCE eklenen SAĞDA durur.
        butonlar.Controls.Add(_btnKaydet);
        butonlar.Controls.Add(_btnIptal);

        duzen.Controls.Add(butonlar, 1, 7);

        Controls.Add(duzen);

        // ------------------------------------------------------------------
        //  Klavye kısayolları — kullanıcı faresiz de çalışabilsin
        // ------------------------------------------------------------------
        //  AcceptButton -> Enter'a basınca bu butona basılmış sayılır.
        //  CancelButton -> Esc'e basınca bu butona basılmış sayılır.
        //
        //  Bunlar Windows'un yerleşik beklentileridir. Ayarlamazsan
        //  kullanıcı Enter'a basar, hiçbir şey olmaz ve program bozuk sanır.
        //  Tek satırla büyük bir kullanılabilirlik farkı.
        // ------------------------------------------------------------------
        AcceptButton = _btnKaydet;
        CancelButton = _btnIptal;
    }

    /// <summary>Tabloya "etiket + kontrol" ikilisinden oluşan bir satır ekler.</summary>
    // 7 satırın hepsinde aynı 6 satırlık kodu tekrarlamamak için yazıldı.
    /// <param name="sabitYukseklik">
    /// true ise kontrolün kendi Height değeri korunur (çok satırlı metin
    /// kutusu gibi). false ise kontrol hücreyi doldurur.
    /// </param>
    private static void SatirEkle(TableLayoutPanel tablo, int satir, string etiket,
                                  Control kontrol, bool sabitYukseklik = false)
    {
        // Etiket boş geçilirse (onay kutusu satırı gibi) sadece kontrolü
        // koyuyoruz ama yine de sol hücreyi boş bir Label ile dolduruyoruz.
        // TableLayoutPanel hücreleri boş bırakılınca yerleşim kayabilir.
        var lbl = new Label
        {
            Text = etiket,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 10, 8, 10)
        };

        if (sabitYukseklik)
        {
            // Anchor Left|Right -> genişlikte esne, YÜKSEKLİKTE esneme.
            // Dock.Fill kullansaydık kontrol hücreyi tamamen doldurur,
            // biz de yüksekliği kontrol edemezdik.
            //
            // Anchor ile Dock arasındaki fark: Dock "kenara yapış ve doldur",
            // Anchor ise "kap büyürken şu kenarlara olan mesafeni koru".
            // İki kenara birden (Left+Right) tutturursan kontrol yatayda
            // esner; sadece Left'e tutturursan sabit genişlikte kalır.
            kontrol.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        }
        else
        {
            kontrol.Dock = DockStyle.Fill;
        }

        kontrol.Margin = new Padding(0, 6, 0, 6);

        tablo.Controls.Add(lbl, 0, satir);
        tablo.Controls.Add(kontrol, 1, satir);
    }

    // ==================================================================
    //  VERİ AKTARIMI
    // ==================================================================

    /// <summary>Daire nesnesindeki değerleri ekrandaki kontrollere yazar.</summary>
    // Düzenleme modunda mevcut bilgiler ekranda hazır gelsin diye.
    // Yeni kayıtta Daire nesnesi boş olduğu için alanlar da boş görünür.
    private void DegerleriYukle()
    {
        _txtDaireNo.Text = _daire.DaireNo;
        _txtSahip.Text = _daire.SahipAdi;
        _txtTelefon.Text = _daire.Telefon;
        _txtAciklama.Text = _daire.Aciklama;
        _chkAktif.Checked = _daire.Aktif;

        // Math.Clamp -> değeri alt ve üst sınır arasına sıkıştırır.
        // Neden gerekli? NumericUpDown'a sınırları dışında bir değer
        // atarsan ArgumentOutOfRangeException fırlatır ve program çöker.
        // Veritabanında (elle düzenleme sonucu) sınır dışı bir değer
        // varsa program açılmaz. Bu tek satır o riski kapatıyor.
        _numKat.Value = Math.Clamp(_daire.KatNo, _numKat.Minimum, _numKat.Maximum);
        _numAidat.Value = Math.Clamp(_daire.AylikAidat, _numAidat.Minimum, _numAidat.Maximum);

        // Yeni kayıtta imleç ilk alanda hazır beklesin — kullanıcı
        // doğrudan yazmaya başlayabilsin, önce tıklamak zorunda kalmasın.
        ActiveControl = _txtDaireNo;
    }

    /// <summary>"Kaydet" butonu: doğrular, nesneyi doldurur, diyaloğu kapatır.</summary>
    private void Kaydet(object? gonderen, EventArgs olay)
    {
        // ------------------------------------------------------------------
        //  1) DOĞRULAMA (validation)
        // ------------------------------------------------------------------
        //  Kural: kullanıcıyı hata yapabileceği bir duruma hiç sokma;
        //  soktuysan da NE yapması gerektiğini açıkça söyle.
        //  "Geçersiz giriş" gibi mesajlar işe yaramaz — hangi alan, ne
        //  olmalı, onu söylemek gerekir.
        // ------------------------------------------------------------------

        var daireNo = _txtDaireNo.Text.Trim();

        // IsNullOrWhiteSpace -> null, "" ve "   " (sadece boşluk) durumlarını
        // tek seferde yakalar. Sadece  == ""  kontrolü yapsaydık kullanıcı
        // boşluk tuşuna basıp geçebilirdi.
        if (string.IsNullOrWhiteSpace(daireNo))
        {
            Uyar("Daire numarası boş bırakılamaz.", _txtDaireNo);
            return;   // return ile çıkıyoruz -> DialogResult atanmadı -> form KAPANMAZ
        }

        // ------------------------------------------------------------------
        //  Aynı daire numarası var mı?
        //
        //  Bu kural veritabanında da tanımlı (Daireler tablosunda
        //  DaireNo TEXT NOT NULL UNIQUE). Peki neden burada bir daha kontrol
        //  ediyoruz?
        //
        //  Çünkü ikisinin AMACI farklı:
        //    • Veritabanındaki UNIQUE -> DOĞRULUK garantisi. Hiçbir yoldan
        //      delinemez. Ama devreye girdiğinde kullanıcıya
        //      "SQLite Error 19: UNIQUE constraint failed" gibi anlaşılmaz
        //      bir mesaj gider.
        //    • Buradaki kontrol -> KULLANICI DENEYİMİ. Anlaşılır bir uyarı
        //      verir, imleci ilgili alana koyar.
        //
        //  Buna "katmanlı savunma" (defense in depth) denir: aynı kuralı
        //  farklı seviyelerde, farklı amaçlarla uygularsın. Üstteki kontrol
        //  nazik davranır, alttaki asla taviz vermez.
        // ------------------------------------------------------------------
        try
        {
            // Düzenleme modunda kendi kaydımızı hariç tutuyoruz, yoksa
            // daire kendi numarasıyla çakışıyor sanılır.
            if (DaireDeposu.DaireNoKullanimda(daireNo, haricId: _daire.Id))
            {
                Uyar($"\"{daireNo}\" numaralı bir daire zaten var.\n\n" +
                     "Her dairenin numarası benzersiz olmalı.", _txtDaireNo);
                return;
            }
        }
        catch (Exception hata)
        {
            MessageBox.Show(this,
                $"Daire numarası kontrol edilemedi.\n\nTeknik ayrıntı:\n{hata.Message}",
                "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Aidat 0 girilmişse uyar ama engelleme — bazı daireler gerçekten
        // muaf olabilir. Kullanıcıyı bilgilendir, kararı ona bırak.
        // Bu ayrım önemli: HATA engellenir, ŞÜPHELİ DURUM sorulur.
        if (_numAidat.Value == 0)
        {
            var cevap = MessageBox.Show(this,
                "Aylık aidat 0 TL olarak girildi.\n\nBu daire için aidat " +
                "tahakkuku çıkarılmayacak. Doğru mu?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (cevap != DialogResult.Yes)
            {
                _numAidat.Focus();
                _numAidat.Select(0, _numAidat.Text.Length);
                return;
            }
        }

        // ------------------------------------------------------------------
        //  2) NESNEYİ DOLDUR
        // ------------------------------------------------------------------
        //  _daire bir "class" olduğu için referansla geldi. Buradaki
        //  atamalar, çağıran taraftaki (AnaForm) nesneyi DOĞRUDAN değiştirir.
        //  Bu yüzden ayrıca "sonucu döndürmemize" gerek yok.
        //
        //  Bu davranış hem kolaylık hem tuzak. AnaForm'da düzenleme
        //  yaparken neden kopya çıkardığımızı hatırla — tam da bu yüzden.
        // ------------------------------------------------------------------
        _daire.DaireNo    = daireNo;
        _daire.KatNo      = (int)_numKat.Value;      // decimal -> int, açık cast şart
        _daire.SahipAdi   = _txtSahip.Text.Trim();
        _daire.Telefon    = _txtTelefon.Text.Trim();
        _daire.Aciklama   = _txtAciklama.Text.Trim();
        _daire.AylikAidat = _numAidat.Value;         // ikisi de decimal, cast gerekmez
        _daire.Aktif      = _chkAktif.Checked;

        // ------------------------------------------------------------------
        //  3) DİYALOĞU BAŞARIYLA KAPAT
        // ------------------------------------------------------------------
        //  DialogResult'a değer atamak formu KAPATIR. Ayrıca Close()
        //  çağırmaya gerek yok. ShowDialog() bu değeri döndürecek ve
        //  AnaForm "kullanıcı onayladı" diye anlayıp kaydedecek.
        // ------------------------------------------------------------------
        DialogResult = DialogResult.OK;
    }

    /// <summary>Uyarı gösterir ve imleci sorunlu alana taşır.</summary>
    // İmleci hatalı alana taşımak küçük ama önemli bir ayrıntı: kullanıcı
    // "Tamam"a bastıktan sonra nereye yazacağını aramak zorunda kalmıyor.
    private void Uyar(string mesaj, Control odaklanacak)
    {
        MessageBox.Show(this, mesaj, "Eksik veya Hatalı Bilgi",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

        odaklanacak.Focus();

        // Metin kutusuysa içindeki yazıyı seçili hâle getir ki kullanıcı
        // silmeden üzerine yazabilsin.
        if (odaklanacak is TextBox kutu) kutu.SelectAll();
        // "is TextBox kutu" -> pattern matching: "bu bir TextBox mı? Öyleyse
        // onu 'kutu' adıyla kullan." Ayrıca cast yazmaya gerek kalmıyor.
        // Uzun hâli:
        //     if (odaklanacak is TextBox) { ((TextBox)odaklanacak).SelectAll(); }
    }
}
