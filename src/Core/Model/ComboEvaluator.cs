using ComboKnight.Core.Data;

namespace ComboKnight.Core.Model;

public sealed record ActiveCombo(ComboDef Combo, int Stacks);

/// <summary>Bir yapıda hangi gizli kombolarin tetiklendiğini hesaplar. Saf fonksiyon.</summary>
public static class ComboEvaluator
{
    public static List<ActiveCombo> Evaluate(CharacterBuild build, GameDatabase db)
    {
        var result = new List<ActiveCombo>();
        foreach (var combo in db.Combos)
        {
            var stacks = Math.Min(CountStacks(combo.Condition, build, db), Math.Max(1, combo.MaxStacks));
            if (stacks > 0) result.Add(new ActiveCombo(combo, stacks));
        }
        return result;
    }

    private static PieceClass?[] RegionClasses(CharacterBuild build, GameDatabase db, Region r) =>
        Enumerable.Range(0, RegionInfo.SlotsPerRegion)
            .Select(i => build.Get(new SlotId(r, i)) is { } p ? db.Def(p).Class : (PieceClass?)null)
            .ToArray();

    private static int CountStacks(ComboCondition c, CharacterBuild build, GameDatabase db)
    {
        switch (c.Type)
        {
            case ComboConditionType.RegionSameClass:
                return RegionInfo.All.Count(r =>
                {
                    var cls = RegionClasses(build, db, r);
                    return cls.All(x => x is not null) && cls.Distinct().Count() == 1 && (c.Class is null || cls[0] == c.Class);
                });

            case ComboConditionType.RegionAllClasses:
                return RegionInfo.All.Count(r =>
                {
                    var cls = RegionClasses(build, db, r);
                    if (!cls.All(x => x is not null) || cls.Distinct().Count() != RegionInfo.SlotsPerRegion) return false;
                    return c.Classes is not { Count: > 0 } set || (set.Count == cls.Length && cls.All(x => set.Contains(x!.Value)));
                });

            case ComboConditionType.RegionHasTags:
                return c.Tags is not { Count: > 0 } tags ? 0 : RegionInfo.All.Count(r =>
                {
                    var defs = Enumerable.Range(0, RegionInfo.SlotsPerRegion)
                        .Select(i => build.Get(new SlotId(r, i)) is { } p ? db.Def(p) : null).ToList();
                    return tags.All(t => defs.Any(d => d is not null && d.Tags.Contains(t)));
                });

            case ComboConditionType.ClassTotal:
                return build.Equipped().Count(e => db.Def(e.Piece).Class == c.Class) >= c.Count ? 1 : 0;

            case ComboConditionType.TagTotal:
            {
                var n = build.Equipped().Count(e => c.Tag is not null && db.Def(e.Piece).Tags.Contains(c.Tag));
                // Count'un her katı bir yığın: 4 "drone" = 1, 8 "drone" = 2 ...
                return c.Count <= 0 ? 0 : n / c.Count;
            }

            case ComboConditionType.LimbSymmetry:
            {
                static string Sig(PieceClass?[] cls) => string.Join(",", cls.Select(x => x?.ToString() ?? "-").OrderBy(x => x));
                var stacks = 0;
                foreach (var (l, r) in new[] { (Region.LeftArm, Region.RightArm), (Region.LeftLeg, Region.RightLeg) })
                {
                    var a = RegionClasses(build, db, l);
                    var b = RegionClasses(build, db, r);
                    if (a.All(x => x is not null) && b.All(x => x is not null) && Sig(a) == Sig(b)) stacks++;
                }
                return stacks;
            }

            default:
                return 0;
        }
    }
}
