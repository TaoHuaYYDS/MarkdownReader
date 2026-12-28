using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Services;

public sealed class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly IRuntimePathProvider _pathProvider;

    public SettingsService(IRuntimePathProvider pathProvider)
    {
        _pathProvider = pathProvider;
    }

    public async Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var path = _pathProvider.SettingsFilePath;
        if (!File.Exists(path))
        {
            return new SettingsLoadResult(AppSettings.CreateDefault(), true, null);
        }

        string json;
        try
        {
            json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new SettingsLoadResult(AppSettings.CreateDefault(), true, "无法读取设置文件，已使用默认值。");
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            BackupCorrupt(path);
            return ResetResult();
        }

        try
        {
            using var document = JsonDocument.Parse(
                json,
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                BackupCorrupt(path);
                return ResetResult();
            }

            var schemaVersion = ReadInt(root, "schemaVersion", BaseData.SettingsSchemaVersion);
            if (schemaVersion > BaseData.SettingsSchemaVersion)
            {
                return new SettingsLoadResult(AppSettings.CreateDefault(), true, "设置版本较新，已使用默认值。");
            }

            var settings = Parse(root);
            Normalize(settings);
            return new SettingsLoadResult(settings, false, null);
        }
        catch (JsonException)
        {
            BackupCorrupt(path);
            return ResetResult();
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Normalize(settings);

        var targetPath = _pathProvider.SettingsFilePath;
        var directory = Path.GetDirectoryName(targetPath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new InvalidOperationException("Settings directory could not be resolved.");
        }

        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $"{BaseData.SettingsFileName}.tmp-{Guid.NewGuid():N}");
        try
        {
            var json = JsonSerializer.Serialize(settings, WriteOptions);
            await File.WriteAllTextAsync(temporaryPath, json, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, targetPath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch (Exception cleanupException) when (cleanupException is IOException or UnauthorizedAccessException)
            {
                // Preserve the original save failure.
            }

            throw;
        }
    }

    private static SettingsLoadResult ResetResult()
    {
        return new SettingsLoadResult(AppSettings.CreateDefault(), true, "设置文件损坏，已重置为默认值。");
    }

    private static void BackupCorrupt(string settingsPath)
    {
        try
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            var backupPath = $"{settingsPath}.corrupt-{stamp}";
            var suffix = 1;
            while (File.Exists(backupPath))
            {
                backupPath = $"{settingsPath}.corrupt-{stamp}-{suffix++}";
            }

            File.Copy(settingsPath, backupPath, overwrite: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort only; defaults are still returned.
        }
    }

    private static AppSettings Parse(JsonElement root)
    {
        var defaults = AppSettings.CreateDefault();
        return new AppSettings
        {
            SchemaVersion = BaseData.SettingsSchemaVersion,
            Theme = ParseTheme(ReadString(root, "theme")),
            FontSize = ReadDouble(root, "fontSize", defaults.FontSize),
            FontFamily = ReadNullableString(root, "fontFamily"),
            LineHeight = ReadDouble(root, "lineHeight", defaults.LineHeight),
            ReadingWidth = ParseReadingWidth(ReadString(root, "readingWidth")),
            IsExplorerVisible = ReadBool(root, "isExplorerVisible", defaults.IsExplorerVisible),
            IsOutlineVisible = ReadBool(root, "isOutlineVisible", defaults.IsOutlineVisible),
            ExplorerWidth = ReadDouble(root, "explorerWidth", defaults.ExplorerWidth),
            OutlineWidth = ReadDouble(root, "outlineWidth", defaults.OutlineWidth),
            PanelLayout = ParsePanelLayout(ReadString(root, "panelLayout")),
            PanelStackOrder = ParsePanelStackOrder(ReadString(root, "panelStackOrder")),
            StackedColumnWidth = ReadDouble(root, "stackedColumnWidth", defaults.StackedColumnWidth),
            LastFolderPath = ReadNullableString(root, "lastFolderPath"),
            RecentFiles = ReadStringList(root, "recentFiles"),
            RecentFolders = ReadStringList(root, "recentFolders"),
        };
    }

    private static void Normalize(AppSettings settings)
    {
        settings.SchemaVersion = BaseData.SettingsSchemaVersion;
        settings.Theme = ParseTheme(ThemeCatalog.GetThemeName(IsDefined(settings.Theme) ? settings.Theme : ThemeKind.Light));
        settings.FontSize = Math.Round(ClampOrDefault(settings.FontSize, 16, 13, 28), MidpointRounding.AwayFromZero);
        settings.LineHeight = Math.Round(
            Math.Round(ClampOrDefault(settings.LineHeight, 1.75, 1.30, 2.20) / 0.05, MidpointRounding.AwayFromZero) * 0.05,
            2);
        settings.ReadingWidth = settings.ReadingWidth == ReadingWidthMode.Comfortable
            ? ReadingWidthMode.Comfortable
            : ReadingWidthMode.Fluid;
        settings.ExplorerWidth = Math.Round(ClampOrDefault(settings.ExplorerWidth, 260, 200, 420), MidpointRounding.AwayFromZero);
        settings.OutlineWidth = Math.Round(ClampOrDefault(settings.OutlineWidth, 240, 180, 360), MidpointRounding.AwayFromZero);
        settings.StackedColumnWidth = Math.Round(ClampOrDefault(settings.StackedColumnWidth, 260, 200, 420), MidpointRounding.AwayFromZero);
        if (settings.PanelLayout is not (PanelLayoutKind.LeftExplorerRightOutline or PanelLayoutKind.LeftOutlineRightExplorer
            or PanelLayoutKind.LeftStacked or PanelLayoutKind.RightStacked))
        {
            settings.PanelLayout = PanelLayoutKind.LeftExplorerRightOutline;
        }

        if (settings.PanelStackOrder is not (PanelStackOrder.ExplorerTop or PanelStackOrder.OutlineTop))
        {
            settings.PanelStackOrder = PanelStackOrder.ExplorerTop;
        }
        settings.FontFamily = NormalizeOptional(settings.FontFamily, 256);
        settings.LastFolderPath = NormalizeOptional(settings.LastFolderPath, 4096);
        settings.RecentFiles = NormalizeRecentPaths(settings.RecentFiles, BaseData.MaxRecentFiles, trimTrailingSeparator: false);
        settings.RecentFolders = NormalizeRecentPaths(settings.RecentFolders, BaseData.MaxRecentFolders, trimTrailingSeparator: true);
    }

    private static List<string> NormalizeRecentPaths(IEnumerable<string?>? values, int maxCount, bool trimTrailingSeparator)
    {
        var result = new List<string>();
        if (values is null || maxCount <= 0)
        {
            return result;
        }

        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var seen = new HashSet<string>(comparer);
        foreach (var value in values)
        {
            var normalized = NormalizeOptional(value, BaseData.MaxRecentPathLength);
            if (normalized is null)
            {
                continue;
            }

            if (trimTrailingSeparator)
            {
                normalized = Path.TrimEndingDirectorySeparator(normalized);
            }

            if (string.IsNullOrWhiteSpace(normalized) || !seen.Add(normalized))
            {
                continue;
            }

            result.Add(normalized);
            if (result.Count >= maxCount)
            {
                break;
            }
        }

        return result;
    }

    private static bool IsDefined(ThemeKind theme)
    {
        return theme is ThemeKind.Light or ThemeKind.Dark or ThemeKind.GreenBean or ThemeKind.Paper;
    }

    private static double ClampOrDefault(double value, double fallback, double minimum, double maximum)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return fallback;
        }

        return Math.Clamp(value, minimum, maximum);
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? null : trimmed;
    }

    private static ThemeKind ParseTheme(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "dark" => ThemeKind.Dark,
        "greenbean" => ThemeKind.GreenBean,
        "paper" => ThemeKind.Paper,
        _ => ThemeKind.Light,
    };

    private static ReadingWidthMode ParseReadingWidth(string? value)
    {
        return string.Equals(value?.Trim(), "comfortable", StringComparison.OrdinalIgnoreCase)
            ? ReadingWidthMode.Comfortable
            : ReadingWidthMode.Fluid;
    }

    private static PanelLayoutKind ParsePanelLayout(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "leftoutlinerightexplorer" => PanelLayoutKind.LeftOutlineRightExplorer,
        "leftstacked" => PanelLayoutKind.LeftStacked,
        "rightstacked" => PanelLayoutKind.RightStacked,
        _ => PanelLayoutKind.LeftExplorerRightOutline,
    };

    private static PanelStackOrder ParsePanelStackOrder(string? value) =>
        string.Equals(value?.Trim(), "outlinetop", StringComparison.OrdinalIgnoreCase)
            ? PanelStackOrder.OutlineTop
            : PanelStackOrder.ExplorerTop;

    private static string? ReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static string? ReadNullableString(JsonElement root, string propertyName)
    {
        var value = ReadString(root, propertyName);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static List<string> ReadStringList(JsonElement root, string propertyName)
    {
        var result = new List<string>();
        if (!root.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { } text)
            {
                result.Add(text);
            }
        }

        return result;
    }

    private static double ReadDouble(JsonElement root, string propertyName, double fallback)
    {
        if (root.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetDouble(out var number)
            && double.IsFinite(number))
        {
            return number;
        }

        return fallback;
    }

    private static int ReadInt(JsonElement root, string propertyName, int fallback)
    {
        if (root.TryGetProperty(propertyName, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out var number))
        {
            return number;
        }

        return fallback;
    }

    private static bool ReadBool(JsonElement root, string propertyName, bool fallback)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            return fallback;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => fallback,
        };
    }
}
