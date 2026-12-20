using ComboKnight.Core.Model;
using Godot;

namespace ComboKnight.Game;

public static class UiStyle
{
    public static Color ClassColor(PieceClass c) => c switch
    {
        PieceClass.Str => new Color("#a93226"),
        PieceClass.Dex => new Color("#ca6f1e"),
        PieceClass.Int => new Color("#2471a3"),
        PieceClass.Photosynthesis => new Color("#229954"),
        _ => new Color("#7d3c98"),
    };

    public static Color RarityColor(Rarity r) => r switch
    {
        Rarity.Common => new Color("#9e9e9e"),
        Rarity.Uncommon => new Color("#58d68d"),
        Rarity.Rare => new Color("#5dade2"),
        Rarity.Epic => new Color("#bb8fce"),
        _ => new Color("#f5b041"),
    };

    public static string ClassName(PieceClass c) => PieceClassInfo.ShortName(c);

    public static string StatName(StatType s) => s switch
    {
        StatType.MaxHp => "Can",
        StatType.Power => "Güç",
        StatType.Spell => "Büyü",
        StatType.Armor => "Zırh",
        StatType.Ward => "Büyü Dir.",
        StatType.Speed => "Hız",
        _ => "Kritik",
    };

    public static string FormatStat(StatType s, double v) => s == StatType.Crit ? $"%{v * 100:0.#}" : $"{v:0.#}";

    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 2, int radius = 4)
    {
        var sb = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        sb.SetBorderWidthAll(borderWidth);
        sb.SetCornerRadiusAll(radius);
        sb.SetContentMarginAll(4);
        return sb;
    }

    /// <summary>RichTextLabel BBCode kaçışı.</summary>
    public static string Esc(string s) => s.Replace("[", "[lb]");

    public static string Hex(Color c) => "#" + c.ToHtml(false);
}
