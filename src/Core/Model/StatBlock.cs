namespace ComboKnight.Core.Model;

/// <summary>Sabit boyutlu stat dizisi. Dictionary yerine dizi: hızlı ve deterministik.</summary>
public sealed class StatBlock
{
    private readonly double[] _values = new double[Enum.GetValues<StatType>().Length];

    public double this[StatType s]
    {
        get => _values[(int)s];
        set => _values[(int)s] = value;
    }

    public void Add(StatType s, double v) => _values[(int)s] += v;

    public void Add(IReadOnlyDictionary<StatType, double>? stats, double multiplier = 1.0)
    {
        if (stats is null) return;
        foreach (var (k, v) in stats) _values[(int)k] += v * multiplier;
    }

    public StatBlock Clone()
    {
        var c = new StatBlock();
        Array.Copy(_values, c._values, _values.Length);
        return c;
    }

    public override string ToString() =>
        string.Join(", ", Enum.GetValues<StatType>().Select(s => $"{s}={this[s]:0.##}"));
}
