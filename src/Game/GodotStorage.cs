using ComboKnight.Core.Data;
using ComboKnight.Core.Model;
using GFile = Godot.FileAccess;

namespace ComboKnight.Game;

/// <summary>Godot dosya sistemi köprüsü: res:// veri dosyaları ve user:// kayıtları.</summary>
public static class GodotStorage
{
    public const string PlayerPath = "user://player.json";
    public const string CodexPath = "user://codex.json";
    public const string ProgressPath = "user://progress.json";

    public static GameDatabase LoadDatabase() => GameDatabase.FromJson(
        Read("res://data/pieces.json") ?? throw new FileNotFoundException("res://data/pieces.json"),
        Read("res://data/combos.json") ?? throw new FileNotFoundException("res://data/combos.json"),
        Read("res://data/archetypes.json") ?? throw new FileNotFoundException("res://data/archetypes.json"));

    public static string? Read(string path) => GFile.FileExists(path) ? GFile.GetFileAsString(path) : null;

    public static void Write(string path, string content)
    {
        using var f = GFile.Open(path, GFile.ModeFlags.Write);
        f?.StoreString(content);
    }

    public static void Delete(string path)
    {
        if (GFile.FileExists(path)) Godot.DirAccess.RemoveAbsolute(Godot.ProjectSettings.GlobalizePath(path));
    }
}

/// <summary>Basit ilerleme kaydı.</summary>
public sealed class Progress
{
    public int Wins { get; set; }
    public int Losses { get; set; }
    public ulong Seed { get; set; } = 1;

    public string ToJson() => System.Text.Json.JsonSerializer.Serialize(this);

    public static Progress FromJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? new() : System.Text.Json.JsonSerializer.Deserialize<Progress>(json) ?? new();
}
