using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Tests;

internal static class TestData
{
    public static readonly GameDatabase Db = GameDatabase.FromDirectory(Path.Combine(AppContext.BaseDirectory, "data"));

    /// <summary>Tüm slotlara, bölgesine uyan ve verilen sınıftaki ilk parçayı takar.</summary>
    public static CharacterBuild Uniform(PieceClass cls, int level = 5, string name = "Test", string? preferTag = null)
    {
        var b = new CharacterBuild { Name = name, Level = level };
        foreach (var slot in SlotId.All())
        {
            var part = RegionInfo.PartOf(slot.Region);
            var def = Db.Pieces.Values.Where(p => p.Class == cls && p.Part == part)
                .OrderByDescending(p => preferTag != null && p.Tags.Contains(preferTag)).ThenBy(p => p.Id).First();
            b.Set(slot, new PieceInstance(def.Id, level, Rarity.Common));
        }
        return b;
    }
}
