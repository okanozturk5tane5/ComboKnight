namespace ComboKnight.Core.Combat;

/// <summary>
/// SplitMix64 tabanlı RNG. System.Random yerine kendi uygulamamız: platform/.NET sürümünden bağımsız,
/// sunucuda ve istemcide birebir aynı sonucu verir (asenkron PvP tekrar oynatma için şart).
/// </summary>
public sealed class DeterministicRng
{
    private ulong _state;

    public DeterministicRng(ulong seed) => _state = seed;

    public static ulong SeedFrom(string text)
    {
        // FNV-1a: string.GetHashCode() süreçten sürece değişir, kullanılamaz.
        ulong h = 14695981039346656037UL;
        foreach (var ch in text) { h ^= ch; h *= 1099511628211UL; }
        return h;
    }

    public ulong NextULong()
    {
        var z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>[0,1)</summary>
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

    /// <summary>[min, max)</summary>
    public int Next(int min, int max) => max <= min ? min : min + (int)(NextULong() % (ulong)(max - min));

    public bool Chance(double p) => NextDouble() < p;

    public T Pick<T>(IReadOnlyList<T> items) => items[Next(0, items.Count)];

    public T PickWeighted<T>(IReadOnlyList<T> items, Func<T, double> weight)
    {
        var total = items.Sum(i => Math.Max(0, weight(i)));
        if (total <= 0) return Pick(items);
        var roll = NextDouble() * total;
        foreach (var it in items)
        {
            roll -= Math.Max(0, weight(it));
            if (roll < 0) return it;
        }
        return items[^1];
    }

    /// <summary>Alt sistemler için bağımsız bir akış türetir (ör. her savaş için ayrı RNG).</summary>
    public DeterministicRng Fork() => new(NextULong());
}
