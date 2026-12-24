using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace OtoKarsi.Pencereler;

/// <summary>Yönetici girişi. Hiç kullanıcı yoksa ilk yönetici hesabını oluşturur.</summary>
public class GirisForm : XtraForm
{
    private const int EnKisaSifre = 6;

    private readonly bool _ilkHesap = !Uygulama.Db.KullaniciVarMi();
    private readonly TextEdit _ad = new(), _sifre = new(), _tekrar = new();
    private readonly SimpleButton _tamam = new();
    private readonly LabelControl _mesaj = new() { Text = " " };
    private readonly DXErrorProvider _hatalar = new();

    public GirisForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = _ilkHesap ? "Yönetici hesabı oluştur" : "Giriş yap";
        ClientSize = new Size(400, _ilkHesap ? 325 : 220);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _hatalar.ContainerControl = this;

        _sifre.Properties.UseSystemPasswordChar = _tekrar.Properties.UseSystemPasswordChar = true;
        Tema.AnaDugme(_tamam, _ilkHesap ? "Hesabı oluştur" : "Giriş yap");
        _tamam.Click += (_, _) => Onayla();
        AcceptButton = _tamam;

        var duzen = new LayoutControl { Dock = DockStyle.Fill, AllowCustomization = false };
        duzen.Root.GroupBordersVisible = false;
        if (_ilkHesap)
        {
            var bilgi = new LabelControl { Text = "Araç ekleyip silmek için bir yönetici hesabı gerekiyor.\r\nŞifreni unutma, programdan sıfırlanamaz." };
            duzen.Root.AddItem("", bilgi).TextVisible = false;
        }
        duzen.Root.AddItem("Kullanıcı adı", _ad).TextLocation = Locations.Top;
        duzen.Root.AddItem("Şifre", _sifre).TextLocation = Locations.Top;
        if (_ilkHesap) duzen.Root.AddItem("Şifre (tekrar)", _tekrar).TextLocation = Locations.Top;
        _mesaj.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        duzen.Root.AddItem("", _mesaj).TextVisible = false;
        duzen.Root.AddItem("", _tamam).TextVisible = false;
        duzen.Root.AddItem(new EmptySpaceItem());
        Controls.Add(duzen);
        ResumeLayout(false);
    }

    private void Onayla()
    {
        _hatalar.ClearErrors();
        _mesaj.Text = " ";
        if (_ad.Text.Trim() == "") Hata(_ad, "Kullanıcı adını yaz.");
        if (_sifre.Text == "") Hata(_sifre, "Şifreni yaz.");
        if (_ilkHesap && _sifre.Text != "" && _sifre.Text.Length < EnKisaSifre) Hata(_sifre, $"Şifre en az {EnKisaSifre} karakter olmalı.");
        if (_ilkHesap && _tekrar.Text != _sifre.Text) Hata(_tekrar, "Şifreler aynı değil.");
        if (_hatalar.HasErrors) return;

        if (_ilkHesap) Uygulama.Db.KullaniciEkle(_ad.Text, _sifre.Text);
        else if (!Uygulama.Db.GirisDogruMu(_ad.Text, _sifre.Text))
        {
            Hata(_sifre, "Kullanıcı adı veya şifre yanlış.");
            _sifre.SelectAll();
            _sifre.Focus();
            return;
        }
        Uygulama.KullaniciAyarla(_ad.Text.Trim());
        DialogResult = DialogResult.OK;
    }

    private void Hata(Control kutu, string mesaj)
    {
        _hatalar.SetError(kutu, mesaj);
        if (_mesaj.Text == " ") _mesaj.Text = mesaj; // düğmenin üstünde ilk hata yazar
    }
}
