using System.Text.Json;
using System.Text.Json.Serialization;

namespace ComboKnight.Core.Model;

public readonly record struct SlotId(Region Region, int Index)
{
    public override string ToString() => $"{Region}#{Index}";

    public static IEnumerable<SlotId> All()
    {
        foreach (var r in RegionInfo.All)
            for (var i = 0; i < RegionInfo.SlotsPerRegion; i++)
                yield return new SlotId(r, i);
    }
}

/// <summary>Sahip olunan bir parça: tanım + seviye + nadirlik.</summary>
public sealed record PieceInstance(string DefId, int Level, Rarity Rarity)
{
    public double StatMultiplier => (1.0 + 0.12 * (Level - 1)) * RegionInfo.RarityMultiplier(Rarity);
}

/// <summary>
/// Bir karakterin tüm yapısı. Asenkron PvP için sunucuya gönderilecek "anlık görüntü" budur:
/// başka bir oyuncu bu yapıya karşı savaştığında aynı simülasyon çalıştırılır.
/// </summary>
public sealed class CharacterBuild
{
    public string Name { get; set; } = "İsimsiz";
    public int Level { get; set; } = 1;
    public string? ArchetypeId { get; set; }

    /// <summary>18 slot; boş slot null. JSON için anahtar "Head#0" biçiminde.</summary>
    public Dictionary<string, PieceInstance?> Slots { get; set; } = SlotId.All().ToDictionary(s => s.ToString(), _ => (PieceInstance?)null);

    public PieceInstance? Get(SlotId slot) => Slots.TryGetValue(slot.ToString(), out var p) ? p : null;

    public void Set(SlotId slot, PieceInstance? piece) => Slots[slot.ToString()] = piece;

    public IEnumerable<(SlotId Slot, PieceInstance Piece)> Equipped()
    {
        foreach (var s in SlotId.All())
            if (Get(s) is { } p) yield return (s, p);
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);

    public static CharacterBuild FromJson(string json) =>
        JsonSerializer.Deserialize<CharacterBuild>(json, JsonOpts) ?? throw new InvalidDataException("Geçersiz yapı JSON'u");
}
