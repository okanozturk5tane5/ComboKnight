using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Generation;

/// <summary>
/// Arketip tabanlı NPC üretici. Gerçek oyuncu yapısı yokken rakip olarak bunlar kullanılır.
/// Arketip; sınıf ağırlıkları, tercih edilen etiketler ve "bölge saflığı" (kombo avcılığı) belirler.
/// </summary>
public static class EnemyGenerator
{
    private static readonly string[] Titles = { "Kara", "Paslı", "Kanlı", "Sessiz", "Yaşlı", "Deli", "Soluk", "Demir" };

    public static CharacterBuild Generate(GameDatabase db, ArchetypeDef arch, int level, DeterministicRng rng, string? name = null)
    {
        var build = new CharacterBuild
        {
            Name = name ?? $"{rng.Pick(Titles)} {arch.Name}",
            Level = level,
            ArchetypeId = arch.Id,
        };

        var classes = Enum.GetValues<PieceClass>();
        // Sıralı liste: Dictionary sıralamasına güvenmeden deterministik seçim.
        var pieces = db.Pieces.Values.OrderBy(p => p.Id, StringComparer.Ordinal).ToList();

        foreach (var region in RegionInfo.All)
        {
            PieceClass? regionClass = null;
            for (var i = 0; i < RegionInfo.SlotsPerRegion; i++)
            {
                var cls = regionClass is { } rc && rng.Chance(arch.RegionPurity)
                    ? rc
                    : rng.PickWeighted(classes, c => arch.ClassWeights.GetValueOrDefault(c, 0.0));
                regionClass ??= cls;

                var part = RegionInfo.PartOf(region);
                var candidates = pieces.Where(p => p.Part == part && p.Class == cls).ToList();
                if (candidates.Count == 0) candidates = pieces.Where(p => p.Part == part).ToList();
                if (candidates.Count == 0) continue;

                var def = rng.PickWeighted(candidates, p => p.Tags.Any(arch.PreferredTags.Contains) ? arch.TagAffinity : 1.0);
                var pieceLevel = Math.Max(1, level - rng.Next(0, 3));
                build.Set(new SlotId(region, i), new PieceInstance(def.Id, pieceLevel, LootGenerator.RollRarity(rng, level)));
            }
        }
        return build;
    }

    public static CharacterBuild GenerateRandom(GameDatabase db, int level, DeterministicRng rng) =>
        Generate(db, rng.Pick(db.Archetypes), level, rng);
}
