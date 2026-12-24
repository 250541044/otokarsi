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
        ClientSize = new Size(960, 640);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        var foto = new PictureEdit { Dock = DockStyle.Left, Width = 480, BorderStyle = BorderStyles.NoBorder, Image = Resimler.IlanFotografi(ilan, 1280, 720) };
        foto.Properties.SizeMode = PictureSizeMode.Zoom;
        foto.Properties.ShowMenu = false;

        var bilgi = new HtmlContentControl { Dock = DockStyle.Fill, AllowContentSelection = DefaultBoolean.True };
        bilgi.DataContext = new
        {
            Marka = arac.Marka.ToUpperInvariant(), arac.Model, Fiyat = ilan.FiyatMetni,
            Donanim = ilan.Donanim == "" ? "–" : ilan.Donanim, Yil = ilan.Yil.ToString(), Kilometre = $"{ilan.Kilometre:N0} km", ilan.Yakit,
            Vites = ilan.Vites.ToString(), ilan.Renk, Guc = $"{arac.Beygir:N0} hp", Kurum = ilan.Kurum is { } k ? $"{k.Unvan} ({k.KurumTuruAdi})" : "", Iletisim = $"{ilan.Kurum?.Telefon} · {ilan.Sehir}",
            Aciklama = ilan.Aciklama == "" ? "Açıklama yazılmamış." : ilan.Aciklama, Tarih = $"İlan tarihi: {ilan.Tarih.ToLocalTime():d MMMM yyyy}",
            Foto = ilan.FotografNo > 0 ? "Fotoğrafı kurum ekledi." : $"Temsili fotoğraf: {arac.FotografKunyesi}"
        };
        bilgi.HtmlTemplate.Set(Sablon, Stil);
        Controls.AddRange([bilgi, foto, Dugmeler()]);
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
        return serit;

        SimpleButton Ekle(string yazi, Action is_)
        {
            var dugme = new SimpleButton { Text = yazi, Dock = DockStyle.Right, Width = 150 };
            dugme.Click += (_, _) => is_();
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

    private const string Sablon = """
        <div class='kutu'>
          <div class='marka'>${Marka}</div>
          <div class='model'>${Model}</div>
          <div class='fiyat'>${Fiyat}</div>
          <div class='satir'><div class='etiket'>Donanım</div><div>${Donanim}</div></div>
          <div class='satir'><div class='etiket'>Yıl</div><div>${Yil}</div></div>
          <div class='satir'><div class='etiket'>Kilometre</div><div>${Kilometre}</div></div>
          <div class='satir'><div class='etiket'>Yakıt</div><div>${Yakit}</div></div>
          <div class='satir'><div class='etiket'>Vites</div><div>${Vites}</div></div>
          <div class='satir'><div class='etiket'>Renk</div><div>${Renk}</div></div>
          <div class='satir'><div class='etiket'>Güç (örnek)</div><div>${Guc}</div></div>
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
        .etiket { width: 130px; color: {{Renkler.Kod("Soluk")}}; }
        .aciklama { margin: 12px 0px; padding: 12px; border-radius: 8px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .kurum { font-size: 16px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .soluk { font-size: 12px; color: {{Renkler.Kod("Soluk")}}; margin-top: 4px; }
        """;
}
