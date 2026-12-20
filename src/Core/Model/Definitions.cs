namespace ComboKnight.Core.Model;

// JSON'dan okunan, değişmez tasarım verileri (data-driven).

public sealed record EffectDef
{
    public EffectKind Kind { get; init; }
    public TargetRule Target { get; init; } = TargetRule.FrontEnemy;
    /// <summary>Etkinin hangi stat ile ölçekleneceği (Power => fiziksel, Spell => büyü).</summary>
    public StatType ScaleStat { get; init; } = StatType.Power;
    public double Scale { get; init; } = 1.0;
    /// <summary>Zehir için tur sayısı.</summary>
    public int Duration { get; init; }
    /// <summary>
    /// Etkinin gerçekleşme olasılığı (0..1). Sersemletmede isabet şansı; hasar ve diğer etkilerde
    /// 1'den küçükse "arıza" riski (kadim teknoloji silahları).
    /// </summary>
    public double Chance { get; init; } = 1.0;
    public SummonDef? Summon { get; init; }
}

public sealed record SummonDef
{
    public string Name { get; init; } = "Minyon";
    /// <summary>Çağıranın Spell değerinin katı olarak can.</summary>
    public double HpScale { get; init; } = 2.0;
    /// <summary>Çağıranın Spell değerinin katı olarak saldırı gücü.</summary>
    public double PowerScale { get; init; } = 0.4;
    public double Speed { get; init; } = 90;
    public int Count { get; init; } = 1;
    /// <summary>Bir çağıranın aynı anda sahip olabileceği en fazla minyon.</summary>
    public int MaxAlive { get; init; } = 3;
}

public sealed record AbilityDef
{
    public string Name { get; init; } = "";
    /// <summary>Kendi tur sayısı cinsinden bekleme süresi.</summary>
    public int Cooldown { get; init; } = 3;
    /// <summary>Savaş başında kalan bekleme. Verilmezse Cooldown kullanılır.</summary>
    public int? InitialCooldown { get; init; }
    public List<EffectDef> Effects { get; init; } = new();
}

public sealed record PieceDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public PieceClass Class { get; init; }
    public BodyPart Part { get; init; }
    public List<string> Tags { get; init; } = new();
    /// <summary>Seviye 1, Sıradan nadirlikteki statlar. Seviye ve nadirlik ile çarpılır.</summary>
    public Dictionary<StatType, double> Stats { get; init; } = new();
    public AbilityDef? Ability { get; init; }
}

public sealed record PassiveDef
{
    /// <summary>Bilinen pasif kimlikleri için bkz. <see cref="Combat.Passives"/>.</summary>
    public string Id { get; init; } = "";
    public double Value { get; init; }
}

public sealed record StatBonus
{
    public StatType Stat { get; init; }
    public double Flat { get; init; }
    /// <summary>0.10 = %10.</summary>
    public double Percent { get; init; }
}

public sealed record ComboCondition
{
    public ComboConditionType Type { get; init; }
    public PieceClass? Class { get; init; }
    /// <summary>RegionAllClasses için: bölgedeki 3 sınıfın tam olarak bu küme olması gerekir.</summary>
    public List<PieceClass>? Classes { get; init; }
    public string? Tag { get; init; }
    /// <summary>RegionHasTags için: bölgede bu etiketlerin her biri bulunmalı.</summary>
    public List<string>? Tags { get; init; }
    public int Count { get; init; }
}

public sealed record ComboDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>Keşfedilmeden önce kodekste görünen ipucu.</summary>
    public string Hint { get; init; } = "";
    public ComboCondition Condition { get; init; } = new();
    public int MaxStacks { get; init; } = 1;
    /// <summary>Yığın başına uygulanır.</summary>
    public List<StatBonus> Bonuses { get; init; } = new();
    /// <summary>Yığın başına Value ile toplanır.</summary>
    public List<PassiveDef> Passives { get; init; } = new();
}

public sealed record ArchetypeDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public Dictionary<PieceClass, double> ClassWeights { get; init; } = new();
    /// <summary>Bu etiketlere sahip parçaların seçilme ağırlığı çarpanı.</summary>
    public List<string> PreferredTags { get; init; } = new();
    public double TagAffinity { get; init; } = 3.0;
    /// <summary>0..1: bir bölgede ilk seçilen sınıfı tekrar seçme olasılığı (kombo avcılığı).</summary>
    public double RegionPurity { get; init; } = 0.3;
}
