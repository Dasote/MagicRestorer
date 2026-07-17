using MagicRestorer.Models;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MagicRestorer.Services;

public sealed class UserSettingsService
{
    private readonly string _settingsPath;
    private readonly string _bootstrapDirectory;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public UserSettingsService(string? settingsPath = null, string? bootstrapDirectory = null)
    {
        var localAppData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MagicRestorer");
        _settingsPath = settingsPath ?? Path.Combine(localAppData, "settings.json");
        _bootstrapDirectory = bootstrapDirectory ?? localAppData;
    }

    public UserSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return LoadInstallerDefaults();
            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(_settingsPath), _options)
                   ?? new UserSettings();
        }
        catch
        {
            return new UserSettings();
        }
    }

    private UserSettings LoadInstallerDefaults()
    {
        var settings = new UserSettings();
        var languagePath = Path.Combine(_bootstrapDirectory, "installer-default-language.txt");
        var workspacePath = Path.Combine(_bootstrapDirectory, "installer-default-workspace.txt");

        if (File.Exists(languagePath))
            settings.Language = LocalizationService.Normalize(File.ReadAllText(languagePath).Trim());
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\MagicRestorer");
            if (key?.GetValue("InstallerLanguage") is string language)
                settings.Language = LocalizationService.Normalize(language);
        }

        if (File.Exists(workspacePath))
        {
            var configured = File.ReadAllText(workspacePath).Trim();
            if (!string.IsNullOrWhiteSpace(configured) && Path.IsPathFullyQualified(configured))
                settings.WorkspaceRootPath = configured;
        }
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\MagicRestorer");
            if (key?.GetValue("InstallerWorkspaceRoot") is string configured &&
                !string.IsNullOrWhiteSpace(configured) && Path.IsPathFullyQualified(configured))
                settings.WorkspaceRootPath = configured;
        }

        return settings;
    }

    public void Save(UserSettings settings)
    {
        var directory = Path.GetDirectoryName(_settingsPath)
            ?? throw new InvalidOperationException(LocalizationService.T("SettingsFolderUnknown"));
        Directory.CreateDirectory(directory);
        var temporary = _settingsPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, _options));
        File.Move(temporary, _settingsPath, overwrite: true);
    }
}
