using System.Text.Json;

namespace ComboKnight.Game.Chat;

/// <summary>
/// Sohbet ayarları (user://settings.json). API anahtarı yalnızca bu bilgisayarda düz metin olarak saklanır;
/// boş bırakılırsa ANTHROPIC_API_KEY ortam değişkeni kullanılır.
/// </summary>
public sealed class ChatSettings
{
    public const string Path = "user://settings.json";
    public const string DefaultModel = "claude-opus-5-5";
    public static readonly string[] EffortLevels = { "low", "medium", "high" };

    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = DefaultModel;
    /// <summary>Düşünme derinliği: sohbet için "low" hızlı ve ucuzdur.</summary>
    public string Effort { get; set; } = "low";
    /// <summary>Oyun durumunu (karakter, rakip, kodeks, günlük) her mesajla Claude'a gönder.</summary>
    public bool ShareGameState { get; set; } = true;

    public static string? EnvApiKey => Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") is { Length: > 0 } k ? k : null;

    public string? EffectiveApiKey => ApiKey.Trim() is { Length: > 0 } k ? k : EnvApiKey;

    public static ChatSettings Load()
    {
        var json = GodotStorage.Read(Path);
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<ChatSettings>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    public void Save() => GodotStorage.Write(Path, JsonSerializer.Serialize(this));
}
