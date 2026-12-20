namespace ComboKnight.Core.Combat;

/// <summary>Kombo pasiflerinin bilinen kimlikleri. JSON'daki "id" alanı bunlardan biri olmalı.</summary>
public static class Passives
{
    /// <summary>Alınan fiziksel hasarın Value oranı kadarını saldırana yansıtır.</summary>
    public const string Thorns = "thorns";
    /// <summary>Verilen hasarın Value oranı kadar can çalar.</summary>
    public const string Lifesteal = "lifesteal";
    /// <summary>Hayatta olan her ek düşman başına +Value hasar (kalabalık karşıtı, dron ve sürülere karşı).</summary>
    public const string AntiCrowd = "anticrowd";
    /// <summary>Tek hedefli hasarın Value oranı diğer düşmanlara sıçrar (kalabalık karşıtı).</summary>
    public const string Splash = "splash";
    /// <summary>Çağrılan minyonların statlarına +Value oran.</summary>
    public const string MinionMaster = "minion_master";
    /// <summary>Savaşa Value kadar dolu hamle göstergesiyle başlar (0..1).</summary>
    public const string FirstStrike = "first_strike";
    /// <summary>Her kendi turunda azami canın Value oranı kadar iyileşir.</summary>
    public const string Regen = "regen";
    /// <summary>Savaş başında Value adet minyon çağırır (Dron Filosu kombosu).</summary>
    public const string StartingMinions = "starting_minions";

    // ---- İkiz gezegen etiket kombolarının pasifleri ----

    /// <summary>Diken ve Pençe: kanayan/zehirli hedeflere +Value hasar; kanama etkileri +Value güçlü.</summary>
    public const string Cruelty = "cruelty";
    /// <summary>Gen Bankası: savaşta düşen her birim (dost/düşman, minyon dahil) +Value güç ve büyü gücü verir.</summary>
    public const string Adaptation = "adaptation";
    /// <summary>Spor Bulutu: her iyileştirme/kalkan yeteneği bir spor yığını biriktirir; alan hasarı yığın başına +Value artar.</summary>
    public const string Overgrowth = "overgrowth";
    /// <summary>Deneysel Teknoloji: yetenek Value olasılıkla bir kez daha ateşlenir (hız aşırtma).</summary>
    public const string Overclock = "overclock";
    /// <summary>Parazit Ağı / Feromon Sisi: her yetenek kullanımında öndeki düşmanın göstergesini Value × 1000 geri alır.</summary>
    public const string Jam = "jam";
    /// <summary>Hedef Kilidi: rakip kahramana +Value hasar; bir düşman düşünce azami canın Value oranında kalkan.</summary>
    public const string TargetLock = "target_lock";
}
