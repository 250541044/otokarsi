using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Bir ilanın bütün bilgileri. İlanın sahibi buradan düzenler, yayından kaldırır ya da siler.</summary>
public class IlanDetayForm : XtraForm
{
    private readonly Ilan _ilan;

    public IlanDetayForm(Ilan ilan, Arac arac)
    {
        _ilan = ilan;
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = $"{arac.TamAd} · {ilan.TurAdi}";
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
            Marka = arac.Marka.ToUpperInvariant(), arac.Model, Fiyat = ilan.FiyatMetni,
            Donanim = ilan.Donanim == "" ? "" : $"{ilan.Donanim} paketi", Donanimlar = $"Donanımlar: {(ilan.Donanimlar is { } d ? string.Join(", ", d) : "belirtilmedi")}", Kurum = ilan.Kurum is { } k ? $"{k.Unvan} ({k.KurumTuruAdi})" : "", Iletisim = $"{ilan.Kurum?.Telefon} · {ilan.Sehir}",
            Aciklama = ilan.Aciklama == "" ? "Açıklama yazılmamış." : ilan.Aciklama, Tarih = $"İlan tarihi: {ilan.Tarih.ToLocalTime():d MMMM yyyy}",
            Foto = ilan.FotografNo > 0 ? "Fotoğrafı kurum ekledi." : $"Temsili fotoğraf: {arac.FotografKunyesi}"
        };
        bilgi.HtmlTemplate.Set(Sablon(ilan, arac), Stil);
        Controls.AddRange([bilgi, sol, Dugmeler()]);
        ResumeLayout(false);
    }

    private PanelControl Dugmeler()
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
        if (_ilan.Kurum?.Konum is { } konum)
            Ekle("Yol tarifi", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(konum.YolTarifi) { UseShellExecute = true }));
        return serit;

        SimpleButton Ekle(string yazi, Action is_)
        {
            var dugme = new SimpleButton { Text = yazi, Dock = DockStyle.Right, Width = 150 };
            dugme.Click += (_, _) => is_();
            if (serit.Controls.Count > 0) serit.Controls.Add(new PanelControl { Dock = DockStyle.Right, Width = 8, BorderStyle = BorderStyles.NoBorder });
            serit.Controls.Add(dugme);
            return dugme;
        }
    }

    private void YayiniDegistir(KurumHesabi sahibi)
    {
        _ilan.Yayinda = !_ilan.Yayinda;
        if (!Dene(() => Uygulama.Db.Ilanlar.Kaydet(_ilan, sahibi))) _ilan.Yayinda = !_ilan.Yayinda;
    }

    private void Sil()
    {
        var cevap = XtraMessageBox.Show(this, "Bu ilan silinsin mi? Bu işlem geri alınamaz.", "İlanı sil",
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
            XtraMessageBox.Show(this, hata.Message, "İlan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            $"<div class='etiket'>{x.Ad}</div><div class='{(x.Deger is null ? "deger yok" : "deger")}'>{x.Deger ?? "Belirtilmedi"}</div>")) + "</div>"));
    }

    private static string Sablon(Ilan ilan, Arac arac) => $$$"""
        <div class='kutu'>
          <div class='marka'>${Marka}</div>
          <div class='model'>${Model}</div>
          <div class='soluk'>${Donanim}</div>
          <div class='fiyat'>${Fiyat}</div>
          {{{Satirlar(ilan, arac)}}}
          <div class='donanim'>${Donanimlar}</div>
          <div class='aciklama'>${Aciklama}</div>
          <div class='kurum'>${Kurum}</div>
          <div>${Iletisim}</div>
          <div class='soluk'>${Tarih}</div>
          <div class='soluk'>${Foto}</div>
        </div>
        """;

    private static string Stil => $$"""
        .kutu { display: flex; flex-direction: column; padding: 20px 26px; font-family: 'Segoe UI'; font-size: 14px; color: {{Renkler.Kod("Metin2")}}; }
        .marka { font-size: 12px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .model { font-size: 28px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .fiyat { font-size: 21px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; margin: 4px 0px 12px 0px; }
        .satir { display: flex; flex-direction: row; padding: 4px 0px; }
        .deger { width: 125px; color: {{Renkler.Kod("Metin")}}; }
        .yok { color: {{Renkler.Kod("Soluk")}}; }
        .donanim { margin-top: 8px; }
        .etiket { width: 145px; color: {{Renkler.Kod("Soluk")}}; }
        .aciklama { margin: 12px 0px; padding: 12px; border-radius: 8px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .kurum { font-size: 16px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .soluk { font-size: 12px; color: {{Renkler.Kod("Soluk")}}; margin-top: 4px; }
        """;
}
