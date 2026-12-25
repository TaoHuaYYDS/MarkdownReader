using System.Collections.ObjectModel;
using MarkdownReader.App.Common;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed class TypographyViewModel : ViewModelBase
{
    private double _fontSize = 16;
    private double _lineHeight = 1.75;
    private string? _fontFamily;
    private ReadingWidthMode _readingWidth = ReadingWidthMode.Fluid;
    private string _selectedFontOption = UiText.FollowSystemFont;
    private string _selectedReadingWidthOption = UiText.WidthFluid;
    private bool _initializing;

    public TypographyViewModel()
    {
        ReadingWidthOptions = new[] { UiText.WidthFluid, UiText.WidthComfortable };
    }

    public event EventHandler? Changed;

    public ObservableCollection<string> FontOptions { get; } = new();

    public IReadOnlyList<string> ReadingWidthOptions { get; }

    public double FontSize => _fontSize;

    public double LineHeight => _lineHeight;

    public string FontSizeText => $"{_fontSize:0} px";

    public string LineHeightText => $"{_lineHeight:0.00}";

    public ReadingWidthMode ReadingWidth => _readingWidth;

    public string SelectedFontOption
    {
        get => _selectedFontOption;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? UiText.FollowSystemFont : value;
            if (!SetProperty(ref _selectedFontOption, normalized))
            {
                return;
            }

            _fontFamily = normalized == UiText.FollowSystemFont ? null : normalized;
            RaiseChanged();
        }
    }

    public string SelectedReadingWidthOption
    {
        get => _selectedReadingWidthOption;
        set
        {
            var normalized = value == UiText.WidthComfortable ? UiText.WidthComfortable : UiText.WidthFluid;
            if (!SetProperty(ref _selectedReadingWidthOption, normalized))
            {
                return;
            }

            _readingWidth = normalized == UiText.WidthComfortable ? ReadingWidthMode.Comfortable : ReadingWidthMode.Fluid;
            RaiseChanged();
        }
    }

    public void Initialize(AppSettings settings, IReadOnlyList<string> installedFonts)
    {
        _initializing = true;
        try
        {
            FontOptions.Clear();
            FontOptions.Add(UiText.FollowSystemFont);
            foreach (var font in installedFonts)
            {
                if (!string.IsNullOrWhiteSpace(font) && !FontOptions.Contains(font))
                {
                    FontOptions.Add(font);
                }
            }

            _fontSize = Math.Clamp(settings.FontSize, BaseData.FontSizeMin, BaseData.FontSizeMax);
            _lineHeight = SnapLineHeight(settings.LineHeight);
            var matchedFont = string.IsNullOrWhiteSpace(settings.FontFamily)
                ? null
                : FontOptions.Skip(1).FirstOrDefault(f => f.Equals(settings.FontFamily, StringComparison.OrdinalIgnoreCase));
            _fontFamily = matchedFont;
            _readingWidth = settings.ReadingWidth == ReadingWidthMode.Comfortable ? ReadingWidthMode.Comfortable : ReadingWidthMode.Fluid;
            _selectedFontOption = matchedFont ?? UiText.FollowSystemFont;
            _selectedReadingWidthOption = _readingWidth == ReadingWidthMode.Comfortable ? UiText.WidthComfortable : UiText.WidthFluid;
        }
        finally
        {
            _initializing = false;
        }

        OnPropertyChanged(nameof(FontSize));
        OnPropertyChanged(nameof(FontSizeText));
        OnPropertyChanged(nameof(LineHeight));
        OnPropertyChanged(nameof(LineHeightText));
        OnPropertyChanged(nameof(ReadingWidth));
        OnPropertyChanged(nameof(SelectedFontOption));
        OnPropertyChanged(nameof(SelectedReadingWidthOption));
    }

    public void IncreaseFont() => SetFontSize(_fontSize + 1);

    public void DecreaseFont() => SetFontSize(_fontSize - 1);

    public void IncreaseLineHeight() => SetLineHeight(_lineHeight + BaseData.LineHeightStep);

    public void DecreaseLineHeight() => SetLineHeight(_lineHeight - BaseData.LineHeightStep);

    public void ResetAll()
    {
        _fontSize = 16;
        _lineHeight = 1.75;
        _fontFamily = null;
        _readingWidth = ReadingWidthMode.Fluid;
        _selectedFontOption = UiText.FollowSystemFont;
        _selectedReadingWidthOption = UiText.WidthFluid;
        OnPropertyChanged(nameof(FontSize));
        OnPropertyChanged(nameof(FontSizeText));
        OnPropertyChanged(nameof(LineHeight));
        OnPropertyChanged(nameof(LineHeightText));
        OnPropertyChanged(nameof(ReadingWidth));
        OnPropertyChanged(nameof(SelectedFontOption));
        OnPropertyChanged(nameof(SelectedReadingWidthOption));
        RaiseChanged();
    }

    public ReaderTypography ToTypography()
    {
        return new ReaderTypography(_fontSize, _fontFamily, _lineHeight, _readingWidth);
    }

    public void ApplyTo(AppSettings settings)
    {
        settings.FontSize = _fontSize;
        settings.FontFamily = _fontFamily;
        settings.LineHeight = _lineHeight;
        settings.ReadingWidth = _readingWidth;
    }

    private void SetFontSize(double value)
    {
        var next = Math.Round(Math.Clamp(value, BaseData.FontSizeMin, BaseData.FontSizeMax), MidpointRounding.AwayFromZero);
        if (Math.Abs(next - _fontSize) < 0.001)
        {
            return;
        }

        _fontSize = next;
        OnPropertyChanged(nameof(FontSize));
        OnPropertyChanged(nameof(FontSizeText));
        RaiseChanged();
    }

    private void SetLineHeight(double value)
    {
        var next = SnapLineHeight(value);
        if (Math.Abs(next - _lineHeight) < 0.001)
        {
            return;
        }

        _lineHeight = next;
        OnPropertyChanged(nameof(LineHeight));
        OnPropertyChanged(nameof(LineHeightText));
        RaiseChanged();
    }

    private static double SnapLineHeight(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return 1.75;
        }

        var clamped = Math.Clamp(value, BaseData.LineHeightMin, BaseData.LineHeightMax);
        return Math.Round(Math.Round(clamped / BaseData.LineHeightStep, MidpointRounding.AwayFromZero) * BaseData.LineHeightStep, 2);
    }

    private void RaiseChanged()
    {
        if (!_initializing)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
