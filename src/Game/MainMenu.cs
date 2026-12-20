using ComboKnight.Core.Model;
using ComboKnight.Game.Chat;
using Godot;

namespace ComboKnight.Game;

/// <summary>Ana menü: devam / yeni oyun (arketip seçimi), kodeks, ayarlar (Claude API), Claude sohbeti, çıkış.</summary>
public partial class MainMenu : Control
{
    public const string BattleScene = "res://scenes/Battle.tscn";
    public const string Version = "v0.2 prototip";

    private readonly VBoxContainer _buttons = new();
    private readonly Button _continue = MenuButton("Devam Et");
    private readonly Button _newGame = MenuButton("Yeni Oyun");
    private readonly Button _codex = MenuButton("Kodeks");
    private readonly Button _chat = MenuButton("Claude ile Konuş");
    private readonly Button _settings = MenuButton("Ayarlar");
    private readonly Button _quit = MenuButton("Çıkış");
    private readonly RichTextLabel _heroCard = new();
    private VBoxContainer _center = null!;

    public override void _Ready()
    {
        GameSession.LoadFromDisk();
        GameSession.Screen = "Ana Menü";
        GameSession.Enemy = null;

        BuildUi();
        RefreshHeroCard();
        _continue.Disabled = GameSession.Player is null;
        (_continue.Disabled ? _newGame : _continue).CallDeferred(Control.MethodName.GrabFocus);
        PlayIntro();
        _ = DevArgs.Run(this, args =>
        {
            if (args.Contains("--settings")) OpenSettings();
            if (args.Contains("--new-game")) OpenNewGame();
            if (args.Contains("--chat-demo")) ChatOverlay.Instance?.ShowDemo();
        });
    }

    // ------------------------------------------------------------------ kurulum

    private void BuildUi()
    {
        var backdrop = new MenuBackdrop();
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        _center = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _center.AddThemeConstantOverride("separation", 6);
        AddChild(_center);

        var emblemRow = new CenterContainer();
        emblemRow.AddChild(new KnightEmblem());
        _center.AddChild(emblemRow);

        var title = new Label { Text = "COMBO KNIGHT", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 86);
        title.AddThemeColorOverride("font_color", new Color("#f4d03f"));
        title.AddThemeColorOverride("font_outline_color", new Color("#3b1d0a"));
        title.AddThemeConstantOverride("outline_size", 14);
        title.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.8f));
        title.AddThemeConstantOverride("shadow_offset_y", 6);
        _center.AddChild(title);

        var tagline = new Label { Text = "Zırhını kur  ·  Kombolarını keşfet  ·  Zindanda hayatta kal", HorizontalAlignment = HorizontalAlignment.Center };
        tagline.AddThemeFontSizeOverride("font_size", 20);
        tagline.AddThemeColorOverride("font_color", new Color("#d5c4a1"));
        _center.AddChild(tagline);

        _center.AddChild(new Control { CustomMinimumSize = new Vector2(0, 26) });

        var buttonsRow = new CenterContainer();
        _buttons.AddThemeConstantOverride("separation", 8);
        foreach (var b in new[] { _continue, _newGame, _codex, _chat, _settings, _quit }) _buttons.AddChild(b);
        buttonsRow.AddChild(_buttons);
        _center.AddChild(buttonsRow);

        // Sol alt: kayıtlı kahraman kartı.
        var card = new PanelContainer();
        card.AnchorTop = card.AnchorBottom = 1;
        card.OffsetLeft = 24;
        card.OffsetTop = -24;
        card.OffsetRight = 380;
        card.OffsetBottom = -24;
        card.GrowVertical = GrowDirection.Begin;
        var cardBox = UiStyle.Box(new Color(0.05f, 0.05f, 0.08f, 0.85f), new Color(0.83f, 0.67f, 0.05f, 0.5f), 1, 8);
        cardBox.SetContentMarginAll(14);
        card.AddThemeStyleboxOverride("panel", cardBox);
        _heroCard.BbcodeEnabled = true;
        _heroCard.FitContent = true;
        _heroCard.ScrollActive = false;
        _heroCard.AddThemeFontSizeOverride("normal_font_size", 15);
        _heroCard.AddThemeFontSizeOverride("bold_font_size", 17);
        _heroCard.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(_heroCard);
        AddChild(card);

        // Alt orta: sürüm ve kısayollar.
        var footer = new Label
        {
            Text = $"{Version}   ·   F1: Claude sohbeti   ·   Enter: seç   ·   Esc: kapat",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        footer.AnchorLeft = 0.3f;
        footer.AnchorRight = 0.7f;
        footer.AnchorTop = footer.AnchorBottom = 1;
        footer.OffsetTop = -36;
        footer.OffsetBottom = -12;
        footer.AddThemeColorOverride("font_color", new Color("#7f8c8d"));
        footer.AddThemeFontSizeOverride("font_size", 13);
        AddChild(footer);

        _continue.Pressed += () => GetTree().ChangeSceneToFile(BattleScene);
        _newGame.Pressed += OpenNewGame;
        _codex.Pressed += OpenCodex;
        _chat.Pressed += () => ChatOverlay.Instance?.SetOpen(true);
        _settings.Pressed += OpenSettings;
        _quit.Pressed += () => GetTree().Quit();
    }

    private static Button MenuButton(string text)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(340, 50), Alignment = HorizontalAlignment.Center };
        b.AddThemeFontSizeOverride("font_size", 22);
        b.AddThemeColorOverride("font_color", new Color("#e5d9c3"));
        b.AddThemeColorOverride("font_hover_color", new Color("#f4d03f"));
        b.AddThemeColorOverride("font_focus_color", new Color("#f4d03f"));
        b.AddThemeColorOverride("font_disabled_color", new Color("#5d5d5d"));

        StyleBoxFlat Make(Color bg, Color border, int left)
        {
            var s = UiStyle.Box(bg, border, 1, 6);
            s.BorderWidthLeft = left;
            s.BorderWidthRight = left;
            return s;
        }
        b.AddThemeStyleboxOverride("normal", Make(new Color(0.08f, 0.06f, 0.06f, 0.75f), new Color(0.5f, 0.38f, 0.1f, 0.5f), 1));
        b.AddThemeStyleboxOverride("hover", Make(new Color(0.25f, 0.09f, 0.06f, 0.9f), new Color("#f4d03f"), 5));
        b.AddThemeStyleboxOverride("focus", Make(new Color(0, 0, 0, 0), new Color("#f4d03f"), 5));
        b.AddThemeStyleboxOverride("pressed", Make(new Color(0.4f, 0.12f, 0.08f, 0.95f), new Color("#f4d03f"), 5));
        b.AddThemeStyleboxOverride("disabled", Make(new Color(0.05f, 0.05f, 0.05f, 0.6f), new Color(0.3f, 0.3f, 0.3f, 0.4f), 1));
        return b;
    }

    private void PlayIntro()
    {
        _center.Modulate = new Color(1, 1, 1, 0);
        var tw = CreateTween();
        tw.TweenProperty(_center, "modulate:a", 1.0, 0.8).SetTrans(Tween.TransitionType.Sine);
        var i = 0;
        foreach (var b in _buttons.GetChildren().OfType<Button>())
        {
            b.Modulate = new Color(1, 1, 1, 0);
            var bt = CreateTween();
            bt.TweenInterval(0.35 + 0.07 * i++);
            bt.TweenProperty(b, "modulate:a", 1.0, 0.35);
        }
    }

    private void RefreshHeroCard()
    {
        var p = GameSession.Player;
        if (p is null)
        {
            _heroCard.Text = "[color=#f4d03f][b]Kahraman yok[/b][/color]\n[color=#aab7b8]Yeni Oyun ile bir arketip seç ve zindana in.[/color]";
            return;
        }
        var db = GameSession.EnsureDatabase();
        var sheet = CharacterSheet.Compute(p, db);
        var arch = p.ArchetypeId is { } id ? db.Archetypes.FirstOrDefault(a => a.Id == id)?.Name ?? "?" : "?";
        var known = db.Combos.Count(c => GameSession.Codex.IsKnown(c.Id));
        var pr = GameSession.Progress;
        _heroCard.Text =
            $"[color=#f4d03f][b]{UiStyle.Esc(p.Name)}[/b][/color]  [color=#aab7b8]Sv {p.Level} · {UiStyle.Esc(arch)}[/color]\n" +
            $"Can {sheet.Stats[StatType.MaxHp]:0}  ·  Güç {sheet.Stats[StatType.Power]:0}  ·  Büyü {sheet.Stats[StatType.Spell]:0}\n" +
            $"[color=#58d68d]{pr.Wins} galibiyet[/color]  /  [color=#ec7063]{pr.Losses} mağlubiyet[/color]\n" +
            $"Kodeks: [color=#f4d03f]{known}/{db.Combos.Count}[/color] kombo keşfedildi";
    }

    // ------------------------------------------------------------------ pencereler

    private void OpenNewGame()
    {
        var db = GameSession.EnsureDatabase();
        var dlg = Dialog("Yeni Oyun", "Başla");
        var body = (VBoxContainer)dlg.GetChild(0, false);

        body.AddChild(new Label { Text = "Başlangıç arketipini seç:" });
        var arch = new OptionButton();
        foreach (var a in db.Archetypes) arch.AddItem(a.Name);
        body.AddChild(arch);
        if (GameSession.HasSave)
        {
            var warn = new Label { Text = "Dikkat: mevcut kahramanın, ilerlemen ve kodeksin silinecek.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
            warn.AddThemeColorOverride("font_color", new Color("#ec7063"));
            body.AddChild(warn);
        }

        dlg.Confirmed += () =>
        {
            GameSession.WipeSave();
            GameSession.PendingArchetype = db.Archetypes[Math.Max(0, arch.Selected)].Id;
            GetTree().ChangeSceneToFile(BattleScene);
        };
        dlg.PopupCentered(new Vector2I(460, 0));
    }

    private void OpenCodex()
    {
        var db = GameSession.EnsureDatabase();
        var dlg = Dialog("Kombo Kodeksi", "Kapat");
        var body = (VBoxContainer)dlg.GetChild(0, false);
        var known = db.Combos.Count(c => GameSession.Codex.IsKnown(c.Id));
        var text = new RichTextLabel { BbcodeEnabled = true, CustomMinimumSize = new Vector2(560, 380) };
        text.AppendText($"[b]{known}/{db.Combos.Count} kombo keşfedildi[/b]\n\n");
        foreach (var c in db.Combos)
        {
            text.AppendText(GameSession.Codex.IsKnown(c.Id)
                ? $"[color=#f4d03f]★ {UiStyle.Esc(c.Name)}[/color]\n   {UiStyle.Esc(c.Description)}\n\n"
                : $"[color=#777777]??? — İpucu: {UiStyle.Esc(c.Hint)}[/color]\n\n");
        }
        body.AddChild(text);
        dlg.PopupCentered();
    }

    private void OpenSettings()
    {
        var s = ChatSettings.Load();
        var dlg = Dialog("Ayarlar", "Kaydet");
        var body = (VBoxContainer)dlg.GetChild(0, false);

        var header = new Label { Text = "Claude sohbeti" };
        header.AddThemeColorOverride("font_color", new Color("#f4d03f"));
        header.AddThemeFontSizeOverride("font_size", 18);
        body.AddChild(header);

        body.AddChild(new Label { Text = "Anthropic API anahtarı:" });
        var key = new LineEdit { Text = s.ApiKey, Secret = true, PlaceholderText = "sk-ant-...", CustomMinimumSize = new Vector2(440, 0) };
        body.AddChild(key);
        var show = new CheckBox { Text = "Anahtarı göster" };
        show.Toggled += on => key.Secret = !on;
        body.AddChild(show);

        var hint = new Label
        {
            Text = (ChatSettings.EnvApiKey is not null ? "Boş bırakırsan ANTHROPIC_API_KEY ortam değişkeni kullanılır (şu an tanımlı).\n" : "") +
                   "Anahtar platform.claude.com → API Keys sayfasından alınır ve yalnızca bu bilgisayarda düz metin olarak saklanır.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(440, 0),
        };
        hint.AddThemeColorOverride("font_color", new Color("#99a3a4"));
        hint.AddThemeFontSizeOverride("font_size", 13);
        body.AddChild(hint);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        body.AddChild(grid);
        grid.AddChild(new Label { Text = "Model:" });
        var model = new LineEdit { Text = s.Model, PlaceholderText = ChatSettings.DefaultModel, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddChild(model);
        grid.AddChild(new Label { Text = "Düşünme derinliği:" });
        var effort = new OptionButton();
        foreach (var (label, value) in new[] { ("Hızlı (low)", "low"), ("Dengeli (medium)", "medium"), ("Derin (high)", "high") }) effort.AddItem(label);
        effort.Select(Math.Max(0, Array.IndexOf(ChatSettings.EffortLevels, s.Effort)));
        grid.AddChild(effort);

        var share = new CheckBox { Text = "Oyun durumunu Claude ile paylaş (keşfedilmemiş kombolar gönderilmez)", ButtonPressed = s.ShareGameState };
        body.AddChild(share);

        dlg.Confirmed += () =>
        {
            s.ApiKey = key.Text.Trim();
            s.Model = string.IsNullOrWhiteSpace(model.Text) ? ChatSettings.DefaultModel : model.Text.Trim();
            s.Effort = ChatSettings.EffortLevels[Math.Max(0, effort.Selected)];
            s.ShareGameState = share.ButtonPressed;
            s.Save();
        };
        dlg.PopupCentered(new Vector2I(500, 0));
    }

    private AcceptDialog Dialog(string title, string ok)
    {
        var dlg = new AcceptDialog { Title = title, OkButtonText = ok, Exclusive = true };
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 8);
        dlg.AddChild(body);
        if (ok != "Kapat") dlg.AddCancelButton("Vazgeç");
        dlg.CloseRequested += dlg.QueueFree;
        dlg.Confirmed += dlg.QueueFree;
        dlg.Canceled += dlg.QueueFree;
        AddChild(dlg);
        return dlg;
    }
}
