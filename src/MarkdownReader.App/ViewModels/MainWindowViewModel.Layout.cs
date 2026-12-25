using System.ComponentModel;
using MarkdownReader.App.Common;
using AppBaseData = MarkdownReader.App.Common.BaseData;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private PanelLayoutKind _panelLayout = PanelLayoutKind.LeftExplorerRightOutline;
    private PanelStackOrder _panelStackOrder = PanelStackOrder.ExplorerTop;
    private double _stackedColumnWidth = AppBaseData.ExplorerWidthDefault;

    public PanelLayoutKind PanelLayout
    {
        get => _panelLayout;
        private set => SetProperty(ref _panelLayout, value);
    }

    public PanelStackOrder PanelStackOrder
    {
        get => _panelStackOrder;
        private set => SetProperty(ref _panelStackOrder, value);
    }

    public double StackedColumnWidth
    {
        get => _stackedColumnWidth;
        private set => SetProperty(ref _stackedColumnWidth, value);
    }

    public bool IsStackedLayout => PanelLayout is PanelLayoutKind.LeftStacked or PanelLayoutKind.RightStacked;

    public bool IsLeftExplorerRightOutline => PanelLayout == PanelLayoutKind.LeftExplorerRightOutline;

    public bool IsLeftOutlineRightExplorer => PanelLayout == PanelLayoutKind.LeftOutlineRightExplorer;

    public bool IsLeftStacked => PanelLayout == PanelLayoutKind.LeftStacked;

    public bool IsRightStacked => PanelLayout == PanelLayoutKind.RightStacked;

    public bool IsStackExplorerTop => PanelStackOrder == PanelStackOrder.ExplorerTop;

    public bool IsStackOutlineTop => PanelStackOrder == PanelStackOrder.OutlineTop;

    public void SelectPanelLayout(PanelLayoutKind kind)
    {
        if (kind is not (PanelLayoutKind.LeftExplorerRightOutline or PanelLayoutKind.LeftOutlineRightExplorer
            or PanelLayoutKind.LeftStacked or PanelLayoutKind.RightStacked) || kind == PanelLayout)
        {
            return;
        }

        PanelLayout = kind;
        _settings.PanelLayout = kind;
        RaiseLayoutDerivedProperties();
        ScheduleSettingsSave();
        AppLog.Info($"Panel layout selected: {kind}");
    }

    public void SelectPanelStackOrder(PanelStackOrder order)
    {
        if (order is not (PanelStackOrder.ExplorerTop or PanelStackOrder.OutlineTop) || order == PanelStackOrder)
        {
            return;
        }

        PanelStackOrder = order;
        _settings.PanelStackOrder = order;
        OnPropertyChanged(nameof(IsStackExplorerTop));
        OnPropertyChanged(nameof(IsStackOutlineTop));
        ScheduleSettingsSave();
        AppLog.Info($"Panel stack order selected: {order}");
    }

    public void SetStackedColumnWidth(double width)
    {
        var clamped = Math.Clamp(width, AppBaseData.ExplorerWidthMin, AppBaseData.ExplorerWidthMax);
        if (Math.Abs(StackedColumnWidth - clamped) < 0.01)
        {
            return;
        }

        StackedColumnWidth = clamped;
        _settings.StackedColumnWidth = clamped;
        ScheduleSettingsSave();
    }

    private void LoadLayoutSettings(AppSettings settings)
    {
        _panelLayout = settings.PanelLayout;
        _panelStackOrder = settings.PanelStackOrder;
        _stackedColumnWidth = Math.Clamp(settings.StackedColumnWidth, AppBaseData.ExplorerWidthMin, AppBaseData.ExplorerWidthMax);
        OnPropertyChanged(nameof(PanelLayout));
        RaiseLayoutDerivedProperties();
        OnPropertyChanged(nameof(PanelStackOrder));
        OnPropertyChanged(nameof(IsStackExplorerTop));
        OnPropertyChanged(nameof(IsStackOutlineTop));
        OnPropertyChanged(nameof(StackedColumnWidth));
    }

    private void RaiseLayoutDerivedProperties()
    {
        OnPropertyChanged(nameof(IsStackedLayout));
        OnPropertyChanged(nameof(IsLeftExplorerRightOutline));
        OnPropertyChanged(nameof(IsLeftOutlineRightExplorer));
        OnPropertyChanged(nameof(IsLeftStacked));
        OnPropertyChanged(nameof(IsRightStacked));
    }

    public bool IsLeftSidebarButtonVisible => PanelLayout != PanelLayoutKind.RightStacked;

    public bool IsRightSidebarButtonVisible => PanelLayout != PanelLayoutKind.LeftStacked;

    public bool IsLeftSidebarActive => PanelLayout switch
    {
        PanelLayoutKind.LeftExplorerRightOutline => IsExplorerVisible,
        PanelLayoutKind.LeftOutlineRightExplorer => IsOutlineVisible,
        _ => IsExplorerVisible || IsOutlineVisible,
    };

    public bool IsRightSidebarActive => PanelLayout switch
    {
        PanelLayoutKind.LeftExplorerRightOutline => IsOutlineVisible,
        PanelLayoutKind.LeftOutlineRightExplorer => IsExplorerVisible,
        _ => IsExplorerVisible || IsOutlineVisible,
    };

    public string LeftSidebarTooltip => PanelLayout switch
    {
        PanelLayoutKind.LeftExplorerRightOutline => "展开或收起文件浏览器（左侧）",
        PanelLayoutKind.LeftOutlineRightExplorer => "展开或收起文档目录（左侧）",
        PanelLayoutKind.LeftStacked => "展开或收起左侧边栏（文件与目录）",
        _ => "展开或收起左侧边栏",
    };

    public string RightSidebarTooltip => PanelLayout switch
    {
        PanelLayoutKind.LeftExplorerRightOutline => "展开或收起文档目录（右侧）",
        PanelLayoutKind.LeftOutlineRightExplorer => "展开或收起文件浏览器（右侧）",
        PanelLayoutKind.RightStacked => "展开或收起右侧边栏（文件与目录）",
        _ => "展开或收起右侧边栏",
    };

    public void ToggleLeftSidebar()
    {
        if (IsLeftStacked)
        {
            SetBothSidePanelsVisible(!(IsExplorerVisible || IsOutlineVisible));
        }
        else if (IsLeftExplorerRightOutline)
        {
            IsExplorerVisible = !IsExplorerVisible;
            _settings.IsExplorerVisible = IsExplorerVisible;
        }
        else if (IsLeftOutlineRightExplorer)
        {
            IsOutlineVisible = !IsOutlineVisible;
            _settings.IsOutlineVisible = IsOutlineVisible;
        }
        else
        {
            return;
        }

        ScheduleSettingsSave();
        AppLog.Info($"Toggle left sidebar clicked: layout={PanelLayout}, isLeftActive={IsLeftSidebarActive}");
    }

    public void ToggleRightSidebar()
    {
        if (IsRightStacked)
        {
            SetBothSidePanelsVisible(!(IsExplorerVisible || IsOutlineVisible));
        }
        else if (IsLeftExplorerRightOutline)
        {
            IsOutlineVisible = !IsOutlineVisible;
            _settings.IsOutlineVisible = IsOutlineVisible;
        }
        else if (IsLeftOutlineRightExplorer)
        {
            IsExplorerVisible = !IsExplorerVisible;
            _settings.IsExplorerVisible = IsExplorerVisible;
        }
        else
        {
            return;
        }

        ScheduleSettingsSave();
        AppLog.Info($"Toggle right sidebar clicked: layout={PanelLayout}, isRightActive={IsRightSidebarActive}");
    }

    private void SetBothSidePanelsVisible(bool visible)
    {
        IsExplorerVisible = visible;
        IsOutlineVisible = visible;
        _settings.IsExplorerVisible = visible;
        _settings.IsOutlineVisible = visible;
    }

    private void OnSelfSidebarStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsExplorerVisible) or nameof(IsOutlineVisible) or nameof(PanelLayout))
        {
            NotifySidebarButtons();
        }
    }

    private void NotifySidebarButtons()
    {
        OnPropertyChanged(nameof(IsLeftSidebarButtonVisible));
        OnPropertyChanged(nameof(IsRightSidebarButtonVisible));
        OnPropertyChanged(nameof(IsLeftSidebarActive));
        OnPropertyChanged(nameof(IsRightSidebarActive));
        OnPropertyChanged(nameof(LeftSidebarTooltip));
        OnPropertyChanged(nameof(RightSidebarTooltip));
    }
}
