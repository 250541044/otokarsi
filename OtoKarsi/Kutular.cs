using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi;

/// <summary>Birden çok ekranda aynı biçimde kullanılan seçim ve sayı kutuları.</summary>
public static class Kutular
{
    public const string TumMarkalar = "Tüm markalar", TumModeller = "Tüm modeller";

    public static void Sayi(SpinEdit kutu, decimal artis, decimal enCok, string bicim)
    {
        var p = kutu.Properties;
        p.Increment = artis;
        p.MinValue = 0;
        p.MaxValue = enCok;
        p.IsFloatValue = artis % 1 != 0;
        p.DisplayFormat.FormatType = FormatType.Numeric;
        p.DisplayFormat.FormatString = bicim;
    }

    /// <summary>Boş bırakılabilen sayı kutusu. Boş, bilgi yazılmadı demektir.</summary>
    public static void BosSayi(SpinEdit kutu, decimal artis, decimal enCok, string bicim, string bosYazi)
    {
        Sayi(kutu, artis, enCok, bicim);
        kutu.Properties.AllowNullInput = DefaultBoolean.True;
        kutu.Properties.NullValuePrompt = bosYazi;
        kutu.EditValue = null;
    }

    public static decimal? Deger(SpinEdit kutu) => kutu.EditValue is null or DBNull ? null : kutu.Value;

    /// <summary>Yalnızca listeden seçilebilen kutu.</summary>
    public static void Liste(ComboBoxEdit kutu, IEnumerable<string> secenekler, int satir = 12)
    {
        kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        kutu.Properties.DropDownRows = satir;
        Ceviri.Secenekler(kutu.Properties); // değer verilmeden önce bağlanır, yoksa ilk yazı Türkçe kalır
        Doldur(kutu, secenekler);
    }

    /// <summary>Seçenekleri yeniler. Eski seçim hâlâ varsa korunur, yoksa ilk seçeneğe döner.</summary>
    public static void Doldur(ComboBoxEdit kutu, IEnumerable<string> secenekler)
    {
        var eski = Metin(kutu);
        kutu.Properties.Items.Clear();
        kutu.Properties.Items.AddRange(secenekler.ToArray());
        var yer = kutu.Properties.Items.IndexOf(eski);
        kutu.SelectedIndex = -1;
        if (kutu.Properties.Items.Count > 0) kutu.SelectedIndex = Math.Max(0, yer);
    }

    /// <summary>Marka seçilince model kutusu o markanın modelleriyle dolar.</summary>
    public static void ModeliMarkayaBagla(ComboBoxEdit marka, ComboBoxEdit model)
    {
        Liste(model, [TumModeller], 14);
        model.Enabled = false;
        marka.SelectedIndexChanged += (_, _) =>
        {
            var secili = Secim(marka);
            Doldur(model, secili is null ? [TumModeller] : [TumModeller, .. Uygulama.Araclar.Modeller(secili)]);
            model.Enabled = secili is not null;
        };
    }

    /// <summary>İlk seçenek "hepsi" demektir, o zaman null döner.</summary>
    public static string? Secim(ComboBoxEdit kutu) => kutu.SelectedIndex <= 0 ? null : Metin(kutu);

    /// <summary>Seçili değer. Text özelliği seçili dildeki yazıyı verir, bu yüzden kayıtta kullanılmaz.</summary>
    public static string Metin(ComboBoxEdit kutu) => kutu.EditValue as string ?? "";
}
