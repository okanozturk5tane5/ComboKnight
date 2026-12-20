using System.Text.Json;
using System.Text.Json.Serialization;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Data;

/// <summary>Tüm tasarım verisini (parçalar, kombolar, arketipler) tutar. JSON'dan yüklenir, motordan bağımsızdır.</summary>
public sealed class GameDatabase
{
    public IReadOnlyDictionary<string, PieceDef> Pieces { get; }
    public IReadOnlyList<ComboDef> Combos { get; }
    public IReadOnlyList<ArchetypeDef> Archetypes { get; }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public GameDatabase(IEnumerable<PieceDef> pieces, IEnumerable<ComboDef> combos, IEnumerable<ArchetypeDef> archetypes)
    {
        var dict = new Dictionary<string, PieceDef>();
        foreach (var p in pieces)
        {
            if (string.IsNullOrWhiteSpace(p.Id)) throw new InvalidDataException("Parça Id boş olamaz");
            if (!dict.TryAdd(p.Id, p)) throw new InvalidDataException($"Tekrarlanan parça Id: {p.Id}");
        }
        Pieces = dict;
        Combos = combos.ToList();
        if (Combos.GroupBy(c => c.Id).FirstOrDefault(g => g.Count() > 1) is { } dup)
            throw new InvalidDataException($"Tekrarlanan kombo Id: {dup.Key}");
        Archetypes = archetypes.ToList();
    }

    public static GameDatabase FromJson(string piecesJson, string combosJson, string archetypesJson) => new(
        Parse<List<PieceDef>>(piecesJson),
        Parse<List<ComboDef>>(combosJson),
        Parse<List<ArchetypeDef>>(archetypesJson));

    /// <summary>Bir klasördeki pieces.json, combos.json, archetypes.json dosyalarını yükler (testler/sunucu için).</summary>
    public static GameDatabase FromDirectory(string dir) => FromJson(
        File.ReadAllText(Path.Combine(dir, "pieces.json")),
        File.ReadAllText(Path.Combine(dir, "combos.json")),
        File.ReadAllText(Path.Combine(dir, "archetypes.json")));

    private static T Parse<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, JsonOptions) ?? throw new InvalidDataException($"{typeof(T).Name} okunamadı");

    public PieceDef Def(PieceInstance p) =>
        Pieces.TryGetValue(p.DefId, out var d) ? d : throw new KeyNotFoundException($"Bilinmeyen parça: {p.DefId}");

    public ArchetypeDef Archetype(string id) => Archetypes.First(a => a.Id == id);

    public static bool CanEquip(PieceDef def, SlotId slot) => def.Part == RegionInfo.PartOf(slot.Region);

    /// <summary>Kurala aykırı parça varsa istisna fırlatır. Sunucudan gelen yapılar için de kullanılmalı.</summary>
    public void Validate(CharacterBuild build)
    {
        foreach (var (slot, piece) in build.Equipped())
        {
            var def = Def(piece);
            if (!CanEquip(def, slot))
                throw new InvalidDataException($"{def.Name} ({def.Part}) {slot} slotuna takılamaz");
            if (piece.Level < 1 || piece.Level > build.Level)
                throw new InvalidDataException($"{def.Name} seviyesi geçersiz: {piece.Level}");
        }
    }
}
