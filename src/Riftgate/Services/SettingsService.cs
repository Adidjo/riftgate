using System.IO;
using System.Text.Json;

namespace Riftgate.Services;

/// <summary>Inhalt der Datei settings.json: Darstellung und Zustand der Oberfläche.</summary>
public sealed class AppSettings
{
    /// <summary>Version des Dateiformats.</summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>Breite der aufgeklappten Seitenleiste in Pixeln.</summary>
    public double SidebarWidth { get; set; } = 300;

    /// <summary>Ob die Seitenleiste aufgeklappt ist.</summary>
    public bool IsSidebarExpanded { get; set; } = true;

    /// <summary>IDs der Ordner, die im Baum aufgeklappt sind.</summary>
    public List<Guid> ExpandedFolderIds { get; set; } = [];

    /// <summary>Sprache: "de", "en" oder null (= wie Windows). Wirkt nach einem Neustart.</summary>
    public string? Language { get; set; }

    /// <summary>Design: Dunkel (Standard), Hell oder wie Windows.</summary>
    public AppTheme Theme { get; set; } = AppTheme.Dark;

    /// <summary>IDs der zuletzt geöffneten Verbindungen, die neueste zuerst (für die Startseite).</summary>
    public List<Guid> RecentConnectionIds { get; set; } = [];

    /// <summary>Beim Start im Hintergrund nach Updates suchen (Standard: ja).</summary>
    public bool CheckForUpdates { get; set; } = true;
}

/// <summary>
/// Lädt und speichert die Einstellungen in settings.json. Fehlt die Datei oder ist sie
/// beschädigt, gelten einfach die Standardwerte (Einstellungen sind nicht kritisch).
/// </summary>
public sealed class SettingsService
{
    public SettingsService(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        FilePath = Path.Combine(dataDirectory, "settings.json");
    }

    public string DataDirectory { get; }

    public string FilePath { get; }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonDefaults.Options) ?? new AppSettings();
            }
        }
        catch (JsonException)
        {
            // Beschädigte Einstellungen: Standardwerte verwenden, beim nächsten Speichern wird die Datei ersetzt
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(DataDirectory);
        AtomicFile.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonDefaults.Options));
    }
}
