namespace ComboKnight.Core.Model;

/// <summary>
/// Parçanın ana stat sınıfı. Kombolar ve "sınıf kimliği" bunun üzerinden oluşur.
/// Yeni bir sınıf eklemek ya da birini yeniden adlandırmak için: bu enum + <see cref="PieceClassInfo"/> + data/*.json.
/// </summary>
public enum PieceClass { Str, Dex, Int, Photosynthesis, Symbiosis }

/// <summary>Parçanın takılabildiği vücut tipi. Kol/bacak hem sol hem sağ bölgeye uyar.</summary>
public enum BodyPart { Head, Torso, Arm, Leg }

/// <summary>6 vücut bölgesi. Her bölgede 3 slot var: toplam 18 parça.</summary>
public enum Region { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

public enum StatType { MaxHp, Power, Spell, Armor, Ward, Speed, Crit }

public enum DamageType { Physical, Magic }

public enum TargetRule { FrontEnemy, RandomEnemy, LowestHpEnemy, AllEnemies, Self, LowestHpAlly }

public enum EffectKind
{
    Damage, Heal, Shield, Poison, Stun, Summon,
    /// <summary>Fiziksel süreli hasar (zehir gibi zırhı deler), "cruelty" pasifiyle güçlenir.</summary>
    Bleed,
    /// <summary>"Zayıf nokta": hedefin Zırh ve Büyü Direnci'ni Duration tur boyunca Scale oranında düşürür.</summary>
    Expose,
    /// <summary>Hedefin hamle göstergesini Scale × 1000 kadar geri alır (EMP, feromon, felç).</summary>
    Delay,
    /// <summary>Hedefin hamle göstergesini Scale × 1000 kadar ileri alır.</summary>
    Haste,
    /// <summary>Rakip kahramanın rastgele bir yeteneğini kopyalayıp kendi statlarıyla kullanır (gen örnekleme).</summary>
    Mimic,
}

public enum ComboConditionType
{
    /// <summary>Bir bölgedeki 3 slotun hepsi aynı sınıf (Class verilirse o sınıf). Her eşleşen bölge 1 yığın.</summary>
    RegionSameClass,
    /// <summary>Bir bölgede 3 farklı sınıf (Classes verilirse tam olarak o üçlü). Her eşleşen bölge 1 yığın.</summary>
    RegionAllClasses,
    /// <summary>Toplam en az Count adet Class sınıfı parça.</summary>
    ClassTotal,
    /// <summary>Toplam en az Count adet Tag etiketli parça.</summary>
    TagTotal,
    /// <summary>Bir bölgede Tags listesindeki her etiketten en az bir parça var (ör. bio + mech = Melez). Her eşleşen bölge 1 yığın.</summary>
    RegionHasTags,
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

/// <summary>Sınıf adları tek yerde: bir sınıfı yeniden adlandırmak için yalnızca burası ve JSON değişir.</summary>
public static class PieceClassInfo
{
    public static readonly PieceClass[] All = Enum.GetValues<PieceClass>();

    public static string ShortName(PieceClass c) => c switch
    {
        PieceClass.Str => "GÜÇ",
        PieceClass.Dex => "ÇEV",
        PieceClass.Int => "ZEK",
        PieceClass.Photosynthesis => "FOT",
        _ => "SİM",
    };

    public static string TurkishName(PieceClass c) => c switch
    {
        PieceClass.Str => "Güç",
        PieceClass.Dex => "Çeviklik",
        PieceClass.Int => "Zekâ",
        PieceClass.Photosynthesis => "Fotosentez",
        _ => "Simbiyoz",
    };
}
