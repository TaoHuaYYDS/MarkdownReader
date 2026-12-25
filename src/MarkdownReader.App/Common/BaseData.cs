namespace MarkdownReader.App.Common;

public static class BaseData
{
    public const int ProtocolVersion = 1;
    public const int ReaderReadyTimeoutMs = 8000;
    public const int NoticeDurationMs = 3000;
    public const int CopyRequestTimeoutMs = 2000;
    public const int CopyFeedbackDurationMs = 1500;
    public const int SettingsSaveDebounceMs = 300;
    public const int PreferredReaderPort = 17853;
    public const string ReaderPagePath = "reader/index.html";
    public const string ReaderDirectoryName = "Reader";
    public const string ReaderIndexFileName = "index.html";
    public const string BootStylePlaceholder = "<!--MR_BOOT_STYLE-->";
    public const int MaxInboundMessageBytes = 1024 * 1024;
    public const int MaxClipboardTextLength = 2 * 1024 * 1024;
    public const int MaxHrefLength = 4096;
    public const int MaxOutlineItems = 2000;
    public const int MaxOutlineTextLength = 512;
    public const int MaxHeaderBytes = 16 * 1024;
    public const int HttpReadTimeoutMs = 5000;
    public const int HttpWriteTimeoutMs = 10000;
    public const int MaxConcurrentRequests = 16;

    public const double FontSizeMin = 13;
    public const double FontSizeMax = 28;
    public const double LineHeightMin = 1.30;
    public const double LineHeightMax = 2.20;
    public const double LineHeightStep = 0.05;
    public const double ExplorerWidthDefault = 260;
    public const double ExplorerWidthMin = 200;
    public const double ExplorerWidthMax = 420;
    public const double OutlineWidthDefault = 240;
    public const double OutlineWidthMin = 180;
    public const double OutlineWidthMax = 360;
    public const double TopBarHeight = 44;
}
