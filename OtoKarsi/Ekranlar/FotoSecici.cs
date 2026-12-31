using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi.Ekranlar;

/// <summary>Fotoğrafı gösterir ve bilgisayardan yenisini seçtirir.</summary>
public class FotoSecici : PanelControl
{
    private readonly PictureEdit _foto = new() { Dock = DockStyle.Top, Height = 190, BorderStyle = BorderStyles.NoBorder };

    /// <summary>Kullanıcının seçtiği dosya. Seçmediyse null.</summary>
    public string? YeniYol { get; private set; }

    public event Action? Secildi;

    public FotoSecici()
    {
        Dock = DockStyle.Right;
        Width = 320;
        BorderStyle = BorderStyles.NoBorder;
        Padding = new Padding(12);
        _foto.Properties.SizeMode = PictureSizeMode.Zoom;
        _foto.Properties.ShowMenu = false;
        _foto.Properties.NullText = "Fotoğraf yok";
        Koseler.Yuvarla(_foto);
        var sec = new SimpleButton { Text = "Fotoğraf seç", Dock = DockStyle.Top, Height = 40 };
        sec.Click += (_, _) => DosyaSor();
        Controls.Add(sec);
        Controls.Add(new PanelControl { Dock = DockStyle.Top, Height = 10, BorderStyle = BorderStyles.NoBorder });
        Controls.Add(_foto);
    }

    public void Goster(Image? resim) => _foto.Image = resim;

    /// <summary>Dosya resim değilse uyarır, eski fotoğraf kalır.</summary>
    public void Sec(string yol)
    {
        if (Resimler.Yukle(yol) is not { } resim)
        {
            Kutucuk.Goster(FindForm(), "Bu dosya resim olarak açılamadı.", "Fotoğraf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        YeniYol = yol;
        _foto.Image = resim;
        Secildi?.Invoke();
    }

    private void DosyaSor()
    {
        using var pencere = new OpenFileDialog { Title = Dil.Cevir("Araç fotoğrafı seç"), Filter = Dil.Cevir("Resimler") + "|*.jpg;*.jpeg;*.png" };
        if (pencere.ShowDialog(FindForm()) == DialogResult.OK) Sec(pencere.FileName);
    }
}
