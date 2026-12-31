using System.Windows.Controls;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Kurum panelinin üstündeki sayı kartları.</summary>
public partial class OzetKartlari : UserControl
{
    public OzetKartlari()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
    }

    public void Goster(KurumOzeti o) => Kartlar.ItemsSource = new KeyValuePair<string, string>[]
    {
        new("Bekleyen talep", $"{o.BekleyenTalep:N0}"), new("Okunmamış mesaj", $"{o.OkunmamisMesaj:N0}"),
        new("Yayındaki ilan", $"{o.Yayinda:N0} / {o.Ilan:N0}"), new("Tamamlanan işler", $"₺ {o.Ciro:N0}"),
        new("Görüntülenme", $"{o.Goruntulenme:N0}"), new("Favoriye ekleyen", $"{o.Favori:N0}"),
        new("Müşteri puanı", o.Puan is { } p ? $"★ {p:0.0}" : "Henüz yok"), new("Yorum", $"{o.PuanSayisi:N0}")
    };
}
