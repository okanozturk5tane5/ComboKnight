using System.Text.RegularExpressions;
using ComboKnight.Core.Chat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Game;

/// <summary>
/// Sahneler arasında paylaşılan oyun durumu. Ana menü kayıttan doldurur, savaş ekranı güncel tutar,
/// sohbet paneli Claude'a bağlam olarak buradan okur.
/// </summary>
public static partial class GameSession
{
    private const int LogCapacity = 120;
    private static readonly List<string> Log = new();

    public static GameDatabase? Db { get; private set; }
    public static string Screen { get; set; } = "Ana Menü";
    public static CharacterBuild? Player { get; set; }
    public static CharacterBuild? Enemy { get; set; }
    public static ComboCodex Codex { get; set; } = new();
    public static Progress Progress { get; set; } = new();
    /// <summary>Yeni oyunda menüde seçilen arketip; savaş ekranı ilk karakteri bununla kurar.</summary>
    public static string? PendingArchetype { get; set; }

    public static GameDatabase EnsureDatabase() => Db ??= GodotStorage.LoadDatabase();

    public static bool HasSave => GodotStorage.Read(GodotStorage.PlayerPath) is not null;

    /// <summary>Diskteki kaydı oturuma yükler (ana menü açılışında).</summary>
    public static void LoadFromDisk()
    {
        EnsureDatabase();
        Codex = ComboCodex.FromJson(GodotStorage.Read(GodotStorage.CodexPath) ?? "");
        Progress = Progress.FromJson(GodotStorage.Read(GodotStorage.ProgressPath));
        var saved = GodotStorage.Read(GodotStorage.PlayerPath);
        Player = saved is null ? null : CharacterBuild.FromJson(saved);
        // İçerik değiştiyse (ör. parça kimlikleri yeniden adlandırıldı) eski karakter yüklenemez: yeni karakterle başla.
        if (Player is not null && Player.Equipped().Any(e => !Db!.Pieces.ContainsKey(e.Piece.DefId))) Player = null;
    }

    public static void WipeSave()
    {
        foreach (var p in new[] { GodotStorage.PlayerPath, GodotStorage.CodexPath, GodotStorage.ProgressPath }) GodotStorage.Delete(p);
        Codex = new();
        Progress = new();
        Player = null;
        Enemy = null;
        Log.Clear();
    }

    /// <summary>BBCode satırını düz metne çevirip sohbet bağlamı için saklar.</summary>
    public static void AddLog(string bbcode)
    {
        foreach (var line in StripBbcode(bbcode).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            Log.Add(line);
        if (Log.Count > LogCapacity) Log.RemoveRange(0, Log.Count - LogCapacity);
    }

    public static void ClearLog() => Log.Clear();

    public static string DescribeForChat()
    {
        var db = EnsureDatabase();
        return GameContextBuilder.Describe(db, new GameSnapshot
        {
            Screen = Screen,
            Player = Player,
            Enemy = Enemy,
            Codex = Codex,
            Wins = Progress.Wins,
            Losses = Progress.Losses,
            RecentLog = Log.ToList(),
        });
    }

    public static string StripBbcode(string s) => BbTag().Replace(s, "").Replace("[lb]", "[");

    [GeneratedRegex(@"\[/?(?!lb\])[a-z_]+(=[^\]]*)?\]")]
    private static partial Regex BbTag();
}
