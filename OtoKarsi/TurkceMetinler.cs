using DevExpress.XtraEditors.Controls;

namespace OtoKarsi;

/// <summary>DevExpress'in kendi düğme yazılarının Türkçesi. İngilizce seçiliyken DevExpress'in kendi yazıları kalır.</summary>
public class TurkceMetinler : Localizer
{
    public override string GetLocalizedString(StringId id) => Dil.Ingilizce ? base.GetLocalizedString(id) : id switch
    {
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.XtraMessageBoxOkButtonText or StringId.OK => "Tamam",
        StringId.XtraMessageBoxCancelButtonText or StringId.Cancel => "Vazgeç",
        _ => base.GetLocalizedString(id)
    };
}
