using MarkdownReader.App.Common;
using AppBaseData = MarkdownReader.App.Common.BaseData;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private void ScheduleSettingsSave()
    {
        if (_shuttingDown || !_initialized)
        {
            return;
        }

        _settingsSaveCts?.Cancel();
        _settingsSaveCts?.Dispose();
        var cts = new CancellationTokenSource();
        _settingsSaveCts = cts;
        _ = DebouncedSaveAsync(cts.Token);
    }

    private async Task DebouncedSaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(AppBaseData.SettingsSaveDebounceMs, cancellationToken);
            await SaveSettingsAsync();
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer change or shutdown.
        }
    }

    private async Task SaveSettingsAsync()
    {
        if (_shuttingDown)
        {
            return;
        }

        if (!await _settingsSaveGate.WaitAsync(0))
        {
            _settingsDirty = true;
            return;
        }

        try
        {
            do
            {
                _settingsDirty = false;
                SyncSettingsFromView();
                await _settingsService.SaveAsync(_settings);
            }
            while (_settingsDirty && !_shuttingDown);
        }
        catch (Exception ex)
        {
            AddDiagnostic($"settings save failed: {ex.Message}");
            AppLog.Error("Settings save failed", ex);
            ShowNotice(UiText.SettingsSaveFailed);
        }
        finally
        {
            _settingsSaveGate.Release();
        }
    }

    private void SyncSettingsFromView()
    {
        Typography.ApplyTo(_settings);
        _settings.Theme = _themeService.Current;
        _settings.IsExplorerVisible = IsExplorerVisible;
        _settings.IsOutlineVisible = IsOutlineVisible;
        _settings.ExplorerWidth = ExplorerWidth;
        _settings.OutlineWidth = OutlineWidth;
        _settings.PanelLayout = PanelLayout;
        _settings.PanelStackOrder = PanelStackOrder;
        _settings.StackedColumnWidth = StackedColumnWidth;
    }
}
