using ComboKnight.Core.Chat;
using ComboKnight.Core.Model;
using Xunit;

namespace ComboKnight.Core.Tests;

public class GameContextTests
{
    [Fact]
    public void Describes_player_build_and_active_combos()
    {
        var player = TestData.Uniform(PieceClass.Str, name: "Okan'ın Şövalyesi");
        var text = GameContextBuilder.Describe(TestData.Db, new GameSnapshot { Screen = "Savaş", Player = player, Wins = 3, Losses = 1 });

        Assert.Contains("Okan'ın Şövalyesi", text);
        Assert.Contains("3 galibiyet / 1 mağlubiyet", text);
        Assert.Contains("GÜÇ 18", text);
        var active = CharacterSheet.Compute(player, TestData.Db).Combos;
        Assert.NotEmpty(active);
        Assert.Contains(active[0].Combo.Name, text);
    }

    [Fact]
    public void Never_leaks_undiscovered_enemy_combos()
    {
        var enemy = TestData.Uniform(PieceClass.Int, name: "Rakip");
        var combos = CharacterSheet.Compute(enemy, TestData.Db).Combos;
        Assert.NotEmpty(combos);

        var text = GameContextBuilder.Describe(TestData.Db, new GameSnapshot { Enemy = enemy, Codex = new ComboCodex() });

        foreach (var c in TestData.Db.Combos)
        {
            Assert.DoesNotContain(c.Name, text);
            Assert.DoesNotContain(c.Description, text);
        }
        Assert.Contains("??? gizli kombo", text);
    }

    [Fact]
    public void Known_combos_are_listed_by_name_in_codex_section()
    {
        var combo = TestData.Db.Combos[0];
        var codex = new ComboCodex();
        codex.Discovered.Add(combo.Id);

        var text = GameContextBuilder.Describe(TestData.Db, new GameSnapshot { Codex = codex });

        Assert.Contains($"(1/{TestData.Db.Combos.Count} kombo keşfedildi)", text);
        Assert.Contains($"- {combo.Name}: {combo.Description}", text);
    }

    [Fact]
    public void Log_is_capped_to_last_lines()
    {
        var log = Enumerable.Range(1, 100).Select(i => $"satır {i}").ToList();
        var text = GameContextBuilder.Describe(TestData.Db, new GameSnapshot { RecentLog = log });

        Assert.DoesNotContain("satır 60\n", text + "\n");
        Assert.Contains("satır 61", text);
        Assert.Contains("satır 100", text);
    }
}
