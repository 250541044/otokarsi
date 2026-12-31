using System.Windows.Forms.Integration;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Bir rent a car ile sohbet penceresi. İlandan ve haritadan açılır; aynı yazışma Hesabım sayfasındaki Mesajlar bölümünde de durur.</summary>
public class SohbetForm : OtoForm
{
    private readonly MesajSayfasi _sohbet = new();

    private SohbetForm(int kurumId, string kurumAdi, Ilan? konu)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = $"Sohbet: {kurumAdi}";
        ClientSize = new Size(820, 720);
        MinimumSize = new Size(560, 520);
        MinimizeBox = ShowInTaskbar = false;
        IconOptions.ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        Controls.Add(new ElementHost { Dock = DockStyle.Fill, Child = _sohbet });
        ResumeLayout(false);
        _sohbet.TekKonusma(kurumId, konu);
    }

    /// <summary>Giriş yapılmamışsa önce giriş penceresi açılır. Rent a car'lara yalnızca müşteriler yazabilir.</summary>
    public static void Ac(IWin32Window sahip, int kurumId, string kurumAdi, Ilan? konu = null)
    {
        if (Uygulama.Hesap is null && !GirisForm.Ac(sahip)) return;
        if (Uygulama.Hesap is not KullaniciHesabi)
        {
            Kutucuk.Goster(sahip, "Rent a car'lara müşteri hesabıyla yazılır.", "Mesaj yaz", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new SohbetForm(kurumId, kurumAdi, konu);
        form.ShowDialog(sahip);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
