using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Generation;
using ComboKnight.Core.Model;
using Xunit;

namespace ComboKnight.Core.Tests;

public class DataTests
{
    [Fact]
    public void Data_loads_and_every_part_class_pair_has_pieces()
    {
        var db = TestData.Db;
        Assert.True(db.Pieces.Count >= 24);
        foreach (var cls in Enum.GetValues<PieceClass>())
        foreach (var part in Enum.GetValues<BodyPart>())
            Assert.Contains(db.Pieces.Values, p => p.Class == cls && p.Part == part);
        Assert.NotEmpty(db.Combos);
        Assert.NotEmpty(db.Archetypes);
    }

    [Fact]
    public void Every_combo_passive_is_known()
    {
        var known = typeof(Passives).GetFields().Select(f => (string)f.GetValue(null)!).ToHashSet();
        foreach (var c in TestData.Db.Combos)
        foreach (var p in c.Passives)
            Assert.Contains(p.Id, known);
    }

    [Fact]
    public void There_are_eighteen_slots() => Assert.Equal(18, SlotId.All().Count());

    [Fact]
    public void Validate_rejects_wrong_body_part()
    {
        var b = new CharacterBuild { Level = 1 };
        b.Set(new SlotId(Region.Head, 0), new PieceInstance("str_shell_plate", 1, Rarity.Common));
        Assert.Throws<InvalidDataException>(() => TestData.Db.Validate(b));
    }

    [Fact]
    public void Build_json_roundtrip()
    {
        var b = TestData.Uniform(PieceClass.Dex);
        var copy = CharacterBuild.FromJson(b.ToJson());
        Assert.Equal(b.ToJson(), copy.ToJson());
    }
}

public class ComboTests
{
    [Fact]
    public void Full_str_build_triggers_region_and_total_combos()
    {
        var combos = ComboEvaluator.Evaluate(TestData.Uniform(PieceClass.Str), TestData.Db).ToDictionary(c => c.Combo.Id, c => c.Stacks);
        Assert.Equal(6, combos["pure_strength"]);
        Assert.Equal(1, combos["titan"]);
        Assert.Equal(2, combos["mirror"]);
        Assert.False(combos.ContainsKey("triad_vanguard"));
    }

    [Fact]
    public void Mixed_region_triggers_trinity()
    {
        var b = TestData.Uniform(PieceClass.Str);
        b.Set(new SlotId(Region.Head, 1), new PieceInstance("dex_reflex_visor", 5, Rarity.Common));
        b.Set(new SlotId(Region.Head, 2), new PieceInstance("int_plasma_focus", 5, Rarity.Common));
        var combos = ComboEvaluator.Evaluate(b, TestData.Db).ToDictionary(c => c.Combo.Id, c => c.Stacks);
        Assert.Equal(1, combos["triad_vanguard"]);
        Assert.Equal(5, combos["pure_strength"]);
    }

    [Fact]
    public void Drone_pieces_make_a_drone_operator()
    {
        var b = TestData.Uniform(PieceClass.Int, preferTag: "drone");
        var sheet = CharacterSheet.Compute(b, TestData.Db);
        Assert.Contains(sheet.Combos, c => c.Combo.Id == "drone_fleet" && c.Stacks == 2);
        Assert.Equal(2, sheet.Passive(Passives.StartingMinions));
    }

    [Fact]
    public void Rarity_and_level_multiply_stats()
    {
        var lo = new PieceInstance("str_shell_plate", 1, Rarity.Common).StatMultiplier;
        var hi = new PieceInstance("str_shell_plate", 1, Rarity.Legendary).StatMultiplier;
        var lvl = new PieceInstance("str_shell_plate", 11, Rarity.Common).StatMultiplier;
        Assert.Equal(2.0, hi / lo, 3);
        Assert.True(lvl > lo);
    }

    [Fact]
    public void Codex_records_only_new_discoveries()
    {
        var codex = new ComboCodex();
        var combos = ComboEvaluator.Evaluate(TestData.Uniform(PieceClass.Str), TestData.Db);
        Assert.NotEmpty(codex.Discover(combos));
        Assert.Empty(codex.Discover(combos));
        Assert.True(ComboCodex.FromJson(codex.ToJson()).IsKnown("pure_strength"));
    }
}

public class BattleTests
{
    private static string Fingerprint(BattleResult r) => string.Join("\n", r.Events.Select(e => $"{e.Step}|{e.Kind}|{e.Text}|{e.HpAfter:0.###}"));

    [Fact]
    public void Same_seed_same_battle()
    {
        var db = TestData.Db;
        var a = EnemyGenerator.Generate(db, db.Archetype("hydraulic_crusher"), 8, new DeterministicRng(1));
        var b = EnemyGenerator.Generate(db, db.Archetype("drone_operator"), 8, new DeterministicRng(2));
        var r1 = BattleSimulator.Run(db, a, b, 42);
        var r2 = BattleSimulator.Run(db, a, b, 42);
        Assert.Equal(Fingerprint(r1), Fingerprint(r2));
        Assert.Equal(BattleEventKind.End, r1.Events[^1].Kind);
    }

    [Fact]
    public void Build_from_json_snapshot_replays_identically()
    {
        // Asenkron PvP: sunucuya kaydedilen yapı JSON'dan geri yüklenince aynı savaşı üretmeli.
        var db = TestData.Db;
        var a = EnemyGenerator.Generate(db, db.Archetype("reflex_agent"), 6, new DeterministicRng(7));
        var b = EnemyGenerator.Generate(db, db.Archetype("shell_warden"), 6, new DeterministicRng(8));
        var r1 = BattleSimulator.Run(db, a, b, 99);
        var r2 = BattleSimulator.Run(db, CharacterBuild.FromJson(a.ToJson()), CharacterBuild.FromJson(b.ToJson()), 99);
        Assert.Equal(Fingerprint(r1), Fingerprint(r2));
    }

    [Fact]
    public void Generator_is_deterministic_and_fills_all_slots()
    {
        var db = TestData.Db;
        foreach (var arch in db.Archetypes)
        {
            var a = EnemyGenerator.Generate(db, arch, 10, new DeterministicRng(5));
            var b = EnemyGenerator.Generate(db, arch, 10, new DeterministicRng(5));
            Assert.Equal(a.ToJson(), b.ToJson());
            Assert.Equal(18, a.Equipped().Count());
            db.Validate(a);
        }
    }

    [Fact]
    public void Battles_end_with_a_result_for_many_seeds()
    {
        var db = TestData.Db;
        var wins = new int[3];
        for (ulong s = 0; s < 200; s++)
        {
            var rng = new DeterministicRng(s);
            var a = EnemyGenerator.GenerateRandom(db, 10, rng);
            var b = EnemyGenerator.GenerateRandom(db, 10, rng);
            var r = BattleSimulator.Run(db, a, b, s);
            wins[r.Winner + 1]++;
            Assert.True(r.Actions <= BattleSimulator.MaxActions);
        }
        // Beraberlik nadir olmalı.
        Assert.True(wins[0] < 20, $"Berabere: {wins[0]}");
    }

    [Fact]
    public void Drone_operator_starts_with_drones()
    {
        var db = TestData.Db;
        var necro = TestData.Uniform(PieceClass.Int, preferTag: "drone", name: "Operatör");
        var r = BattleSimulator.Run(db, necro, TestData.Uniform(PieceClass.Str, name: "Ezici"), 1);
        Assert.True(r.Events.Count(e => e.Kind == BattleEventKind.Summon && e.Step == 0) >= 2);
    }
}
