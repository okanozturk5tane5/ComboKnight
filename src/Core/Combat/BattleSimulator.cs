using ComboKnight.Core.Data;
using ComboKnight.Core.Model;

namespace ComboKnight.Core.Combat;

public sealed record BattleResult(
    /// <summary>0 = sol takım, 1 = sağ takım, -1 = berabere.</summary>
    int Winner,
    IReadOnlyList<BattleEvent> Events,
    int Actions,
    IReadOnlyList<CharacterSheet> Sheets);

/// <summary>
/// Deterministik otomatik savaş. Aynı (yapılar, seed) => birebir aynı sonuç.
/// Zaman çizelgesi (ATB) modeli: her birimin göstergesi hızı kadar dolar, dolan hamle yapar.
/// Godot'a bağımlı değildir; sunucuda da çalışabilir.
/// </summary>
public sealed class BattleSimulator
{
    public const int MaxActions = 400;
    public const double CritMultiplier = 1.5;
    /// <summary>Bu hamleden sonra "Zehirli Atmosfer" başlar: her hamlede artan, kalkanı delen hasar (sonsuz savaşları önler).</summary>
    public const int SuddenDeathAfter = 200;
    /// <summary>Minyonlar her kendi turunda azami canlarının bu oranını kaybeder (çürüme).</summary>
    public const double MinionDecay = 0.08;
    /// <summary>Gen Örnekleyici'nin toplayabileceği en fazla gen örneği.</summary>
    public const int MaxSamples = 10;
    /// <summary>Spor Bulutu'nun biriktirebileceği en fazla spor.</summary>
    public const int MaxSpores = 8;
    /// <summary>Gen Örnekleyici'nin kopyaladığı yeteneklerin gücü.</summary>
    public const double MimicStrength = 0.75;

    private readonly GameDatabase _db;
    private readonly DeterministicRng _rng;
    private readonly List<CombatUnit>[] _teams = { new(), new() };
    private readonly CombatUnit[] _heroes = new CombatUnit[2];
    private readonly List<BattleEvent> _events = new();
    private int _nextId;
    private int _actions;

    private BattleSimulator(GameDatabase db, ulong seed)
    {
        _db = db;
        _rng = new DeterministicRng(seed);
    }

    public static BattleResult Run(GameDatabase db, CharacterBuild left, CharacterBuild right, ulong seed)
    {
        db.Validate(left);
        db.Validate(right);
        return new BattleSimulator(db, seed).Simulate(left, right);
    }

    private IEnumerable<CombatUnit> AllUnits => _teams[0].Concat(_teams[1]);

    private BattleResult Simulate(CharacterBuild left, CharacterBuild right)
    {
        var sheets = new[] { CharacterSheet.Compute(left, _db), CharacterSheet.Compute(right, _db) };
        for (var t = 0; t < 2; t++)
        {
            var hero = CreateHero(sheets[t], t);
            _heroes[t] = hero;
            _teams[t].Add(hero);
        }

        Emit(BattleEventKind.Start, $"{_heroes[0].Name} (Sv {left.Level}) vs {_heroes[1].Name} (Sv {right.Level})");
        for (var t = 0; t < 2; t++)
        {
            foreach (var ac in sheets[t].Combos)
                Emit(BattleEventKind.ComboReveal, $"{_heroes[t].Name}: {ac.Combo.Name} x{ac.Stacks}", _heroes[t].Id, comboId: ac.Combo.Id);
        }
        for (var t = 0; t < 2; t++)
        {
            var n = (int)_heroes[t].Passive(Passives.StartingMinions);
            if (n > 0) Summon(_heroes[t], DefaultSummon with { Count = n, MaxAlive = n }, "Dron Filosu");
        }

        var winner = Loop();
        var endText = winner < 0 ? "Berabere!" : $"{_heroes[winner].Name} kazandı!";
        Emit(BattleEventKind.End, endText, winner >= 0 ? _heroes[winner].Id : null);
        return new BattleResult(winner, _events, _actions, sheets);
    }

    private static readonly SummonDef DefaultSummon = new() { Name = "Saldırı Dronu", HpScale = 1.3, PowerScale = 0.35, Speed = 90 };

    private int Loop()
    {
        while (_actions < MaxActions)
        {
            if (Winner() is { } w) return w;

            var alive = AllUnits.Where(u => u.Alive).ToList();
            // Zamanı, birinin göstergesi dolana kadar ilerlet.
            var dt = alive.Min(u => Math.Max(0, Math.Ceiling((CombatUnit.GaugeFull - u.Gauge) / u.Stats[StatType.Speed])));
            foreach (var u in alive) u.Gauge += u.Stats[StatType.Speed] * dt;

            var actor = alive.Where(u => u.Gauge >= CombatUnit.GaugeFull)
                .OrderByDescending(u => u.Gauge).ThenBy(u => u.Id).First();
            actor.Gauge -= CombatUnit.GaugeFull;
            _actions++;
            TakeTurn(actor);
        }

        if (Winner() is { } last) return last;
        // Süre doldu: kalan can yüzdesi yüksek olan kazanır.
        var r0 = _heroes[0].Hp / _heroes[0].MaxHp;
        var r1 = _heroes[1].Hp / _heroes[1].MaxHp;
        Emit(BattleEventKind.Action, "Süre doldu! Kalan cana göre karar veriliyor.");
        return r0 > r1 ? 0 : r1 > r0 ? 1 : -1;
    }

    private int? Winner()
    {
        var d0 = !_heroes[0].Alive;
        var d1 = !_heroes[1].Alive;
        if (d0 && d1) return -1;
        if (d0) return 1;
        if (d1) return 0;
        return null;
    }

    private CombatUnit CreateHero(CharacterSheet sheet, int team)
    {
        var u = new CombatUnit
        {
            Id = _nextId++,
            Name = sheet.Build.Name,
            Team = team,
            Stats = sheet.Stats.Clone(),
            Passives = sheet.Passives,
        };
        u.Hp = u.MaxHp;
        u.Gauge = Math.Clamp(u.Passive(Passives.FirstStrike), 0, 0.99) * CombatUnit.GaugeFull;
        foreach (var (src, ab) in sheet.Abilities) u.Abilities.Add(new AbilityState(src.Name, ab));
        return u;
    }

    // ---------------------------------------------------------------- tur

    private void TakeTurn(CombatUnit actor)
    {
        // Zehir
        if (actor.Poisons.Count > 0)
        {
            var total = actor.Poisons.Sum(p => p.PerTurn);
            var source = actor.Poisons.All(p => p.IsBleed) ? "kanamadan" : actor.Poisons.Any(p => p.IsBleed) ? "zehir ve kanamadan" : "zehirden";
            foreach (var p in actor.Poisons) p.TurnsLeft--;
            actor.Poisons.RemoveAll(p => p.TurnsLeft <= 0);
            actor.Hp -= total;
            Emit(BattleEventKind.Poison, $"{actor.Name} {source} {total:0} hasar aldı", null, actor, total);
            if (CheckDeath(actor)) return;
        }

        if (_actions > SuddenDeathAfter && !actor.IsMinion)
        {
            var fog = actor.MaxHp * 0.005 * (_actions - SuddenDeathAfter);
            actor.Hp -= fog;
            Emit(BattleEventKind.Damage, $"Zehirli Atmosfer {actor.Name} için {fog:0} hasar verdi", null, actor, fog);
            if (CheckDeath(actor)) return;
        }

        if (actor.IsMinion)
        {
            actor.Hp -= actor.MaxHp * MinionDecay;
            if (CheckDeath(actor)) return;
        }

        // Yenilenme
        var regen = actor.Passive(Passives.Regen);
        if (regen > 0 && actor.Hp < actor.MaxHp) Heal(actor, actor, actor.MaxHp * regen, "yenilenme");

        if (actor.ExposedTurns > 0 && --actor.ExposedTurns == 0) actor.Exposed = 0;

        if (actor.Stunned)
        {
            actor.Stunned = false;
            Emit(BattleEventKind.Stun, $"{actor.Name} sersemlemiş, turu kaçırdı", null, actor);
            return;
        }

        foreach (var a in actor.Abilities) a.Cooldown--;

        var chosen = actor.Abilities
            .Where(a => a.Cooldown <= 0 && IsUseful(actor, a.Def))
            .OrderByDescending(a => a.Def.Cooldown)
            .FirstOrDefault();

        if (chosen is null)
        {
            BasicAttack(actor);
            return;
        }

        chosen.Cooldown = chosen.Def.Cooldown;
        Emit(BattleEventKind.Action, $"{actor.Name} » {chosen.Def.Name} ({chosen.SourceName})", actor.Id);
        UseAbility(actor, chosen.Def);

        var overload = actor.Passive(Passives.Overclock);
        if (overload > 0 && actor.Alive && Winner() is null && _rng.Chance(Math.Min(overload, 0.75)))
        {
            Emit(BattleEventKind.Action, $"{actor.Name}: prototip hız aşırttı, {chosen.Def.Name} tekrar ateşlendi!", actor.Id);
            UseAbility(actor, chosen.Def);
        }

        var jam = actor.Passive(Passives.Jam);
        if (jam > 0 && actor.Alive && Enemies(actor).FirstOrDefault() is { } front)
            ShiftGauge(actor, front, -jam, "sinyal bozma");

        if (actor.Passive(Passives.Overgrowth) > 0 && actor.Spores < MaxSpores && chosen.Def.Effects.Any(e => e.Kind is EffectKind.Heal or EffectKind.Shield))
        {
            actor.Spores++;
            Emit(BattleEventKind.Action, $"{actor.Name} spor bulutunu büyüttü (spor {actor.Spores})", actor.Id);
        }
    }

    private void UseAbility(CombatUnit actor, AbilityDef def)
    {
        foreach (var e in def.Effects)
        {
            if (!actor.Alive || Winner() is not null) break;
            ApplyEffect(actor, e, def.Name);
        }
    }

    /// <summary>Güç ve büyü gücü, Gen Örnekleyici'nin topladığı örneklerle büyür.</summary>
    private static double Stat(CombatUnit u, StatType st)
    {
        var v = u.Stats[st];
        if (st is StatType.Power or StatType.Spell && u.Samples > 0) v *= 1 + u.Passive(Passives.Adaptation) * u.Samples;
        return v;
    }

    private bool IsUseful(CombatUnit actor, AbilityDef def)
    {
        // Minyon sınırı doluysa çağırma yeteneğini harcama; can doluyken iyileştirme yapma.
        foreach (var e in def.Effects)
        {
            if (e.Kind == EffectKind.Summon && e.Summon is { } s && MinionsOf(actor) >= s.MaxAlive) return false;
            if (e.Kind == EffectKind.Heal && def.Effects.Count == 1 && Allies(actor).All(u => u.Hp >= u.MaxHp)) return false;
        }
        return true;
    }

    private void BasicAttack(CombatUnit actor)
    {
        var stat = actor.Stats[StatType.Spell] > actor.Stats[StatType.Power] && !actor.IsMinion ? StatType.Spell : StatType.Power;
        var target = Enemies(actor).FirstOrDefault();
        if (target is null) return;
        DealDamage(actor, target, Stat(actor, stat), stat == StatType.Spell ? DamageType.Magic : DamageType.Physical, true, "saldırı");
    }

    // ---------------------------------------------------------------- etkiler

    private void ApplyEffect(CombatUnit actor, EffectDef e, string abilityName, bool mimicked = false)
    {
        // Kopyalanan yetenek, kopyalayanın güçlü olduğu statla (güç ya da büyü) oynatılır.
        var scaleStat = mimicked && e.ScaleStat is StatType.Power or StatType.Spell
            ? (Stat(actor, StatType.Spell) > Stat(actor, StatType.Power) ? StatType.Spell : StatType.Power)
            : e.ScaleStat;
        // Kopya, asıl yetenekten zayıftır: kopyalanan etkiler %75 güçte.
        var amount = Stat(actor, scaleStat) * e.Scale * (mimicked ? MimicStrength : 1);
        var type = scaleStat == StatType.Spell ? DamageType.Magic : DamageType.Physical;

        // Stun kendi isabet şansını aşağıda kullanır; diğer etkilerde Chance < 1 "arıza" riskidir.
        if (e.Kind != EffectKind.Stun && e.Chance < 1 && !_rng.Chance(e.Chance))
        {
            Emit(BattleEventKind.Action, $"{actor.Name}: {abilityName} arıza yaptı!", actor.Id);
            return;
        }

        if (e.Kind == EffectKind.Summon)
        {
            Summon(actor, e.Summon ?? DefaultSummon, abilityName);
            return;
        }

        if (e.Kind == EffectKind.Mimic)
        {
            if (!mimicked) Mimic(actor);
            return;
        }

        var targets = ResolveTargets(actor, e.Target);
        var single = targets.Count == 1;
        if (e.Kind == EffectKind.Damage && e.Target == TargetRule.AllEnemies && actor.Spores > 0)
            amount *= 1 + actor.Passive(Passives.Overgrowth) * actor.Spores;
        foreach (var t in targets)
        {
            if (!t.Alive) continue;
            switch (e.Kind)
            {
                case EffectKind.Damage:
                    DealDamage(actor, t, amount, type, single, abilityName);
                    break;
                case EffectKind.Heal:
                    Heal(actor, t, amount, abilityName);
                    break;
                case EffectKind.Shield:
                    t.Shield += amount;
                    Emit(BattleEventKind.Shield, $"{t.Name} {amount:0} kalkan kazandı", actor, t, amount);
                    break;
                case EffectKind.Poison:
                    t.Poisons.Add(new PoisonState { PerTurn = amount, TurnsLeft = Math.Max(1, e.Duration), SourceId = actor.Id });
                    Emit(BattleEventKind.Poison, $"{t.Name} zehirlendi ({amount:0}/tur, {e.Duration} tur)", actor, t, amount);
                    break;
                case EffectKind.Bleed:
                {
                    var bleed = amount * (1 + actor.Passive(Passives.Cruelty));
                    t.Poisons.Add(new PoisonState { PerTurn = bleed, TurnsLeft = Math.Max(1, e.Duration), SourceId = actor.Id, IsBleed = true });
                    Emit(BattleEventKind.Poison, $"{t.Name} kanıyor ({bleed:0}/tur, {e.Duration} tur)", actor, t, bleed);
                    break;
                }
                case EffectKind.Expose:
                    t.Exposed = Math.Max(t.Exposed, Math.Clamp(e.Scale, 0, 0.8));
                    t.ExposedTurns = Math.Max(t.ExposedTurns, Math.Max(1, e.Duration));
                    Emit(BattleEventKind.Stun, $"{t.Name} zayıf noktası açığa çıktı: savunması %{t.Exposed * 100:0} düştü ({t.ExposedTurns} tur)", actor, t);
                    break;
                case EffectKind.Delay:
                    ShiftGauge(actor, t, -e.Scale, abilityName);
                    break;
                case EffectKind.Haste:
                    ShiftGauge(actor, t, e.Scale, abilityName);
                    break;
                case EffectKind.Stun:
                    if (_rng.Chance(e.Chance))
                    {
                        t.Stunned = true;
                        Emit(BattleEventKind.Stun, $"{t.Name} sersemledi!", actor, t);
                    }
                    break;
            }
        }
    }

    /// <summary>Gen Örnekleyici: rakip kahramanın genlerinden bir yeteneği kopyalayıp kendi statlarıyla kullanır.</summary>
    private void Mimic(CombatUnit actor)
    {
        var foe = _heroes[1 - actor.Team];
        var pool = foe.Abilities
            .Where(a => a.Def.Effects.All(e => e.Kind is not (EffectKind.Mimic or EffectKind.Summon)))
            .OrderBy(a => a.Def.Name, StringComparer.Ordinal).ToList();
        if (pool.Count == 0)
        {
            Emit(BattleEventKind.Action, $"{actor.Name} kopyalayacak bir gen bulamadı", actor.Id);
            BasicAttack(actor);
            return;
        }
        var copied = _rng.Pick(pool).Def;
        Emit(BattleEventKind.Action, $"{actor.Name}, {foe.Name} genlerinden {copied.Name} yeteneğini kopyaladı", actor.Id);
        foreach (var e in copied.Effects)
        {
            if (!actor.Alive || Winner() is not null) break;
            ApplyEffect(actor, e, $"taklit: {copied.Name}", mimicked: true);
        }
    }

    private void ShiftGauge(CombatUnit src, CombatUnit tgt, double fraction, string label)
    {
        var before = tgt.Gauge;
        tgt.Gauge = Math.Clamp(tgt.Gauge + fraction * CombatUnit.GaugeFull, 0, CombatUnit.GaugeFull);
        var delta = Math.Abs(tgt.Gauge - before) / CombatUnit.GaugeFull;
        if (delta <= 0) return;
        var text = fraction < 0 ? $"{tgt.Name} yavaşlatıldı (-%{delta * 100:0} gösterge)" : $"{tgt.Name} hızlandı (+%{delta * 100:0} gösterge)";
        Emit(BattleEventKind.Stun, $"{text} [{label}]", src, tgt);
    }

    private void DealDamage(CombatUnit src, CombatUnit tgt, double raw, DamageType type, bool canSplash, string label)
    {
        var enemyCount = Enemies(src).Count();
        var crowd = src.Passive(Passives.AntiCrowd);
        if (crowd > 0 && enemyCount > 1) raw *= 1 + crowd * (enemyCount - 1);
        var cruelty = src.Passive(Passives.Cruelty);
        if (cruelty > 0 && tgt.Poisons.Count > 0) raw *= 1 + cruelty;
        var targetLock = src.Passive(Passives.TargetLock);
        if (targetLock > 0 && !tgt.IsMinion) raw *= 1 + targetLock;

        var crit = _rng.Chance(src.Stats[StatType.Crit]);
        if (crit) raw *= CritMultiplier;

        var defense = tgt.Stats[type == DamageType.Physical ? StatType.Armor : StatType.Ward] * (1 - tgt.Exposed);
        var dmg = raw * 100.0 / (100.0 + Math.Max(0, defense));

        var absorbed = Math.Min(tgt.Shield, dmg);
        tgt.Shield -= absorbed;
        var hpLoss = dmg - absorbed;
        tgt.Hp -= hpLoss;

        var critText = crit ? " KRİTİK!" : "";
        var shieldText = absorbed > 0 ? $" ({absorbed:0} kalkan emdi)" : "";
        Emit(BattleEventKind.Damage, $"{src.Name} → {tgt.Name}: {dmg:0} {(type == DamageType.Magic ? "büyü" : "fiziksel")} hasar [{label}]{critText}{shieldText}", src, tgt, dmg);

        var lifesteal = src.Passive(Passives.Lifesteal);
        if (lifesteal > 0 && src.Alive && hpLoss > 0) Heal(src, src, hpLoss * lifesteal, "can çalma");

        var thorns = tgt.Passive(Passives.Thorns);
        if (thorns > 0 && type == DamageType.Physical && src.Alive && dmg > 0)
        {
            var reflect = dmg * thorns;
            src.Hp -= reflect;
            Emit(BattleEventKind.Damage, $"{tgt.Name} dikenleri {src.Name} için {reflect:0} hasar yansıttı", tgt, src, reflect);
            CheckDeath(src);
        }

        CheckDeath(tgt);

        var splash = src.Passive(Passives.Splash);
        if (canSplash && splash > 0 && src.Alive)
        {
            foreach (var other in Enemies(src).Where(u => u != tgt).ToList())
                DealDamage(src, other, raw / (crit ? CritMultiplier : 1) * splash, type, false, "sıçrama");
        }
    }

    private void Heal(CombatUnit src, CombatUnit tgt, double amount, string label)
    {
        var healed = Math.Min(amount, tgt.MaxHp - tgt.Hp);
        if (healed <= 0) return;
        tgt.Hp += healed;
        Emit(BattleEventKind.Heal, $"{tgt.Name} {healed:0} iyileşti [{label}]", src, tgt, healed);
    }

    private void Summon(CombatUnit master, SummonDef s, string label)
    {
        var bonus = 1 + master.Passive(Passives.MinionMaster);
        var spell = master.Stats[StatType.Spell];
        var room = s.MaxAlive - MinionsOf(master);
        for (var i = 0; i < Math.Min(s.Count, room); i++)
        {
            var stats = new StatBlock();
            stats[StatType.MaxHp] = Math.Max(1, spell * s.HpScale * bonus);
            stats[StatType.Power] = spell * s.PowerScale * bonus;
            stats[StatType.Armor] = master.Stats[StatType.Armor] * 0.3;
            stats[StatType.Ward] = master.Stats[StatType.Ward] * 0.3;
            stats[StatType.Speed] = s.Speed;
            stats[StatType.Crit] = 0.05;
            var m = new CombatUnit { Id = _nextId++, Name = $"{s.Name} #{_nextId}", Team = master.Team, Stats = stats, Master = master };
            m.Hp = m.MaxHp;
            // Minyonlar en öne geçer ve efendisini korur.
            _teams[master.Team].Insert(0, m);
            Emit(BattleEventKind.Summon, $"{master.Name} {m.Name} çağırdı [{label}]", master, m, m.MaxHp);
        }
    }

    private bool CheckDeath(CombatUnit u)
    {
        if (u.Alive) return false;
        if (u.Hp < 0) u.Hp = 0;
        if (u.Gauge < 0) u.Gauge = 0;
        Emit(BattleEventKind.Death, $"{u.Name} düştü!", null, u);
        OnDeath(u);
        if (!u.IsMinion)
        {
            foreach (var m in _teams[u.Team].Where(x => x.Master == u && x.Alive).ToList())
            {
                m.Hp = 0;
                Emit(BattleEventKind.Death, $"{m.Name} efendisiyle birlikte yok oldu", null, m);
            }
        }
        return true;
    }

    /// <summary>Ölüme tepki veren pasifler: Gen Örnekleyici örnek toplar, Hedef Kilidi imha ödülü alır.</summary>
    private void OnDeath(CombatUnit dead)
    {
        if (Winner() is not null) return;
        foreach (var h in _heroes)
        {
            if (h is null || h == dead || !h.Alive) continue;
            if (h.Passive(Passives.Adaptation) > 0 && h.Samples < MaxSamples)
            {
                h.Samples++;
                Emit(BattleEventKind.Action, $"{h.Name}, {dead.Name} için gen örneği aldı (örnek {h.Samples})", h.Id);
            }
            var targetLock = h.Passive(Passives.TargetLock);
            if (targetLock > 0 && dead.Team != h.Team)
            {
                var bounty = h.MaxHp * targetLock;
                h.Shield += bounty;
                Emit(BattleEventKind.Shield, $"{h.Name} hedef imha ödülü aldı: {bounty:0} kalkan", h, h, bounty);
            }
        }
    }

    // ---------------------------------------------------------------- hedefleme

    private IEnumerable<CombatUnit> Enemies(CombatUnit u) => _teams[1 - u.Team].Where(x => x.Alive);
    private IEnumerable<CombatUnit> Allies(CombatUnit u) => _teams[u.Team].Where(x => x.Alive);
    private int MinionsOf(CombatUnit u) => _teams[u.Team].Count(x => x.Master == u && x.Alive);

    private List<CombatUnit> ResolveTargets(CombatUnit actor, TargetRule rule)
    {
        var enemies = Enemies(actor).ToList();
        switch (rule)
        {
            case TargetRule.Self:
                return new() { actor };
            case TargetRule.LowestHpAlly:
                return Allies(actor).OrderBy(u => u.Hp / u.MaxHp).ThenBy(u => u.Id).Take(1).ToList();
            case TargetRule.AllEnemies:
                return enemies;
            case TargetRule.RandomEnemy:
                return enemies.Count == 0 ? new() : new() { _rng.Pick(enemies) };
            case TargetRule.LowestHpEnemy:
                return enemies.OrderBy(u => u.Hp).ThenBy(u => u.Id).Take(1).ToList();
            default:
                return enemies.Take(1).ToList();
        }
    }

    // ---------------------------------------------------------------- günlük

    private void Emit(BattleEventKind kind, string text, int? sourceId = null, string? comboId = null) =>
        _events.Add(new BattleEvent(_actions, kind, text, sourceId, ComboId: comboId));

    private void Emit(BattleEventKind kind, string text, CombatUnit? src, CombatUnit? tgt, double amount = 0) =>
        _events.Add(new BattleEvent(_actions, kind, text, src?.Id, tgt?.Id, amount, tgt?.Hp ?? 0, tgt?.MaxHp ?? 0));
}
