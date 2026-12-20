using System.Text.Json;

namespace ComboKnight.Core.Model;

/// <summary>Oyuncunun keşfettiği gizli kombolar. Kombo, oyuncunun yapısında tetiklendiğinde açılır.</summary>
public sealed class ComboCodex
{
    public HashSet<string> Discovered { get; set; } = new();

    public bool IsKnown(string comboId) => Discovered.Contains(comboId);

    /// <summary>Yeni keşfedilen kombo kimliklerini döndürür.</summary>
    public List<string> Discover(IEnumerable<ActiveCombo> combos) =>
        combos.Select(c => c.Combo.Id).Where(id => Discovered.Add(id)).ToList();

    public string ToJson() => JsonSerializer.Serialize(this);

    public static ComboCodex FromJson(string json) =>
        string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<ComboCodex>(json) ?? new();
}
