namespace MarkdownReader.Core.Models;

public sealed record SettingsLoadResult(AppSettings Settings, bool UsedDefaults, string? Warning);
