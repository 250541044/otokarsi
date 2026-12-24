using System.Windows.Controls;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Giriş ve üyelik pencerelerinin sol yanı: logonun büyütülmüş hali ve hesabın ne işe yaradığı.</summary>
public partial class HesapPaneli : UserControl
{
    public HesapPaneli()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
    }

    public void Goster(HesapTuru tur) => (Baslik.Text, Aciklama.Text) = tur switch
    {
        HesapTuru.Kurum => ("Araçlarını ilana koy", "Satılık ve kiralık araçlarını yayınla, ilanlarını buradan yönet."),
        HesapTuru.Yonetici => ("Her şey kontrolünde", "Araç listesini düzenle, kurum başvurularını onayla."),
        _ => ("Araçları yan yana koy", "Modelleri karşılaştır, ilanlara bak, kararını rahat ver.")
    };
}
