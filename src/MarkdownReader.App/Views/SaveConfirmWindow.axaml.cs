using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MarkdownReader.App.Common;
using MarkdownReader.App.Models;

namespace MarkdownReader.App.Views;

public partial class SaveConfirmWindow : Window
{
    public SaveConfirmWindow()
    {
        InitializeComponent();
        Opened += OnWindowOpened;
    }

    public SavePromptResult Result { get; private set; } = SavePromptResult.Cancel;

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        DwmWindowChrome.ApplyRoundedCornersAndShadow(this);
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || e.Source is Visual visual && IsInsideButton(visual))
        {
            return;
        }

        BeginMoveDrag(e);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        Result = SavePromptResult.Save;
        Close();
    }

    private void OnDiscardClick(object? sender, RoutedEventArgs e)
    {
        Result = SavePromptResult.Discard;
        Close();
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Result = SavePromptResult.Cancel;
        Close();
    }

    private static bool IsInsideButton(Visual source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is Button)
            {
                return true;
            }

            current = current.GetVisualParent();
        }

        return false;
    }
}
