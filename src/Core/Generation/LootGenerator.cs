using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Generation;

/// <summary>Ganimet: oyuncu seviyesinde parça düşer, nadirlik istatistikleri çarpar.</summary>
public static class LootGenerator
{
    public static Rarity RollRarity(DeterministicRng rng, int level, double luck = 0)
    {
        // Seviye ve şans yükseldikçe üst nadirliklerin ağırlığı artar.
        var bonus = Math.Min(level * 0.5, 15) + luck;
        var weights = new (Rarity R, double W)[]
        {
            (Rarity.Common, 60),
            (Rarity.Uncommon, 25 + bonus * 0.5),
            (Rarity.Rare, 10 + bonus * 0.4),
            (Rarity.Epic, 4 + bonus * 0.2),
            (Rarity.Legendary, 1 + bonus * 0.05),
        };
        return rng.PickWeighted(weights, w => w.W).R;
    }

    public static PieceInstance Roll(GameDatabase db, DeterministicRng rng, int level, PieceClass? cls = null)
    {
        var pool = db.Pieces.Values.Where(p => cls is null || p.Class == cls).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
        var def = rng.Pick(pool);
        return new PieceInstance(def.Id, level, RollRarity(rng, level));
    }
}
