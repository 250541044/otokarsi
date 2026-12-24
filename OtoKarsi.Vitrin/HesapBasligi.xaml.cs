using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Giriş ve üyelik pencerelerinin üstü: başlık, hesap türü seçimi ve kısa açıklama.</summary>
public partial class HesapBasligi : UserControl
{
    private static readonly Dictionary<HesapTuru, Geometry> Simgeler = new()
    {
        [HesapTuru.Kullanici] = Geometry.Parse("M12,3 A4.5,4.5 0 1 1 11.99,3 M3,21 C3,11.5 21,11.5 21,21"),
        [HesapTuru.Kurum] = Geometry.Parse("M4,21 V4 H14 V21 M14,10 H20 V21 M2,21 H22 M7.5,8 H10.5 M7.5,12 H10.5 M7.5,16 H10.5"),
        [HesapTuru.Yonetici] = Geometry.Parse("M12,2.5 L20,5.5 V11.5 C20,16.5 16.5,20 12,21.5 C7.5,20 4,16.5 4,11.5 V5.5 Z M8.5,12 L11,14.5 L15.5,9.5")
    };

    public event Action? TurSecildi;

    /// <summary>Tür verilmezse seçim satırı görünmez.</summary>
    public HesapBasligi(string baslik, params HesapTuru[] turler)
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        Baslik.Text = baslik;
        Secici.Visibility = turler.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        foreach (var tur in turler)
        {
            var dugme = new RadioButton { Content = tur.Ad(), Tag = Simgeler[tur], Style = (Style)Resources["TurDugme"] };
            dugme.Checked += (_, _) => { Secili = tur; TurSecildi?.Invoke(); };
            Turler.Children.Add(dugme);
        }
    }

    public HesapTuru Secili { get; private set; }

    public void Sec(HesapTuru tur)
    {
        Secili = tur;
        foreach (RadioButton dugme in Turler.Children) dugme.IsChecked = Equals(dugme.Content, tur.Ad());
    }

    public void AciklamaYaz(string metin) => Aciklama.Text = metin;
}
