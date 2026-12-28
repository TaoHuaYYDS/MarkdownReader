using Avalonia.Controls;
using MarkdownReader.App.Common;

namespace MarkdownReader.App.Views;

public partial class SettingsAboutView : UserControl
{
    public SettingsAboutView()
    {
        InitializeComponent();
        AppNameText.Text = UiText.WindowTitleDefault;
        VersionText.Text = string.Format(UiText.AboutVersionFormat, AppInfo.Version);
        DescriptionText.Text = UiText.AboutDescription;
        LicenseLabelText.Text = UiText.AboutLicenseLabel;
        LicenseValueText.Text = UiText.AboutLicenseValue;
        CopyrightLabelText.Text = UiText.AboutCopyrightLabel;
        CopyrightValueText.Text = UiText.AboutCopyrightValue;
    }
}
