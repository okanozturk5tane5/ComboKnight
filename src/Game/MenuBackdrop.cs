using Godot;

namespace ComboKnight.Game;

/// <summary>Ana menü arka planı: zindan kapısı silüeti, meşale ışığı ve yükselen közler (kodla çizilir).</summary>
public partial class MenuBackdrop : Control
{
    private struct Ember
    {
        public Vector2 Pos;
        public float Speed, Drift, Size, Life, Phase;
    }

    private readonly RandomNumberGenerator _rng = new();
    private readonly Ember[] _embers = new Ember[90];
    private float _time;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _rng.Seed = 7;
        for (var i = 0; i < _embers.Length; i++) _embers[i] = Spawn(randomHeight: true);
    }

    private Ember Spawn(bool randomHeight)
    {
        var size = Size == Vector2.Zero ? new Vector2(1600, 900) : Size;
        return new Ember
        {
            Pos = new Vector2(_rng.RandfRange(0, size.X), randomHeight ? _rng.RandfRange(0, size.Y) : size.Y + 10),
            Speed = _rng.RandfRange(18, 60),
            Drift = _rng.RandfRange(-12, 12),
            Size = _rng.RandfRange(1.2f, 3.2f),
            Life = _rng.RandfRange(0.4f, 1f),
            Phase = _rng.RandfRange(0, Mathf.Tau),
        };
    }

    public override void _Process(double delta)
    {
        var d = (float)delta;
        _time += d;
        for (var i = 0; i < _embers.Length; i++)
        {
            ref var e = ref _embers[i];
            e.Pos += new Vector2(e.Drift + Mathf.Sin(_time * 1.3f + e.Phase) * 10, -e.Speed) * d;
            if (e.Pos.Y < -10) e = Spawn(randomHeight: false);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var w = Size.X;
        var h = Size.Y;

        // Dikey gradyan: üstte koyu mor, altta kor kırmızısı.
        DrawPolygon(
            new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h) },
            new[] { new Color("#07070c"), new Color("#07070c"), new Color("#2a0e0a"), new Color("#2a0e0a") });

        // Zindan kemeri silüeti (ortada, başlığın arkasında).
        var cx = w / 2;
        var archW = Mathf.Min(760, w * 0.5f);
        var archTop = h * 0.08f;
        var arch = new List<Vector2> { new(cx - archW / 2, h) };
        for (var i = 0; i <= 32; i++)
        {
            var a = Mathf.Pi + Mathf.Pi * i / 32f;
            arch.Add(new Vector2(cx + Mathf.Cos(a) * archW / 2, archTop + archW / 2 + Mathf.Sin(a) * archW / 2));
        }
        arch.Add(new Vector2(cx + archW / 2, h));
        DrawColoredPolygon(arch.ToArray(), new Color(0.02f, 0.02f, 0.035f, 0.85f));
        DrawPolyline(arch.ToArray(), new Color(0.55f, 0.4f, 0.15f, 0.25f), 3);

        // Kemer taşları.
        for (var i = 1; i < 32; i += 2)
        {
            var a = Mathf.Pi + Mathf.Pi * i / 32f;
            var center = new Vector2(cx, archTop + archW / 2);
            var inner = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (archW / 2);
            var outer = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (archW / 2 + 26);
            DrawLine(inner, outer, new Color(0.35f, 0.25f, 0.12f, 0.35f), 2);
        }

        // Titreşen meşale ışıkları.
        foreach (var side in new[] { -1f, 1f })
        {
            var pos = new Vector2(cx + side * (archW / 2 + 70), h * 0.46f);
            var flicker = 0.85f + 0.15f * Mathf.Sin(_time * 9 + side * 3) * Mathf.Sin(_time * 5.3f);
            for (var r = 16; r >= 1; r--)
                DrawCircle(pos, r * 10 * flicker, new Color(1f, 0.45f, 0.1f, 0.018f));
            DrawCircle(pos, 7 * flicker, new Color(1f, 0.8f, 0.4f, 0.9f));
            DrawRect(new Rect2(pos + new Vector2(-4, 8), new Vector2(8, 46)), new Color("#3b2a1a"));
        }

        // Közler.
        foreach (var e in _embers)
        {
            var glow = 0.5f + 0.5f * Mathf.Sin(_time * 4 + e.Phase);
            var alpha = Mathf.Clamp(e.Pos.Y / h, 0, 1) * e.Life * (0.5f + 0.5f * glow);
            DrawCircle(e.Pos, e.Size * 2.2f, new Color(1f, 0.4f, 0.1f, alpha * 0.18f));
            DrawCircle(e.Pos, e.Size, new Color(1f, 0.75f, 0.35f, alpha));
        }

        // Kenar karartması.
        var vign = new Color(0, 0, 0, 0.55f);
        var clear = new Color(0, 0, 0, 0);
        DrawPolygon(new[] { new Vector2(0, 0), new Vector2(w * 0.18f, 0), new Vector2(w * 0.18f, h), new Vector2(0, h) }, new[] { vign, clear, clear, vign });
        DrawPolygon(new[] { new Vector2(w * 0.82f, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(w * 0.82f, h) }, new[] { clear, vign, vign, clear });
    }
}

/// <summary>Başlığın üstündeki kalkan + çapraz kılıç amblemi.</summary>
public partial class KnightEmblem : Control
{
    private float _time;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(140, 130);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var c = Size / 2 + new Vector2(0, 4);
        var gold = new Color("#d4ac0d");
        var steel = new Color("#aab7b8");

        // Çapraz kılıçlar.
        foreach (var dir in new[] { -1f, 1f })
        {
            var tip = c + new Vector2(dir * 66, -62);
            var hilt = c + new Vector2(-dir * 52, 52);
            DrawLine(hilt, tip, steel, 6);
            DrawLine(hilt, tip, new Color("#eaeded"), 2);
            var guardDir = (tip - hilt).Normalized().Orthogonal();
            var guard = hilt + (tip - hilt).Normalized() * 16;
            DrawLine(guard - guardDir * 14, guard + guardDir * 14, gold, 5);
            DrawCircle(hilt, 5, gold);
        }

        // Kalkan.
        var s = new[]
        {
            c + new Vector2(-38, -40), c + new Vector2(38, -40), c + new Vector2(38, 2),
            c + new Vector2(24, 28), c + new Vector2(0, 46), c + new Vector2(-24, 28), c + new Vector2(-38, 2),
        };
        DrawColoredPolygon(s, new Color("#641e16"));
        var outline = s.Append(s[0]).ToArray();
        DrawPolyline(outline, gold, 4, true);

        // Kalkan üstünde üç sınıf taşı (GÜÇ / ÇEV / ZEK) — kombo fikrinin simgesi.
        var pulse = 0.75f + 0.25f * Mathf.Sin(_time * 2.4f);
        var gems = new[] { (new Vector2(-16, -16), new Color("#e74c3c")), (new Vector2(16, -16), new Color("#2ecc71")), (new Vector2(0, 12), new Color("#3498db")) };
        foreach (var (off, col) in gems)
        {
            DrawCircle(c + off, 11 * pulse, new Color(col, 0.25f));
            DrawCircle(c + off, 7, col);
        }
        DrawLine(c + gems[0].Item1, c + gems[1].Item1, new Color(gold, 0.6f), 2);
        DrawLine(c + gems[1].Item1, c + gems[2].Item1, new Color(gold, 0.6f), 2);
        DrawLine(c + gems[2].Item1, c + gems[0].Item1, new Color(gold, 0.6f), 2);
    }
}
