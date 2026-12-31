using System.Windows.Forms.Integration;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Karşılaştırılacak araçların seçildiği pencere.</summary>
public class AracSecForm : OtoForm
{
    private readonly AracSecici _secici = new();

    private AracSecForm(IReadOnlyList<int> secili, int yuva)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Karşılaştırılacak araçları seç";
        ClientSize = new Size(1140, 760);
        MinimumSize = new Size(820, 560);
        MinimizeBox = ShowInTaskbar = false;
        IconOptions.ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;
        Controls.Add(new ElementHost { Dock = DockStyle.Fill, Child = _secici });
        ResumeLayout(false);
        _secici.Bitti += () => DialogResult = DialogResult.OK;
        _secici.Vazgecildi += Close;
        _secici.Baslat(secili, yuva);
    }

    /// <param name="yuva">Hangi sıradaki araç için açıldığı (0, 1, 2).</param>
    /// <returns>Seçilen araçların numaraları. Vazgeçilirse null.</returns>
    public static List<int>? Sec(IWin32Window sahip, IReadOnlyList<int> secili, int yuva)
    {
        using var form = new AracSecForm(secili, yuva);
        return form.ShowDialog(sahip) == DialogResult.OK ? form._secici.Secilenler : null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
