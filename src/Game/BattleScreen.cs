using ComboKnight.Core.Combat;
using ComboKnight.Core.Data;
using ComboKnight.Core.Generation;
using ComboKnight.Core.Model;
using ComboKnight.Game.Chat;
using Godot;

namespace ComboKnight.Game;

/// <summary>
/// Prototip ana ekranı. Arayüz kodla kurulur (sahne dosyası yalın kalsın diye).
/// Akış: karakter + rakip üret → SAVAŞ (simülasyon anında hesaplanır, günlük oynatılır) → ganimet → sonraki rakip.
/// </summary>
public partial class BattleScreen : Control
{
    private enum Phase { Ready, Playing, Finished }

    private static readonly (string Label, double Speed)[] Speeds = { ("1x", 1), ("2x", 2), ("4x", 4), ("Anında", 0) };
    private const double EventInterval = 0.12;

    private GameDatabase _db = null!;
    private ComboCodex _codex = new();
    private Progress _progress = new();
    private CharacterBuild _player = null!;
    private CharacterBuild _enemy = null!;

    private readonly OptionButton _playerArch = new();
    private readonly OptionButton _enemyArch = new();
    private readonly OptionButton _speed = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = new Vector2(110, 0) };
    private readonly Button _newPlayer = new() { Text = "Yeni Karakter" };
    private readonly Button _newEnemy = new() { Text = "Yeni Rakip" };
    private readonly Button _fight = new() { Text = "SAVAŞ!", CustomMinimumSize = new Vector2(160, 0) };
    private readonly Button _wipe = new() { Text = "Kaydı Sil" };
    private readonly Button _menu = new() { Text = "◀ Menü" };
    private readonly Button _askClaude = new() { Text = "Claude [F1]", TooltipText = "Claude ile sohbet. Savaştan sonra basarsan savaşı yorumlar." };
    private readonly Label _status = new();
    private readonly CharacterPanel _left = new();
    private readonly CharacterPanel _right = new();
    private readonly RichTextLabel _log = new();
    private readonly RichTextLabel _codexView = new();

    private Phase _phase = Phase.Ready;
    private BattleResult? _result;
    private int _eventIndex;
    private double _accum;
    private readonly Dictionary<int, int> _minionTeam = new();

    public override void _Ready()
    {
        GameSession.LoadFromDisk();
        GameSession.Screen = "Savaş ekranı";
        GameSession.ClearLog();
        _db = GameSession.EnsureDatabase();
        _codex = GameSession.Codex;
        _progress = GameSession.Progress;
        if (ChatOverlay.Instance is { } chat) chat.ShowFloatingButton = false;

        BuildUi();
        Log("[color=#f4d03f]Combo Knight prototipine hoş geldin![/color] Slotların üzerine gelerek parçaları incele. Kombolar gizli: yapında ilk kez oluştuklarında kodekse yazılır. Takılırsan F1 ile Claude'a sor.");

        _seed.Text = _progress.Seed.ToString();
        if (GameSession.Player is { } saved)
        {
            _player = saved;
        }
        else
        {
            var archIdx = Math.Max(0, _db.Archetypes.ToList().FindIndex(a => a.Id == GameSession.PendingArchetype));
            _playerArch.Select(archIdx);
            _player = NewPlayer(_db.Archetypes[archIdx], 1);
            GameSession.PendingArchetype = null;
            SavePlayer();
        }
        GenerateEnemy();
        RefreshAll();
        _ = DevArgs.Run(this, args =>
        {
            // --player=dusk_priest --enemy=memory_eater: arketipleri elle seçip savaşı kurar (ekran görüntüsü/denge için).
            var archs = _db.Archetypes.ToList();
            int ArchIndex(string key) => args.FirstOrDefault(a => a.StartsWith(key))?.Split('=', 2)[1] is { } id ? archs.FindIndex(a => a.Id == id) : -1;
            if (ArchIndex("--player=") is var pi and >= 0)
            {
                _playerArch.Select(pi);
                _player = NewPlayer(archs[pi], 10);
            }
            if (ArchIndex("--enemy=") is var ei and >= 0)
            {
                _enemyArch.Select(ei + 1);
                GenerateEnemy();
            }
            RefreshAll();
            if (args.Contains("--autofight"))
            {
                _speed.Select(Speeds.Length - 1);
                OnFightPressed();
            }
            if (args.Contains("--chat-demo")) ChatOverlay.Instance?.ShowDemo();
        });
    }

    public override void _ExitTree()
    {
        if (ChatOverlay.Instance is { } chat) chat.ShowFloatingButton = true;
    }

    // ------------------------------------------------------------------ UI kurulumu

    private void BuildUi()
    {
        var bg = new ColorRect { Color = new Color("#111118") };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", 12);
        AddChild(margin);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        margin.AddChild(root);

        // Üst çubuk
        var bar = new HBoxContainer { Theme = new Theme { DefaultFontSize = 15 } };
        bar.AddThemeConstantOverride("separation", 8);
        root.AddChild(bar);

        foreach (var a in _db.Archetypes) _playerArch.AddItem(a.Name);
        _enemyArch.AddItem("Rastgele");
        foreach (var a in _db.Archetypes) _enemyArch.AddItem(a.Name);
        foreach (var (label, _) in Speeds) _speed.AddItem(label);

        bar.AddChild(_menu);
        bar.AddChild(new VSeparator());
        bar.AddChild(new Label { Text = "Arketip:" });
        bar.AddChild(_playerArch);
        bar.AddChild(_newPlayer);
        bar.AddChild(new VSeparator());
        bar.AddChild(new Label { Text = "Rakip:" });
        bar.AddChild(_enemyArch);
        bar.AddChild(_newEnemy);
        bar.AddChild(new VSeparator());
        bar.AddChild(new Label { Text = "Seed:" });
        bar.AddChild(_seed);
        bar.AddChild(new Label { Text = "Hız:" });
        bar.AddChild(_speed);
        bar.AddChild(_fight);
        _status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _status.HorizontalAlignment = HorizontalAlignment.Right;
        bar.AddChild(_status);
        bar.AddChild(_askClaude);
        bar.AddChild(_wipe);
        _askClaude.FocusMode = FocusModeEnum.None;
        _askClaude.AddThemeStyleboxOverride("normal", UiStyle.Box(new Color("#1b2631"), new Color("#d4ac0d")));
        _askClaude.AddThemeStyleboxOverride("hover", UiStyle.Box(new Color("#212f3d"), new Color("#f4d03f")));

        _fight.AddThemeFontSizeOverride("font_size", 18);
        _fight.AddThemeStyleboxOverride("normal", UiStyle.Box(new Color("#7b241c"), new Color("#f4d03f")));
        _fight.AddThemeStyleboxOverride("hover", UiStyle.Box(new Color("#a93226"), new Color("#f4d03f")));

        // Orta alan: oyuncu | günlük + kodeks | rakip
        var mid = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        mid.AddThemeConstantOverride("separation", 10);
        root.AddChild(mid);

        mid.AddChild(_left);

        var tabs = new TabContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var (rtl, name) in new[] { (_log, "Savaş Günlüğü"), (_codexView, "Kodeks") })
        {
            rtl.Name = name;
            rtl.BbcodeEnabled = true;
            rtl.ScrollFollowing = rtl == _log;
            rtl.SelectionEnabled = true;
            rtl.AddThemeFontSizeOverride("normal_font_size", 13);
            tabs.AddChild(rtl);
        }
        mid.AddChild(tabs);

        mid.AddChild(_right);

        _newPlayer.Pressed += () =>
        {
            _player = NewPlayer(_db.Archetypes[_playerArch.Selected], _player.Level);
            Log($"Yeni karakter: {UiStyle.Esc(_player.Name)}");
            SavePlayer();
            RefreshAll();
        };
        _newEnemy.Pressed += () =>
        {
            NextSeed();
            GenerateEnemy();
            RefreshAll();
        };
        _fight.Pressed += OnFightPressed;
        _menu.Pressed += () => GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
        _askClaude.Pressed += () =>
        {
            if (_phase == Phase.Finished)
                ChatOverlay.Instance?.Ask("Son savaşı kısaca yorumla: neden bu sonuç çıktı ve yapımda neyi değiştirmeliyim?");
            else
                ChatOverlay.Instance?.Toggle();
        };
        _wipe.Pressed += () =>
        {
            GameSession.WipeSave();
            _codex = GameSession.Codex;
            _progress = GameSession.Progress;
            _seed.Text = "1";
            _player = NewPlayer(_db.Archetypes[_playerArch.Selected], 1);
            GenerateEnemy();
            _log.Clear();
            Log("Kayıt silindi. Kodeks sıfırlandı.");
            RefreshAll();
        };
    }

    // ------------------------------------------------------------------ akış

    private ulong CurrentSeed => ulong.TryParse(_seed.Text.Trim(), out var s) ? s : DeterministicRng.SeedFrom(_seed.Text);

    private void NextSeed()
    {
        _progress.Seed = CurrentSeed + 1;
        _seed.Text = _progress.Seed.ToString();
    }

    private CharacterBuild NewPlayer(ArchetypeDef arch, int level)
    {
        var rng = new DeterministicRng(CurrentSeed ^ 0x5EED_0F_A11CEUL);
        var b = EnemyGenerator.Generate(_db, arch, level, rng, "Kahraman");
        DiscoverPlayerCombos(b);
        return b;
    }

    private void GenerateEnemy()
    {
        var rng = new DeterministicRng(CurrentSeed);
        var idx = _enemyArch.Selected;
        var arch = idx <= 0 ? rng.Pick(_db.Archetypes) : _db.Archetypes[idx - 1];
        _enemy = EnemyGenerator.Generate(_db, arch, _player?.Level ?? 1, rng);
    }

    private void OnFightPressed()
    {
        if (_phase == Phase.Finished)
        {
            NextSeed();
            GenerateEnemy();
            _phase = Phase.Ready;
            _fight.Text = "SAVAŞ!";
            RefreshAll();
            return;
        }
        if (_phase != Phase.Ready) return;

        _progress.Seed = CurrentSeed;
        _result = BattleSimulator.Run(_db, _player, _enemy, CurrentSeed);
        _eventIndex = 0;
        _accum = 0;
        _minionTeam.Clear();
        _phase = Phase.Playing;
        SetControlsEnabled(false);
        RefreshPanels();
        Log($"\n[color=#f4d03f]━━━━━━━━ SAVAŞ (seed {CurrentSeed}) ━━━━━━━━[/color]");
    }

    public override void _Process(double delta)
    {
        if (_phase != Phase.Playing || _result is null) return;

        var speed = Speeds[Math.Max(0, _speed.Selected)].Speed;
        if (speed <= 0)
        {
            while (_eventIndex < _result.Events.Count) PlayEvent(_result.Events[_eventIndex++]);
        }
        else
        {
            _accum += delta * speed;
            while (_accum >= EventInterval && _eventIndex < _result.Events.Count)
            {
                _accum -= EventInterval;
                PlayEvent(_result.Events[_eventIndex++]);
            }
        }

        if (_eventIndex >= _result.Events.Count) FinishBattle();
    }

    private void PlayEvent(BattleEvent e)
    {
        // Kahraman kimlikleri: 0 = oyuncu, 1 = rakip (BattleSimulator oluşturma sırası).
        if (e.TargetId is 0 or 1 && e.MaxHp > 0)
            (e.TargetId == 0 ? _left : _right).SetHp(e.HpAfter, e.MaxHp);

        if (e.Kind == BattleEventKind.Summon && e.SourceId is { } master && e.TargetId is { } minion)
        {
            var team = _minionTeam.TryGetValue(master, out var t) ? t : master;
            _minionTeam[minion] = team;
            (team == 0 ? _left : _right).AddMinions(1);
        }
        if (e.Kind == BattleEventKind.Death && e.TargetId is { } dead && _minionTeam.TryGetValue(dead, out var deadTeam))
            (deadTeam == 0 ? _left : _right).AddMinions(-1);

        var text = UiStyle.Esc(e.Text);
        if (e.Kind == BattleEventKind.ComboReveal && e.ComboId is { } cid && e.SourceId == 1 && !_codex.IsKnown(cid))
            text = $"{UiStyle.Esc(_enemy.Name)}: ??? gizli kombo";

        var color = e.Kind switch
        {
            BattleEventKind.Damage => e.TargetId == 0 ? "#e59866" : "#f5f5f5",
            BattleEventKind.Heal => "#82e0aa",
            BattleEventKind.Shield => "#85c1e9",
            BattleEventKind.Poison => "#a9dfbf",
            BattleEventKind.Stun => "#f9e79f",
            BattleEventKind.Summon => "#d2b4de",
            BattleEventKind.Death => "#ec7063",
            BattleEventKind.ComboReveal => "#f4d03f",
            BattleEventKind.Action => "#aab7b8",
            _ => "#f4d03f",
        };
        Log($"[color={color}]{text}[/color]");
    }

    private void FinishBattle()
    {
        var r = _result!;
        _phase = Phase.Finished;
        _fight.Text = "Sonraki Rakip ▶";
        SetControlsEnabled(true);

        if (r.Winner == 0)
        {
            _progress.Wins++;
            Log("[color=#58d68d][b]ZAFER![/b][/color]");
            GrantLoot();
            if (_player.Level < 50)
            {
                _player.Level++;
                Log($"Seviye atladın: Sv {_player.Level}");
            }
        }
        else
        {
            _progress.Losses++;
            Log(r.Winner < 0 ? "[color=#f9e79f]Berabere.[/color]" : "[color=#ec7063][b]YENİLGİ.[/b][/color]");
        }

        SavePlayer();
        _status.Text = StatusText();
        RefreshCodex();

        // Ganimet/seviye değişikliğini göster ama savaş sonu can değerlerini koru.
        _left.Display(CharacterSheet.Compute(_player, _db), _db, _codex, revealAll: true);
        var last = r.Events.LastOrDefault(e => e.TargetId == 0 && e.MaxHp > 0);
        if (last is not null) _left.SetHp(last.HpAfter, last.MaxHp);
    }

    private void GrantLoot()
    {
        var rng = new DeterministicRng(CurrentSeed * 7919UL + 17UL);
        var loot = LootGenerator.Roll(_db, rng, _player.Level);
        var def = _db.Def(loot);
        var lootScore = CharacterSheet.PieceScore(def, loot);
        var rarity = RegionInfo.TurkishName(loot.Rarity);
        Log($"Ganimet: [color={UiStyle.Hex(UiStyle.RarityColor(loot.Rarity))}]{UiStyle.Esc(def.Name)} ({rarity}, Sv {loot.Level}, {UiStyle.ClassName(def.Class)})[/color]");

        // Prototip: envanter yok. En zayıf uyumlu parçadan güçlüyse otomatik kuşanılır.
        var weakest = SlotId.All()
            .Where(s => GameDatabase.CanEquip(def, s))
            .Select(s => (Slot: s, Piece: _player.Get(s)))
            .OrderBy(x => x.Piece is null ? -1 : CharacterSheet.PieceScore(_db.Def(x.Piece), x.Piece))
            .ThenBy(x => x.Slot.Region).ThenBy(x => x.Slot.Index)
            .First();
        var weakestScore = weakest.Piece is null ? -1 : CharacterSheet.PieceScore(_db.Def(weakest.Piece), weakest.Piece);

        if (lootScore > weakestScore)
        {
            var old = weakest.Piece is null ? "boş slot" : _db.Def(weakest.Piece).Name;
            _player.Set(weakest.Slot, loot);
            Log($"→ {RegionInfo.TurkishName(weakest.Slot.Region)} bölgesine kuşanıldı ({UiStyle.Esc(old)} yerine).");
            DiscoverPlayerCombos(_player);
        }
        else
        {
            Log("→ Mevcut parçalarından zayıf, eritildi.");
        }
    }

    private void DiscoverPlayerCombos(CharacterBuild build)
    {
        var sheet = CharacterSheet.Compute(build, _db);
        var fresh = _codex.Discover(sheet.Combos);
        foreach (var id in fresh)
        {
            var c = _db.Combos.First(x => x.Id == id);
            Log($"[color=#f4d03f][b]✦ YENİ KOMBO KEŞFEDİLDİ: {UiStyle.Esc(c.Name)}[/b][/color] — {UiStyle.Esc(c.Description)}");
        }
        if (fresh.Count > 0)
        {
            GodotStorage.Write(GodotStorage.CodexPath, _codex.ToJson());
            if (IsNodeReady()) RefreshCodex();
        }
    }

    // ------------------------------------------------------------------ görüntü

    private void SyncSession()
    {
        GameSession.Player = _player;
        GameSession.Enemy = _enemy;
        GameSession.Codex = _codex;
        GameSession.Progress = _progress;
    }

    private void RefreshAll()
    {
        SyncSession();
        RefreshPanels();
        RefreshCodex();
        _status.Text = StatusText();
    }

    private void RefreshPanels()
    {
        _left.Display(CharacterSheet.Compute(_player, _db), _db, _codex, revealAll: true);
        _right.Display(CharacterSheet.Compute(_enemy, _db), _db, _codex, revealAll: false);
    }

    private void RefreshCodex()
    {
        _codexView.Clear();
        var known = _db.Combos.Count(c => _codex.IsKnown(c.Id));
        _codexView.AppendText($"[b]Kombo Kodeksi[/b]  ({known}/{_db.Combos.Count} keşfedildi)\n\n");
        foreach (var c in _db.Combos)
        {
            _codexView.AppendText(_codex.IsKnown(c.Id)
                ? $"[color=#f4d03f]★ {UiStyle.Esc(c.Name)}[/color]\n   {UiStyle.Esc(c.Description)}\n\n"
                : $"[color=#777777]??? — İpucu: {UiStyle.Esc(c.Hint)}[/color]\n\n");
        }
    }

    private string StatusText() => $"Sv {_player.Level} · {_progress.Wins}G / {_progress.Losses}M";

    private void SetControlsEnabled(bool on)
    {
        foreach (var b in new BaseButton[] { _newPlayer, _newEnemy, _fight, _wipe, _menu, _playerArch, _enemyArch }) b.Disabled = !on;
        _seed.Editable = on;
    }

    private void SavePlayer()
    {
        SyncSession();
        GodotStorage.Write(GodotStorage.PlayerPath, _player.ToJson());
        GodotStorage.Write(GodotStorage.ProgressPath, _progress.ToJson());
    }

    private void Log(string bbcode)
    {
        _log.AppendText(bbcode + "\n");
        GameSession.AddLog(bbcode);
    }
}
