namespace ComboKnight.Core.Model;

/// <summary>Parçanın sınıfı. Kombolar ve "sınıf kimliği" bunun üzerinden oluşur.</summary>
public enum PieceClass { Str, Agi, Int }

/// <summary>Parçanın takılabildiği vücut tipi. Kol/bacak hem sol hem sağ bölgeye uyar.</summary>
public enum BodyPart { Head, Torso, Arm, Leg }

/// <summary>6 vücut bölgesi. Her bölgede 3 slot var: toplam 18 parça.</summary>
public enum Region { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

public enum StatType { MaxHp, Power, Spell, Armor, Ward, Speed, Crit }

public enum DamageType { Physical, Magic }

public enum TargetRule { FrontEnemy, RandomEnemy, LowestHpEnemy, AllEnemies, Self, LowestHpAlly }

public enum EffectKind { Damage, Heal, Shield, Poison, Stun, Summon }

public enum ComboConditionType
{
    /// <summary>Bir bölgedeki 3 slotun hepsi aynı sınıf (Class verilirse o sınıf). Her eşleşen bölge 1 yığın.</summary>
    RegionSameClass,
    /// <summary>Bir bölgede 3 farklı sınıf. Her eşleşen bölge 1 yığın.</summary>
    RegionAllClasses,
    /// <summary>Toplam en az Count adet Class sınıfı parça.</summary>
    ClassTotal,
    /// <summary>Toplam en az Count adet Tag etiketli parça.</summary>
    TagTotal,
    /// <summary>Sol ve sağ uzuvlar (kol/kol, bacak/bacak) aynı sınıf dağılımına sahip. Her simetrik çift 1 yığın.</summary>
    LimbSymmetry,
}

public static class RegionInfo
{
    public const int SlotsPerRegion = 3;
    public static readonly Region[] All = Enum.GetValues<Region>();

    public static BodyPart PartOf(Region r) => r switch
    {
        Region.Head => BodyPart.Head,
        Region.Torso => BodyPart.Torso,
        Region.LeftArm or Region.RightArm => BodyPart.Arm,
        _ => BodyPart.Leg,
    };

    public static string TurkishName(Region r) => r switch
    {
        Region.Head => "Baş",
        Region.Torso => "Gövde",
        Region.LeftArm => "Sol Kol",
        Region.RightArm => "Sağ Kol",
        Region.LeftLeg => "Sol Bacak",
        _ => "Sağ Bacak",
    };

    public static double RarityMultiplier(Rarity r) => r switch
    {
        Rarity.Common => 1.0,
        Rarity.Uncommon => 1.15,
        Rarity.Rare => 1.35,
        Rarity.Epic => 1.6,
        _ => 2.0,
    };

    public static string TurkishName(Rarity r) => r switch
    {
        Rarity.Common => "Sıradan",
        Rarity.Uncommon => "Nadir Olmayan",
        Rarity.Rare => "Nadir",
        Rarity.Epic => "Destansı",
        _ => "Efsanevi",
    };
}
