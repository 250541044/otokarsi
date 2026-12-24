using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Media;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Bir aracın kartta gösterilecek yazıları ve fotoğrafı.</summary>
public class AracKarti(Arac arac, bool markaGoster, Action<int> karsilastir) : INotifyPropertyChanged
{
    private ImageSource? _foto;

    public Arac Arac { get; } = arac;
    public string Ad => markaGoster ? Arac.TamAd : Arac.Model;
    public string Bilgi => $"{Arac.Kasa} · {Arac.YakitMetni} · {Arac.Beygir:N0} hp";
    public string Fiyat => $"₺ {Arac.Fiyat:N0}";
    public string Kunye => Arac.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {Arac.FotografKunyesi}";
    public string Uretim => Arac.UretimYeri == "" ? "" : $"Üretim: {Arac.UretimYeri}";
    public ImageSource? Bayrak => Arac.UretimYeri == "" ? null : FotoYukle.Ac(MarkaListesi.BayrakYolu(MarkaListesi.BayrakKodu(Arac.UretimYeri)), 60);
    public ImageSource? Foto => _foto ??= Arac.Resim == "" ? null : FotoYukle.Ac(Arac.ResimYolu, FotoPiksel);
    public double FotoYuksekligi { get; init; } = 225;
    public int FotoPiksel { get; init; } = 760;
    public string DugmeYazisi => Uygulama.Karsilastirma.Contains(Arac.Id) ? "✓ Eklendi" : "Karşılaştır";
    public ICommand Karsilastir { get; } = new Komut(() => karsilastir(arac.Id));

    public event PropertyChangedEventHandler? PropertyChanged;

    public void DugmeyiYenile() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DugmeYazisi)));

    private class Komut(Action is_) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? p) => true;
        public void Execute(object? p) => is_();
    }
}
