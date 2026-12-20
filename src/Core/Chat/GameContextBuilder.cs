using System.Text;
using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Chat;

/// <summary>Sohbet sırasında Claude'a o anki oyun durumunu anlatan anlık görüntü.</summary>
public sealed record GameSnapshot
{
    /// <summary>Oyuncunun bulunduğu ekran ("Ana Menü", "Savaş" ...).</summary>
    public string Screen { get; init; } = "";
    public CharacterBuild? Player { get; init; }
    public CharacterBuild? Enemy { get; init; }
    public ComboCodex Codex { get; init; } = new();
    public int Wins { get; init; }
    public int Losses { get; init; }
    /// <summary>Savaş günlüğünün son satırları (düz metin, gizli kombolar zaten maskelenmiş).</summary>
    public IReadOnlyList<string> RecentLog { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Oyun durumunu Claude için düz metne çevirir. Motor bağımsızdır (test edilebilir).
/// Kural: oyuncunun keşfetmediği kombolar asla adıyla/açıklamasıyla yazılmaz, yalnızca ipucuyla.
/// </summary>
public static class GameContextBuilder
{
    public const int MaxLogLines = 40;

    public static string Describe(GameDatabase db, GameSnapshot s)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Ekran: {s.Screen}");
        sb.AppendLine($"Kayıt: {s.Wins} galibiyet / {s.Losses} mağlubiyet");

        if (s.Player is { } p)
        {
            sb.AppendLine();
            sb.AppendLine("## Oyuncunun karakteri");
            AppendBuild(sb, db, p, s.Codex, revealCombos: true);
        }

        if (s.Enemy is { } e)
        {
            sb.AppendLine();
            sb.AppendLine("## Şu anki rakip");
            AppendBuild(sb, db, e, s.Codex, revealCombos: false);
        }

        sb.AppendLine();
        var known = db.Combos.Where(c => s.Codex.IsKnown(c.Id)).ToList();
        sb.AppendLine($"## Kodeks ({known.Count}/{db.Combos.Count} kombo keşfedildi)");
        foreach (var c in known) sb.AppendLine($"- {c.Name}: {c.Description}");
        foreach (var c in db.Combos.Where(c => !s.Codex.IsKnown(c.Id)))
            sb.AppendLine($"- ??? (keşfedilmedi) ipucu: {c.Hint}");

        if (s.RecentLog.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Son savaş günlüğü");
            foreach (var line in s.RecentLog.Skip(Math.Max(0, s.RecentLog.Count - MaxLogLines)))
                sb.AppendLine(line);
        }

        return sb.ToString().TrimEnd();
    }

    private static void AppendBuild(StringBuilder sb, GameDatabase db, CharacterBuild b, ComboCodex codex, bool revealCombos)
    {
        var sheet = CharacterSheet.Compute(b, db);
        var arch = b.ArchetypeId is { } id ? db.Archetypes.FirstOrDefault(a => a.Id == id)?.Name : null;
        sb.AppendLine($"{b.Name}, Seviye {b.Level}{(arch is null ? "" : $", arketip: {arch}")}");
        sb.AppendLine("Statlar: " + string.Join(", ", Enum.GetValues<StatType>().Select(st => $"{st} {FormatStat(st, sheet.Stats[st])}")));

        var counts = b.Equipped().GroupBy(x => db.Def(x.Piece).Class).ToDictionary(g => g.Key, g => g.Count());
        sb.AppendLine("Sınıf dağılımı: " + string.Join(", ", Enum.GetValues<PieceClass>().Select(c => $"{ClassName(c)} {counts.GetValueOrDefault(c)}")));

        sb.AppendLine("Parçalar:");
        foreach (var region in RegionInfo.All)
        {
            var pieces = Enumerable.Range(0, RegionInfo.SlotsPerRegion)
                .Select(i => b.Get(new SlotId(region, i)))
                .Select(pc => pc is null ? "boş" : Piece(db, pc));
            sb.AppendLine($"- {RegionInfo.TurkishName(region)}: {string.Join(" | ", pieces)}");
        }

        if (sheet.Combos.Count == 0)
        {
            sb.AppendLine("Aktif kombolar: yok");
            return;
        }
        sb.AppendLine("Aktif kombolar:");
        foreach (var ac in sheet.Combos)
        {
            var stacks = ac.Stacks > 1 ? $" x{ac.Stacks}" : "";
            sb.AppendLine(revealCombos || codex.IsKnown(ac.Combo.Id)
                ? $"- {ac.Combo.Name}{stacks}: {ac.Combo.Description}"
                : $"- ??? gizli kombo{stacks} (oyuncu henüz keşfetmedi)");
        }
    }

    private static string Piece(GameDatabase db, PieceInstance p)
    {
        var def = db.Def(p);
        var ability = def.Ability is { } a ? $", yetenek: {a.Name} (bekleme {a.Cooldown})" : "";
        return $"{def.Name} [{ClassName(def.Class)}, {RegionInfo.TurkishName(p.Rarity)}, Sv {p.Level}{ability}]";
    }

    private static string ClassName(PieceClass c) => c switch
    {
        PieceClass.Str => "GÜÇ",
        PieceClass.Agi => "ÇEVİKLİK",
        _ => "ZEKA",
    };

    private static string FormatStat(StatType s, double v) => s == StatType.Crit ? $"%{v * 100:0.#}" : $"{v:0.#}";
}
