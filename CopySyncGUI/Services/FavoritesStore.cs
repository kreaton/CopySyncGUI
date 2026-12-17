using System.Text.Json;
using System.Text.Json.Serialization;
using CopySyncGUI.Models;

namespace CopySyncGUI.Services;

/// <summary>What the app remembers between runs, apart from favorites.</summary>
public sealed class AppState
{
    /// <summary>The job that was in the UI when the app closed, saved or not.</summary>
    public JobSettings? LastSettings { get; set; }
    public Guid? LastFavoriteId { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }
}

/// <summary>
/// Saves favorites and app state as JSON in %APPDATA%\CopySyncGUI. The files are plain and
/// readable, so they can be backed up or copied to another PC.
/// </summary>
public sealed class FavoritesStore
{
    private static readonly JsonSerializerOptions s_json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public FavoritesStore(string? folder = null)
    {
        Folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CopySyncGUI");
    }

    public string Folder { get; }
    public string FavoritesPath => Path.Combine(Folder, "favorites.json");
    public string StatePath => Path.Combine(Folder, "state.json");

    public List<Favorite> LoadFavorites() => Load<List<Favorite>>(FavoritesPath) ?? [];

    public void SaveFavorites(IEnumerable<Favorite> favorites) => Save(FavoritesPath, favorites.ToList());

    public AppState LoadState() => Load<AppState>(StatePath) ?? new AppState();

    public void SaveState(AppState state) => Save(StatePath, state);

    public static string Serialize(IEnumerable<Favorite> favorites) => JsonSerializer.Serialize(favorites.ToList(), s_json);

    public static List<Favorite> Deserialize(string json) => JsonSerializer.Deserialize<List<Favorite>>(json, s_json) ?? [];

    private static T? Load<T>(string path) where T : class
    {
        try
        {
            if (!File.Exists(path))
                return null;
            var json = File.ReadAllText(path);
            var value = JsonSerializer.Deserialize<T>(json, s_json);
            return value;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Keep a broken file for inspection instead of overwriting it with an empty list.
            try { File.Copy(path, path + ".broken", overwrite: true); } catch { }
            return null;
        }
    }

    private void Save<T>(string path, T value)
    {
        Directory.CreateDirectory(Folder);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, s_json));
        File.Move(temp, path, overwrite: true);
    }
}
