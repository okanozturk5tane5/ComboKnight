using ComboKnight.Core.Data;

namespace ComboKnight.Core.Model;

/// <summary>Yapıdan türetilmiş, savaşa hazır son değerler: statlar, pasifler, yetenekler, aktif kombolar.</summary>
public sealed class CharacterSheet
{
    public required CharacterBuild Build { get; init; }
    public required StatBlock Stats { get; init; }
    public required IReadOnlyDictionary<string, double> Passives { get; init; }
    public required IReadOnlyList<(PieceDef Source, AbilityDef Ability)> Abilities { get; init; }
    public required IReadOnlyList<ActiveCombo> Combos { get; init; }

    public double Passive(string id) => Passives.TryGetValue(id, out var v) ? v : 0;

    /// <summary>Karakter seviyesinden gelen temel statlar.</summary>
    public static StatBlock BaseStats(int level)
    {
        var s = new StatBlock();
        var l = level - 1;
        s[StatType.MaxHp] = 120 + 15 * l;
        s[StatType.Power] = 10 + 2 * l;
        s[StatType.Spell] = 10 + 2 * l;
        s[StatType.Armor] = 5 + l;
        s[StatType.Ward] = 5 + l;
        s[StatType.Speed] = 100;
        s[StatType.Crit] = 0.05;
        return s;
    }

    public static CharacterSheet Compute(CharacterBuild build, GameDatabase db)
    {
        var stats = BaseStats(build.Level);
        var abilities = new List<(PieceDef, AbilityDef)>();

        foreach (var (_, piece) in build.Equipped())
        {
            var def = db.Def(piece);
            stats.Add(def.Stats, piece.StatMultiplier);
            if (def.Ability is not null) abilities.Add((def, def.Ability));
        }

        var combos = ComboEvaluator.Evaluate(build, db);
        var percent = new StatBlock();
        var passives = new Dictionary<string, double>();
        foreach (var ac in combos)
        {
            foreach (var b in ac.Combo.Bonuses)
            {
                stats.Add(b.Stat, b.Flat * ac.Stacks);
                percent.Add(b.Stat, b.Percent * ac.Stacks);
            }
            foreach (var p in ac.Combo.Passives)
                passives[p.Id] = passives.GetValueOrDefault(p.Id) + p.Value * ac.Stacks;
        }
        foreach (var st in Enum.GetValues<StatType>())
            stats[st] *= 1.0 + percent[st];

        stats[StatType.Crit] = Math.Clamp(stats[StatType.Crit], 0, 0.75);
        stats[StatType.Speed] = Math.Max(stats[StatType.Speed], 20);

        return new CharacterSheet { Build = build, Stats = stats, Passives = passives, Abilities = abilities, Combos = combos };
    }

    /// <summary>Kaba güç puanı: ganimeti kıyaslamak ve UI için.</summary>
    public static double PieceScore(PieceDef def, PieceInstance p) =>
        def.Stats.Sum(kv => kv.Value * Weight(kv.Key)) * p.StatMultiplier;

    private static double Weight(StatType s) => s switch
    {
        StatType.MaxHp => 0.25,
        StatType.Speed => 1.5,
        StatType.Crit => 100,
        _ => 1.0,
    };
}
