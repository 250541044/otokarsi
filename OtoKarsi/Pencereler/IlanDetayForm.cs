using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Bir ilanın bütün bilgileri. Müşteri buradan kiralar, favoriye ekler ya da yazar; ilanın sahibi düzenler, yayından kaldırır ya da siler.</summary>
public class IlanDetayForm : OtoForm
{
    private readonly Ilan _ilan;
    private readonly Arac _arac;

    public IlanDetayForm(Ilan ilan, Arac arac)
    {
        (_ilan, _arac) = (ilan, arac);
        if (Uygulama.Hesap?.Id != ilan.KurumId) Sessizce(() => Uygulama.Db.Ilanlar.GoruntulendiSay(ilan.Id));
        KurumPuani? puan = null;
        Sessizce(() => puan = Uygulama.Db.Talepler.Puan(ilan.KurumId));
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = $"{arac.TamAd} · {ilan.DurumAdi}";
        ClientSize = new Size(1120, 700);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        var foto = new PictureEdit { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Image = Resimler.IlanFotografi(ilan, 1280, 720) };
        foto.Properties.SizeMode = PictureSizeMode.Zoom;
        foto.Properties.ShowMenu = false;
        foto.BackColor = Tema.Renk("Zemin");
        Koseler.Yuvarla(foto);
        var sol = new PanelControl { Dock = DockStyle.Left, Width = 480, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(16, 0, 0, 0) };
        sol.Controls.Add(foto);

        var bilgi = new HtmlContentControl { Dock = DockStyle.Fill, AllowContentSelection = DefaultBoolean.True };
        bilgi.DataContext = new
        {
            Marka = arac.Marka.ToUpperInvariant(), arac.Model, Fiyat = Dil.Cevir(ilan.FiyatMetni), Durum = Dil.Cevir(ilan.DurumAdi),
            Donanim = ilan.Donanim == "" ? "" : Dil.Cevir($"{ilan.Donanim} paketi"), Donanimlar = Dil.Cevir($"Donanımlar: {(ilan.Donanimlar is { } d ? string.Join(", ", d) : "belirtilmedi")}"), Kurum = ilan.Kurum is { } k ? k.Unvan : "", Iletisim = $"{ilan.Kurum?.Telefon} · {ilan.Sehir}",
            Puan = Dil.Cevir(puan?.Metin ?? "Henüz yorum yok"), Tanitim = string.Join(" · ", new[] { ilan.Kurum?.Adres, ilan.Kurum?.CalismaSaatleri, ilan.Kurum?.Hakkinda }.Where(b => !string.IsNullOrWhiteSpace(b))),
            Aciklama = ilan.Aciklama is "" or OrnekVeri.Not ? Dil.Cevir(ilan.Aciklama == "" ? "Açıklama yazılmamış." : ilan.Aciklama) : ilan.Aciklama, Tarih = Dil.Cevir($"İlan tarihi: {ilan.Tarih.ToLocalTime():d MMMM yyyy}"),
            Foto = Dil.Cevir(ilan.FotografNo > 0 ? "Fotoğrafı kurum ekledi." : $"Temsili fotoğraf: {arac.FotografKunyesi}")
        };
        bilgi.HtmlTemplate.Set(Sablon(ilan, arac), Stil);
        Controls.AddRange([bilgi, sol, Dugmeler(puan is not null)]);
        ResumeLayout(false);
    }

    private PanelControl Dugmeler(bool puanVar)
    {
        var serit = new PanelControl { Dock = DockStyle.Bottom, Height = 62, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12) };
        CancelButton = Ekle("Kapat", () => DialogResult = DialogResult.Cancel);
        var sahibi = Uygulama.Hesap is KurumHesabi kurum && kurum.Id == _ilan.KurumId ? kurum : null;
        if (sahibi is not null)
        {
            Ekle(_ilan.Yayinda ? "Yayından kaldır" : "Yayınla", () => YayiniDegistir(sahibi));
            Ekle("Düzenle", () =>
            {
                using var form = new IlanForm(_ilan, sahibi);
                if (form.ShowDialog(this) == DialogResult.OK) DialogResult = DialogResult.OK;
            });
        }
        if (sahibi is not null || Uygulama.Hesap is { AraclariYonetebilir: true }) Ekle("Sil", Sil);
        if (Uygulama.Hesap is null or KullaniciHesabi)
        {
            Ekle("Mesaj yaz", MesajYaz);
            SimpleButton favori = null!;
            favori = Ekle(FavoriYazisi(Uygulama.Hesap is not null && Uygulama.Db.Favoriler.Numaralar(Uygulama.Hesap.Id).Contains(_ilan.Id)), () =>
            {
                if (MusteriMi()) Bildir(() => favori.Text = FavoriYazisi(Uygulama.Db.Favoriler.Degistir(_ilan.Id, Uygulama.Hesap!)));
            });
        }
        if (puanVar) Ekle("Yorumlar", YorumlariGoster);
        if (_ilan.Kurum?.Konum is { } konum)
            Ekle("Yol tarifi", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(konum.YolTarifi) { UseShellExecute = true }));
        if (_ilan.Yayinda && (Uygulama.Hesap is null or KullaniciHesabi)) Tema.AnaDugme(Ekle("Kirala", TalepGonder), "Kirala");
        return serit;

        SimpleButton Ekle(string yazi, Action is_)
        {
            var dugme = new SimpleButton { Text = yazi, Dock = DockStyle.Right, Width = 146 };
            dugme.Click += (_, _) => is_();
            if (serit.Controls.Count > 0) serit.Controls.Add(new PanelControl { Dock = DockStyle.Right, Width = 8, BorderStyle = BorderStyles.NoBorder });
            serit.Controls.Add(dugme);
            return dugme;
        }
    }

    private static string FavoriYazisi(bool favori) => favori ? "♥ Favorilerde" : "♡ Favorilere ekle";

    /// <summary>Müşteri giriş yapmamışsa önce giriş penceresi açılır.</summary>
    private bool MusteriMi() => Uygulama.Hesap is KullaniciHesabi || (Uygulama.Hesap is null && GirisForm.Ac(this) && Uygulama.Hesap is KullaniciHesabi);

    private void TalepGonder()
    {
        if (!MusteriMi()) return;
        Bildir(() =>
        {
            using var form = new KiralaForm(_ilan, _arac);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            Kutucuk.Goster(this, "Talebin kuruma gitti. Cevabı Hesabım sayfasından takip edebilirsin.", "Kirala", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        });
    }

    private void MesajYaz()
    {
        if (!MusteriMi()) return;
        using var form = new MetinForm($"Mesaj yaz: {_ilan.Kurum?.Unvan}", $"Konu: {_arac.TamAd} · {_ilan.FiyatMetni}", "Gönder", true,
            metin => Uygulama.Db.Mesajlar.Gonder(Uygulama.Hesap!, _ilan.KurumId, metin, $"{_arac.TamAd} · {_ilan.FiyatMetni}"));
        if (form.ShowDialog(this) == DialogResult.OK)
            Kutucuk.Goster(this, "Mesajın gitti. Cevap Hesabım sayfasındaki Mesajlar bölümüne gelir.", "Mesaj yaz", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void YorumlariGoster() => Bildir(() =>
    {
        var yorumlar = Uygulama.Db.Talepler.Yorumlar(_ilan.KurumId).Take(8).Select(y => $"{y.Yildizlar}  {y.Yazan}\n{(y.Yorum == "" ? "Yorum yazmamış." : y.Yorum)}");
        Kutucuk.Goster(this, string.Join("\n\n", yorumlar), $"Yorumlar: {_ilan.Kurum?.Unvan}", MessageBoxButtons.OK, MessageBoxIcon.None);
    });

    private void Bildir(Action is_)
    {
        try { is_(); }
        catch (KayitHatasi hata) { Kutucuk.Goster(this, hata.Message, "İlan", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }

    /// <summary>Sayaç ve puan yan bilgidir, okunamazsa ilan yine açılır.</summary>
    private static void Sessizce(Action is_)
    {
        try { is_(); }
        catch (KayitHatasi) { }
    }

    private void YayiniDegistir(KurumHesabi sahibi)
    {
        _ilan.Yayinda = !_ilan.Yayinda;
        if (!Dene(() => Uygulama.Db.Ilanlar.Kaydet(_ilan, sahibi))) _ilan.Yayinda = !_ilan.Yayinda;
    }

    private void Sil()
    {
        var cevap = Kutucuk.Goster(this, "Bu ilan silinsin mi? Bu işlem geri alınamaz.", "İlanı sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (cevap == DialogResult.Yes) Dene(() => Uygulama.Db.Ilanlar.Sil(_ilan.Id, Uygulama.Hesap!));
    }

    private bool Dene(Action is_)
    {
        try
        {
            is_();
            DialogResult = DialogResult.OK;
            return true;
        }
        catch (KayitHatasi hata)
        {
            Kutucuk.Goster(this, hata.Message, "İlan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    /// <summary>Bilgi satırları ikişerli dizilir. Bu değerler listeden ya da sayı kutusundan gelir; elle yazılan metinler şablona değil DataContext'e konur.</summary>
    private static string Satirlar(Ilan ilan, Arac arac)
    {
        (string Ad, string? Deger)[] bilgiler =
        [
            ("Yıl", ilan.Yil.ToString()), ("Kilometre", $"{ilan.Kilometre:N0} km"), ("Yakıt", ilan.Yakit), ("Vites", ilan.Vites.ToString()), ("Renk", ilan.Renk),
            ilan.Beygir is { } b ? ("Güç", $"{b:N0} hp") : ("Güç (örnek)", $"{arac.Beygir:N0} hp"), .. ilan.Ayrintilar()
        ];
        return string.Concat(bilgiler.Chunk(2).Select(c => "<div class='satir'>" + string.Concat(c.Select(x =>
            $"<div class='etiket'>{Dil.Cevir(x.Ad)}</div><div class='{(x.Deger is null ? "deger yok" : "deger")}'>{Dil.Cevir(x.Deger ?? "Belirtilmedi")}</div>")) + "</div>"));
    }

    private static string Sablon(Ilan ilan, Arac arac) => $$$"""
        <div class='kutu'>
          <div class='marka'>${Marka}</div>
          <div class='model'>${Model}</div>
          <div class='soluk'>${Donanim}</div>
          <div class='fiyat'>${Fiyat}</div>
          <div class='durum'>${Durum}</div>
          {{{Satirlar(ilan, arac)}}}
          <div class='donanim'>${Donanimlar}</div>
          <div class='aciklama'>${Aciklama}</div>
          <div class='kurum'>${Kurum}</div>
          <div class='puan'>${Puan}</div>
          <div>${Iletisim}</div>
          <div class='soluk'>${Tanitim}</div>
          <div class='soluk'>${Tarih}</div>
          <div class='soluk'>${Foto}</div>
        </div>
        """;

    private string DurumRengi => !_ilan.Yayinda ? Renkler.Kod("Soluk") : Renkler.Kod(_ilan.Kirada ? "Kirada" : "Musait");

    private string Stil => $$"""
        .kutu { display: flex; flex-direction: column; padding: 20px 26px; font-family: 'Segoe UI'; font-size: 14px; color: {{Renkler.Kod("Metin2")}}; }
        .marka { font-size: 12px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .model { font-size: 28px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .fiyat { font-size: 21px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; margin: 4px 0px 6px 0px; }
        .durum { font-size: 14px; font-family: 'Segoe UI Semibold'; color: {{DurumRengi}}; margin-bottom: 12px; }
        .satir { display: flex; flex-direction: row; padding: 4px 0px; }
        .deger { width: 125px; color: {{Renkler.Kod("Metin")}}; }
        .yok { color: {{Renkler.Kod("Soluk")}}; }
        .donanim { margin-top: 8px; }
        .etiket { width: 145px; color: {{Renkler.Kod("Soluk")}}; }
        .aciklama { margin: 12px 0px; padding: 12px; border-radius: 8px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .puan { font-size: 13px; color: {{Renkler.Kod("VurguYazi")}}; }
        .kurum { font-size: 16px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .soluk { font-size: 12px; color: {{Renkler.Kod("Soluk")}}; margin-top: 4px; }
        """;
}
