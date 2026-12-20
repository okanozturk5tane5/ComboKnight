using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Generation;
using ComboKnight.Core.Model;
using Xunit;

namespace ComboKnight.Core.Tests;

/// <summary>5 sınıf (GÜÇ, ÇEV, ZEK, İNA, HAF), farklı üçlüler ve Yeni Güneş temalı etiket kombolar.</summary>
public class FiveClassTests
{
    private static GameDatabase Db => TestData.Db;

    [Fact]
    public void There_are_five_classes_with_at_least_twelve_pieces_each()
    {
        Assert.Equal(5, PieceClassInfo.All.Length);
        foreach (var cls in PieceClassInfo.All)
            Assert.True(Db.Pieces.Values.Count(p => p.Class == cls) >= 12, $"{cls} için 12'den az parça var");
    }

    [Fact]
    public void Every_distinct_class_triple_has_exactly_one_combo()
    {
        var classes = PieceClassInfo.All;
        var triples = new List<HashSet<PieceClass>>();
        for (var a = 0; a < classes.Length; a++)
        for (var b = a + 1; b < classes.Length; b++)
        for (var c = b + 1; c < classes.Length; c++)
            triples.Add(new() { classes[a], classes[b], classes[c] });
        Assert.Equal(10, triples.Count);

        var tripleCombos = Db.Combos.Where(c => c.Condition.Type == ComboConditionType.RegionAllClasses).ToList();
        foreach (var t in triples)
            Assert.Single(tripleCombos, c => c.Condition.Classes is { } set && set.ToHashSet().SetEquals(t));
    }

    [Fact]
    public void Every_class_has_a_same_class_region_combo()
    {
        foreach (var cls in PieceClassInfo.All)
            Assert.Contains(Db.Combos, c => c.Condition.Type == ComboConditionType.RegionSameClass && c.Condition.Class == cls);
    }

    [Fact]
    public void Specific_triple_triggers_only_its_own_combo()
    {
        var b = TestData.Uniform(PieceClass.Faith);
        b.Set(new SlotId(Region.Head, 1), new PieceInstance("mem_echo_mask", 5, Rarity.Common));
        b.Set(new SlotId(Region.Head, 2), new PieceInstance("int_circlet", 5, Rarity.Common));
        var combos = ComboEvaluator.Evaluate(b, Db).ToDictionary(c => c.Combo.Id, c => c.Stacks);
        Assert.Equal(1, combos["triad_prophecy"]);
        Assert.False(combos.ContainsKey("trinity"));
        Assert.Equal(5, combos["holy_bulwark"]);
    }

    [Fact]
    public void Every_tag_combo_is_reachable()
    {
        foreach (var combo in Db.Combos.Where(c => c.Condition.Type == ComboConditionType.TagTotal))
        {
            // Etiketli parçaların takılabildiği slot sayısı kombo eşiğine yetmeli.
            var parts = Db.Pieces.Values.Where(p => p.Tags.Contains(combo.Condition.Tag!)).Select(p => p.Part).ToHashSet();
            var slots = SlotId.All().Count(s => parts.Contains(RegionInfo.PartOf(s.Region)));
            Assert.True(slots >= combo.Condition.Count, $"{combo.Id}: {slots} slot < {combo.Condition.Count}");
        }
    }

    [Fact]
    public void Every_effect_kind_is_used_by_some_piece()
    {
        var used = Db.Pieces.Values.SelectMany(p => p.Ability?.Effects ?? new()).Select(e => e.Kind).ToHashSet();
        foreach (var k in Enum.GetValues<EffectKind>()) Assert.Contains(k, used);
    }

    [Fact]
    public void Every_class_appears_in_some_archetype()
    {
        foreach (var cls in PieceClassInfo.All)
            Assert.Contains(Db.Archetypes, a => a.ClassWeights.GetValueOrDefault(cls) >= 0.5);
    }

    [Fact]
    public void Faith_dusk_build_is_a_dusk_priest()
    {
        var sheet = CharacterSheet.Compute(TestData.Uniform(PieceClass.Faith, preferTag: "dusk"), Db);
        Assert.Contains(sheet.Combos, c => c.Combo.Id == "dusk_priest" && c.Stacks == 2);
        Assert.Contains(sheet.Combos, c => c.Combo.Id == "saint");
        Assert.True(sheet.Passive(Passives.Dusk) > 0);
    }

    [Fact]
    public void Memory_eater_devours_fallen_minions()
    {
        var eater = TestData.Uniform(PieceClass.Memory, preferTag: "devourer", name: "Yiyici");
        var necro = TestData.Uniform(PieceClass.Int, preferTag: "undead", name: "Nekro");
        Assert.Contains(CharacterSheet.Compute(eater, Db).Combos, c => c.Combo.Id == "memory_eater");
        var r = BattleSimulator.Run(Db, eater, necro, 3);
        Assert.Contains(r.Events, e => e.Text.Contains("anısını yuttu"));
        Assert.Contains(r.Events, e => e.Text.Contains("kopyaladı"));
    }

    [Fact]
    public void Inquisitor_bleeds_and_exposes()
    {
        var b = TestData.Uniform(PieceClass.Faith, preferTag: "inquisitor", name: "Engizitör");
        var r = BattleSimulator.Run(Db, b, TestData.Uniform(PieceClass.Str, name: "Kurban"), 11);
        Assert.Contains(r.Events, e => e.Text.Contains("kanıyor"));
        Assert.Contains(r.Events, e => e.Text.Contains("itiraf etti"));
    }

    [Fact]
    public void Uprooted_pushes_enemies_back_in_time()
    {
        var b = TestData.Uniform(PieceClass.Memory, preferTag: "exile", name: "Sürgün");
        Assert.Contains(CharacterSheet.Compute(b, Db).Combos, c => c.Combo.Id == "uprooted");
        var r = BattleSimulator.Run(Db, b, TestData.Uniform(PieceClass.Str, preferTag: "heavy", name: "Hedef"), 5);
        Assert.Contains(r.Events, e => e.Text.Contains("zamanda geri itildi"));
    }

    [Fact]
    public void Relic_weapons_can_misfire()
    {
        var b = TestData.Uniform(PieceClass.Dex, preferTag: "relic", name: "Avcı");
        var misfires = 0;
        for (ulong s = 0; s < 20; s++)
            misfires += BattleSimulator.Run(Db, b, TestData.Uniform(PieceClass.Str, name: "Hedef"), s).Events.Count(e => e.Text.Contains("arıza"));
        Assert.True(misfires > 0);
    }

    [Fact]
    public void New_archetypes_generate_valid_builds_with_their_signature_combo()
    {
        var signature = new Dictionary<string, string>
        {
            ["truth_seeker"] = "truth_seeker",
            ["memory_eater"] = "memory_eater",
            ["dusk_priest"] = "dusk_priest",
            ["relic_hunter"] = "relic_hunter",
            ["uprooted"] = "uprooted",
            ["guild_soldier"] = "guild_soldier",
        };
        foreach (var (arch, combo) in signature)
        {
            var hits = 0;
            for (ulong s = 0; s < 20; s++)
            {
                var b = EnemyGenerator.Generate(Db, Db.Archetype(arch), 10, new DeterministicRng(s));
                Db.Validate(b);
                if (ComboEvaluator.Evaluate(b, Db).Any(c => c.Combo.Id == combo)) hits++;
            }
            Assert.True(hits >= 10, $"{arch}: imza kombosu yalnızca {hits}/20 yapıda çıktı");
        }
    }
}
