using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Generation;
using ComboKnight.Core.Model;
using Xunit;

namespace ComboKnight.Core.Tests;

/// <summary>İkiz gezegen teması: 5 sınıf (GÜÇ, ÇEV, ZEK, FOT, SİM), farklı üçlüler, Habitatçı/Cyborg/Melez ve etiket kombolar.</summary>
public class TwinPlanetTests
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
        var b = TestData.Uniform(PieceClass.Photosynthesis);
        b.Set(new SlotId(Region.Head, 1), new PieceInstance("sym_pack_mask", 5, Rarity.Common));
        b.Set(new SlotId(Region.Head, 2), new PieceInstance("int_plasma_focus", 5, Rarity.Common));
        var combos = ComboEvaluator.Evaluate(b, Db).ToDictionary(c => c.Combo.Id, c => c.Stacks);
        Assert.Equal(1, combos["triad_gaia_mind"]);
        Assert.False(combos.ContainsKey("triad_vanguard"));
        Assert.Equal(5, combos["green_vein"]);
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
    public void Bloom_build_bursts_spores()
    {
        var sheet = CharacterSheet.Compute(TestData.Uniform(PieceClass.Photosynthesis, preferTag: "bloom"), Db);
        Assert.Contains(sheet.Combos, c => c.Combo.Id == "spore_burst" && c.Stacks == 2);
        Assert.Contains(sheet.Combos, c => c.Combo.Id == "living_tree");
        Assert.True(sheet.Passive(Passives.Overgrowth) > 0);
    }

    [Fact]
    public void Gene_sampler_samples_fallen_drones()
    {
        var eater = TestData.Uniform(PieceClass.Symbiosis, preferTag: "adaptive", name: "Örnekleyici");
        var necro = TestData.Uniform(PieceClass.Int, preferTag: "drone", name: "Operatör");
        Assert.Contains(CharacterSheet.Compute(eater, Db).Combos, c => c.Combo.Id == "gene_sampler");
        var r = BattleSimulator.Run(Db, eater, necro, 3);
        Assert.Contains(r.Events, e => e.Text.Contains("gen örneği aldı"));
        Assert.Contains(r.Events, e => e.Text.Contains("kopyaladı"));
    }

    [Fact]
    public void Thorns_and_claws_bleed_and_expose()
    {
        var b = TestData.Uniform(PieceClass.Photosynthesis, preferTag: "thorn", name: "Avcı");
        var r = BattleSimulator.Run(Db, b, TestData.Uniform(PieceClass.Str, name: "Kurban"), 11);
        Assert.Contains(r.Events, e => e.Text.Contains("kanıyor"));
        Assert.Contains(r.Events, e => e.Text.Contains("zayıf noktası"));
    }

    [Fact]
    public void Pheromones_slow_enemies()
    {
        var b = TestData.Uniform(PieceClass.Symbiosis, preferTag: "pheromone", name: "Dokuyucu");
        Assert.Contains(CharacterSheet.Compute(b, Db).Combos, c => c.Combo.Id == "pheromone_haze");
        var r = BattleSimulator.Run(Db, b, TestData.Uniform(PieceClass.Str, preferTag: "carapace", name: "Hedef"), 5);
        Assert.Contains(r.Events, e => e.Text.Contains("yavaşlatıldı"));
    }

    [Fact]
    public void Prototype_weapons_can_misfire()
    {
        var b = TestData.Uniform(PieceClass.Dex, preferTag: "prototype", name: "Avcı");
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
            ["thorn_hunter"] = "thorn_and_claw",
            ["gene_sampler"] = "gene_sampler",
            ["spore_priest"] = "spore_burst",
            ["prototype_hunter"] = "experimental_tech",
            ["signal_jammer"] = "signal_jammer",
            ["pheromone_weaver"] = "pheromone_haze",
            ["bounty_hunter"] = "target_lock",
            ["drone_operator"] = "drone_fleet",
            ["swarm_herder"] = "swarm",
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

    [Fact]
    public void Every_piece_has_exactly_one_origin()
    {
        foreach (var p in Db.Pieces.Values)
            Assert.True(p.Tags.Contains("bio") ^ p.Tags.Contains("mech"), $"{p.Id}: bio ya da mech etiketi tek olmalı");
    }

    [Fact]
    public void Faction_and_hybrid_combos_trigger()
    {
        var bio = ComboEvaluator.Evaluate(TestData.Uniform(PieceClass.Photosynthesis), Db).Select(c => c.Combo.Id).ToList();
        Assert.Contains("habitat_harmony", bio);
        Assert.DoesNotContain("hybrid_tissue", bio);

        var mech = TestData.Uniform(PieceClass.Int);
        Assert.Contains(ComboEvaluator.Evaluate(mech, Db), c => c.Combo.Id == "cyborg_core");

        // Kaşif: kafada bir biyo parça, gerisi mekanik => yalnızca kafa bölgesi Melez.
        mech.Set(new SlotId(Region.Head, 0), new PieceInstance("pho_chlorophyll_crown", 5, Rarity.Common));
        var combos = ComboEvaluator.Evaluate(mech, Db).ToDictionary(c => c.Combo.Id, c => c.Stacks);
        Assert.Equal(1, combos["hybrid_tissue"]);
        Assert.Equal(5, combos["pure_mind"]);
    }

    [Fact]
    public void Combo_names_never_appear_in_visible_names()
    {
        // Parça, yetenek, çağrı ya da arketip adı bir kombo adını içerirse gizli kombo ekranda ele verilir.
        var visible = Db.Pieces.Values.SelectMany(p => new[] { p.Name, p.Ability?.Name ?? "" }
                .Concat(p.Ability?.Effects.Select(e => e.Summon?.Name ?? "") ?? Enumerable.Empty<string>()))
            .Concat(Db.Archetypes.Select(a => a.Name)).Where(n => n.Length > 0).ToList();
        foreach (var c in Db.Combos)
            Assert.DoesNotContain(visible, n => n.Contains(c.Name));
    }
}
