namespace ComboKnight.Core.Combat;

/// <summary>Kombo pasiflerinin bilinen kimlikleri. JSON'daki "id" alanı bunlardan biri olmalı.</summary>
public static class Passives
{
    /// <summary>Alınan fiziksel hasarın Value oranı kadarını saldırana yansıtır.</summary>
    public const string Thorns = "thorns";
    /// <summary>Verilen hasarın Value oranı kadar can çalar.</summary>
    public const string Lifesteal = "lifesteal";
    /// <summary>Hayatta olan her ek düşman başına +Value hasar (kalabalık karşıtı, nekromansere karşı).</summary>
    public const string AntiCrowd = "anticrowd";
    /// <summary>Tek hedefli hasarın Value oranı diğer düşmanlara sıçrar (kalabalık karşıtı).</summary>
    public const string Splash = "splash";
    /// <summary>Çağrılan minyonların statlarına +Value oran.</summary>
    public const string MinionMaster = "minion_master";
    /// <summary>Savaşa Value kadar dolu hamle göstergesiyle başlar (0..1).</summary>
    public const string FirstStrike = "first_strike";
    /// <summary>Her kendi turunda azami canın Value oranı kadar iyileşir.</summary>
    public const string Regen = "regen";
    /// <summary>Savaş başında Value adet minyon çağırır (nekro kombosu).</summary>
    public const string StartingMinions = "starting_minions";
}
