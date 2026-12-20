using ComboKnight.Core.Model;

namespace ComboKnight.Core.Combat;

public sealed class AbilityState(string sourceName, AbilityDef def)
{
    public string SourceName { get; } = sourceName;
    public AbilityDef Def { get; } = def;
    public int Cooldown { get; set; } = def.InitialCooldown ?? def.Cooldown;
}

public sealed class PoisonState
{
    public double PerTurn { get; set; }
    public int TurnsLeft { get; set; }
    public int SourceId { get; init; }
    /// <summary>Kanama (fiziksel) mı, zehir mi? İkisi de zırhı deler; günlükte ve "cruelty" ile ayrışır.</summary>
    public bool IsBleed { get; init; }
}

/// <summary>Savaş sırasındaki değişken durum. Karakterler ve minyonlar aynı sınıfı kullanır.</summary>
public sealed class CombatUnit
{
    public const double GaugeFull = 1000;

    public required int Id { get; init; }
    public required string Name { get; init; }
    public required int Team { get; init; }
    public required StatBlock Stats { get; init; }
    public IReadOnlyDictionary<string, double> Passives { get; init; } = new Dictionary<string, double>();
    public List<AbilityState> Abilities { get; } = new();
    public CombatUnit? Master { get; init; }
    public bool IsMinion => Master is not null;

    public double Hp { get; set; }
    public double Shield { get; set; }
    public double Gauge { get; set; }
    public bool Stunned { get; set; }
    public List<PoisonState> Poisons { get; } = new();
    /// <summary>"Zayıf nokta": savunmadaki azalma oranı ve kalan kendi turu.</summary>
    public double Exposed { get; set; }
    public int ExposedTurns { get; set; }
    /// <summary>Gen Örnekleyici: toplanan gen örneği sayısı (savaşta düşen birimler).</summary>
    public int Samples { get; set; }
    /// <summary>Spor Patlaması: biriken spor yığını.</summary>
    public int Spores { get; set; }

    public bool Alive => Hp > 0;
    public double MaxHp => Stats[StatType.MaxHp];
    public double Passive(string id) => Passives.TryGetValue(id, out var v) ? v : 0;
}
