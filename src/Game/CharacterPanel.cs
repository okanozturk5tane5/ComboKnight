using ComboKnight.Core.Data;
using ComboKnight.Core.Model;
using Godot;

namespace ComboKnight.Game;

/// <summary>Bir karakterin 18 slotunu, can barını, statlarını ve kombolarını gösterir.</summary>
public partial class CharacterPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly ProgressBar _hpBar = new();
    private readonly Label _hpLabel = new();
    private readonly Label _minionLabel = new();
    private readonly GridContainer _grid = new() { Columns = 4 };
    private readonly Label _stats = new();
    private readonly RichTextLabel _combos = new();
    private readonly Dictionary<SlotId, Button> _slotButtons = new();
    private int _minions;

    public CharacterPanel()
    {
        CustomMinimumSize = new Vector2(470, 0);
        AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("#1b1b24"), new Color("#3a3a4a")));

        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 6);
        AddChild(v);

        _title.AddThemeFontSizeOverride("font_size", 20);
        v.AddChild(_title);

        _hpBar.CustomMinimumSize = new Vector2(0, 22);
        _hpBar.ShowPercentage = false;
        _hpBar.AddThemeStyleboxOverride("fill", UiStyle.Box(new Color("#c0392b"), new Color("#c0392b"), 0, 3));
        _hpBar.AddThemeStyleboxOverride("background", UiStyle.Box(new Color("#2c2c36"), new Color("#2c2c36"), 0, 3));
        v.AddChild(_hpBar);

        var hpRow = new HBoxContainer();
        _hpLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hpRow.AddChild(_hpLabel);
        hpRow.AddChild(_minionLabel);
        v.AddChild(hpRow);

        _grid.AddThemeConstantOverride("h_separation", 4);
        _grid.AddThemeConstantOverride("v_separation", 4);
        foreach (var region in RegionInfo.All)
        {
            _grid.AddChild(new Label { Text = RegionInfo.TurkishName(region), CustomMinimumSize = new Vector2(80, 0), VerticalAlignment = VerticalAlignment.Center });
            for (var i = 0; i < RegionInfo.SlotsPerRegion; i++)
            {
                var b = new Button
                {
                    CustomMinimumSize = new Vector2(122, 42),
                    ClipText = true,
                    FocusMode = FocusModeEnum.None,
                };
                b.AddThemeFontSizeOverride("font_size", 12);
                _slotButtons[new SlotId(region, i)] = b;
                _grid.AddChild(b);
            }
        }
        v.AddChild(_grid);

        _stats.AddThemeFontSizeOverride("font_size", 13);
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        v.AddChild(_stats);

        v.AddChild(new Label { Text = "Kombolar" });
        _combos.BbcodeEnabled = true;
        _combos.FitContent = true;
        _combos.ScrollActive = false;
        _combos.CustomMinimumSize = new Vector2(0, 60);
        v.AddChild(_combos);
    }

    /// <param name="revealAll">true: oyuncunun kendi paneli; tüm kombolar adıyla görünür.</param>
    public void Display(CharacterSheet sheet, GameDatabase db, ComboCodex codex, bool revealAll)
    {
        var b = sheet.Build;
        var arch = b.ArchetypeId is { } id && db.Archetypes.FirstOrDefault(a => a.Id == id) is { } a ? $" • {a.Name}" : "";
        _title.Text = $"{b.Name}  (Sv {b.Level}{arch})";

        foreach (var (slot, btn) in _slotButtons)
        {
            var p = b.Get(slot);
            if (p is null)
            {
                btn.Text = "—";
                btn.TooltipText = "Boş slot";
                btn.AddThemeStyleboxOverride("normal", UiStyle.Box(new Color("#24242e"), new Color("#3a3a4a")));
                continue;
            }
            var def = db.Def(p);
            btn.Text = $"{def.Name}\n{UiStyle.ClassName(def.Class)} • Sv{p.Level}";
            btn.TooltipText = Tooltip(def, p);
            var style = UiStyle.Box(UiStyle.ClassColor(def.Class).Darkened(0.45f), UiStyle.RarityColor(p.Rarity), 3);
            btn.AddThemeColorOverride("font_color", UiStyle.RarityColor(p.Rarity).Lightened(0.3f));
            btn.AddThemeColorOverride("font_hover_color", Colors.White);
            btn.AddThemeStyleboxOverride("normal", style);
            btn.AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.ClassColor(def.Class).Darkened(0.15f), UiStyle.RarityColor(p.Rarity), 3));
        }

        var s = sheet.Stats;
        _stats.Text = string.Join("   ", Enum.GetValues<StatType>().Select(st => $"{UiStyle.StatName(st)}: {UiStyle.FormatStat(st, s[st])}"));

        _combos.Clear();
        if (sheet.Combos.Count == 0) _combos.AppendText("[color=#777777]Aktif kombo yok[/color]");
        foreach (var ac in sheet.Combos)
        {
            var known = revealAll || codex.IsKnown(ac.Combo.Id);
            var stack = ac.Stacks > 1 ? $" x{ac.Stacks}" : "";
            _combos.AppendText(known
                ? $"[color=#f4d03f]★ {UiStyle.Esc(ac.Combo.Name)}{stack}[/color] [color=#aaaaaa]— {UiStyle.Esc(ac.Combo.Description)}[/color]\n"
                : $"[color=#888888]??? Gizli kombo{stack}[/color]\n");
        }

        SetHp(s[StatType.MaxHp], s[StatType.MaxHp]);
        SetMinions(0);
    }

    public void SetHp(double hp, double max)
    {
        _hpBar.MaxValue = Math.Max(1, max);
        _hpBar.Value = Math.Max(0, hp);
        _hpLabel.Text = $"Can {Math.Max(0, hp):0} / {max:0}";
    }

    public void SetMinions(int n)
    {
        _minions = Math.Max(0, n);
        _minionLabel.Text = _minions > 0 ? $"☠ Minyon: {_minions}" : "";
    }

    public void AddMinions(int delta) => SetMinions(_minions + delta);

    private static string Tooltip(PieceDef def, PieceInstance p)
    {
        var lines = new List<string>
        {
            $"{def.Name}  [{RegionInfo.TurkishName(p.Rarity)}]",
            $"{UiStyle.ClassName(def.Class)} • Seviye {p.Level} • çarpan x{p.StatMultiplier:0.00}",
        };
        if (def.Tags.Count > 0) lines.Add("Etiketler: " + string.Join(", ", def.Tags));
        lines.Add(string.Join(", ", def.Stats.Select(kv => $"{UiStyle.StatName(kv.Key)} +{UiStyle.FormatStat(kv.Key, kv.Value * p.StatMultiplier)}")));
        if (def.Ability is { } ab) lines.Add($"Yetenek: {ab.Name} (bekleme {ab.Cooldown} tur)");
        return string.Join("\n", lines);
    }
}
