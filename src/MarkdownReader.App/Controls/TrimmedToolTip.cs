using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MarkdownReader.App.Controls;

public static class TrimmedToolTip
{
    private const int ShowDelayMs = 150;
    private const int BetweenShowDelayMs = 50;
    private const double WidthTolerance = 0.5;

    public static readonly AttachedProperty<bool> ShowWhenTrimmedProperty =
        AvaloniaProperty.RegisterAttached<TextBlock, TextBlock, bool>("ShowWhenTrimmed");

    static TrimmedToolTip()
    {
        ShowWhenTrimmedProperty.Changed.AddClassHandler<TextBlock>(OnShowWhenTrimmedChanged);
    }

    public static bool GetShowWhenTrimmed(TextBlock textBlock) => textBlock.GetValue(ShowWhenTrimmedProperty);

    public static void SetShowWhenTrimmed(TextBlock textBlock, bool value) => textBlock.SetValue(ShowWhenTrimmedProperty, value);

    private static void OnShowWhenTrimmedChanged(TextBlock textBlock, AvaloniaPropertyChangedEventArgs _)
    {
        if (GetShowWhenTrimmed(textBlock))
        {
            textBlock.PropertyChanged += OnTextBlockPropertyChanged;
            ToolTip.SetShowDelay(textBlock, ShowDelayMs);
            ToolTip.SetBetweenShowDelay(textBlock, BetweenShowDelayMs);
            UpdateToolTip(textBlock);
            return;
        }

        textBlock.PropertyChanged -= OnTextBlockPropertyChanged;
        ToolTip.SetTip(textBlock, null);
    }

    private static void OnTextBlockPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (sender is not TextBlock textBlock)
        {
            return;
        }

        if (e.Property == TextBlock.TextProperty
            || e.Property == Visual.BoundsProperty
            || e.Property == TextBlock.FontSizeProperty
            || e.Property == TextBlock.FontFamilyProperty
            || e.Property == TextBlock.FontWeightProperty
            || e.Property == TextBlock.FontStyleProperty
            || e.Property == TextBlock.FontStretchProperty
            || e.Property == TextBlock.PaddingProperty)
        {
            UpdateToolTip(textBlock);
        }
    }

    private static void UpdateToolTip(TextBlock textBlock)
    {
        var text = textBlock.Text;
        var availableWidth = textBlock.Bounds.Width - textBlock.Padding.Left - textBlock.Padding.Right;
        var isTrimmed = false;

        if (!string.IsNullOrEmpty(text) && availableWidth > 0)
        {
            var typeface = new Typeface(
                textBlock.FontFamily,
                textBlock.FontStyle,
                textBlock.FontWeight,
                textBlock.FontStretch);
            var formatted = new FormattedText(
                text,
                CultureInfo.CurrentUICulture,
                textBlock.FlowDirection,
                typeface,
                textBlock.FontSize,
                Brushes.Black);
            isTrimmed = formatted.WidthIncludingTrailingWhitespace > availableWidth + WidthTolerance;
        }

        ToolTip.SetTip(textBlock, isTrimmed ? text : null);
    }
}
