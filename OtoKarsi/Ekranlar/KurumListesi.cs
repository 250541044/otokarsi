using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;

namespace OtoKarsi.Ekranlar;

/// <summary>Kurum başvuruları: yönetici onaylar ya da onayı kaldırır.</summary>
public class KurumListesi : HesapListesi<KurumHesabi>
{
    private readonly SimpleButton _onayla = new() { Dock = DockStyle.Right, Width = 170, Enabled = false };

    public KurumListesi() : base("Henüz kurum başvurusu yok.")
    {
        Sutun(nameof(KurumHesabi.Unvan), "Kurum adı");
        Sutun(nameof(KurumHesabi.KullaniciAdi), "Kullanıcı adı");
        Sutun(nameof(KurumHesabi.KurumTuruAdi), "Tür");
        Sutun(nameof(KurumHesabi.Telefon), "Telefon");
        Sutun(nameof(KurumHesabi.Sehir), "Şehir");
        Sutun(nameof(KurumHesabi.KayitTarihi), "Başvuru tarihi");
        // Onay kutusu yerine yazı göster
        Sutun(nameof(KurumHesabi.Onayli), "Durum").ColumnEdit = new RepositoryItemTextEdit();
        Gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(KurumHesabi.Onayli)) e.DisplayText = e.Value is true ? "Onaylı" : "Onay bekliyor";
        };
        _onayla.Click += (_, _) => OnayiDegistir();
        DugmeEkle(_onayla);
    }

    /// <summary>Onay bekleyen kurum sayısı değişince haber verir.</summary>
    public event Action<int>? BekleyenDegisti;

    protected override List<KurumHesabi> Oku()
    {
        var kurumlar = Uygulama.Db.Hesaplar.Kurumlar();
        BekleyenDegisti?.Invoke(kurumlar.Count(k => !k.Onayli));
        return kurumlar;
    }

    protected override void DugmeleriYenile()
    {
        base.DugmeleriYenile();
        _onayla.Enabled = Secili is not null;
        Tema.AnaDugme(_onayla, Secili?.Onayli == true ? "Onayı kaldır" : "Kurumu onayla");
    }

    private void OnayiDegistir()
    {
        if (Secili is not { } kurum) return;
        Uygulama.Db.Hesaplar.KurumOnayla(kurum.Id, !kurum.Onayli);
        Listele();
    }
}

/// <summary>Üye olan kullanıcılar.</summary>
public class KullaniciListesi : HesapListesi<KullaniciHesabi>
{
    public KullaniciListesi() : base("Henüz üye olan kullanıcı yok.")
    {
        Sutun(nameof(KullaniciHesabi.AdSoyad), "Ad soyad");
        Sutun(nameof(KullaniciHesabi.KullaniciAdi), "Kullanıcı adı");
        Sutun(nameof(KullaniciHesabi.KayitTarihi), "Üyelik tarihi");
    }

    protected override List<KullaniciHesabi> Oku() => Uygulama.Db.Hesaplar.Kullanicilar();
}
