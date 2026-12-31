using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Vitrin sayfalarındaki yazıları seçili dile çevirir. Bağlamalar ve kod Türkçe değerle çalışmaya devam eder.</summary>
public static class VitrinDil
{
    /// <summary>True yazılan metin çevrilmez: kişi adı ve mesaj gibi kullanıcının yazdıkları.</summary>
    public static readonly DependencyProperty OzgunProperty = DependencyProperty.RegisterAttached("Ozgun", typeof(bool), typeof(VitrinDil));

    private static bool _kuruldu;

    public static bool GetOzgun(DependencyObject oge) => (bool)oge.GetValue(OzgunProperty);
    public static void SetOzgun(DependencyObject oge, bool deger) => oge.SetValue(OzgunProperty, deger);

    /// <summary>Bütün metin öğeleri değerini almadan önce buradan geçer. Program açılırken bir kez çağrılır.</summary>
    public static void Kur()
    {
        if (_kuruldu) return;
        _kuruldu = true;
        DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).DesignerCoerceValueCallback = Cevir;
        DependencyPropertyDescriptor.FromProperty(Run.TextProperty, typeof(Run)).DesignerCoerceValueCallback = Cevir;
    }

    private static object Cevir(DependencyObject oge, object deger) =>
        Dil.Ingilizce && deger is string { Length: > 0 } yazi && !GetOzgun(oge) ? Dil.Cevir(yazi) : deger;
}
