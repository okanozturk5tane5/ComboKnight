using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Godot;

namespace ComboKnight.Game.Chat;

/// <summary>
/// Her sahnenin üstünde duran Claude sohbet paneli (autoload). F1 ile açılır/kapanır.
/// Yanıtlar akış hâlinde gelir; metin parçaları kuyruğa alınıp ana iş parçacığında ekrana basılır.
/// </summary>
public partial class ChatOverlay : CanvasLayer
{
    public static ChatOverlay? Instance { get; private set; }

    private enum Who { Player, Claude, Note }
    private sealed class Entry(Who who, string text)
    {
        public Who Who { get; } = who;
        public StringBuilder Text { get; } = new(text);
    }

    private const float PanelWidth = 470;

    private readonly ClaudeChatService _service = new();
    private readonly List<Entry> _entries = new();
    private readonly ConcurrentQueue<string> _incoming = new();

    private readonly PanelContainer _panel = new();
    private readonly Button _toggle = new() { Text = "Claude ile Konuş  [F1]" };
    private readonly RichTextLabel _transcript = new();
    private readonly LineEdit _input = new() { PlaceholderText = "Claude'a bir şey sor... (Enter)" };
    private readonly Button _send = new() { Text = "Gönder" };
    private readonly Button _clear = new() { Text = "Temizle" };
    private readonly Button _close = new() { Text = "X" };
    private readonly CheckBox _shareState = new() { Text = "Oyun durumunu paylaş" };
    private readonly Label _status = new();

    private Entry? _streaming;
    private bool _dirty;
    private double _dotTimer;

    private bool _showFloating = true;

    public bool IsOpen => _panel.Visible;

    /// <summary>Sağ alttaki "Claude ile Konuş" düğmesi. Kendi düğmesi olan ekranlar kapatır.</summary>
    public bool ShowFloatingButton
    {
        get => _showFloating;
        set
        {
            _showFloating = value;
            _toggle.Visible = value && !IsOpen;
        }
    }

    public override void _Ready()
    {
        Instance = this;
        Layer = 100;
        BuildUi();
        var settings = ChatSettings.Load();
        _shareState.ButtonPressed = settings.ShareGameState;
        AddNote(settings.EffectiveApiKey is null
            ? "Merhaba! Benimle konuşmak için önce Ana Menü → Ayarlar'dan Anthropic API anahtarını gir."
            : "Merhaba! Karakterin, rakibin, kombolar ya da başka bir şey hakkında sorabilirsin.");
        SetOpen(false);
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        _service.Cancel();
    }

    // ------------------------------------------------------------------ UI

    private void BuildUi()
    {
        _toggle.AnchorLeft = _toggle.AnchorRight = 1;
        _toggle.AnchorTop = _toggle.AnchorBottom = 1;
        _toggle.OffsetLeft = -230;
        _toggle.OffsetTop = -52;
        _toggle.OffsetRight = -14;
        _toggle.OffsetBottom = -14;
        _toggle.FocusMode = Control.FocusModeEnum.None;
        Style(_toggle, new Color("#1b2631"), new Color("#d4ac0d"));
        _toggle.Pressed += Toggle;
        AddChild(_toggle);

        _panel.AnchorLeft = _panel.AnchorRight = 1;
        _panel.AnchorBottom = 1;
        _panel.OffsetLeft = -PanelWidth - 14;
        _panel.OffsetRight = -14;
        _panel.OffsetTop = 14;
        _panel.OffsetBottom = -14;
        var bg = UiStyle.Box(new Color(0.06f, 0.06f, 0.09f, 0.96f), new Color("#d4ac0d"), 2, 8);
        bg.SetContentMarginAll(10);
        bg.ShadowColor = new Color(0, 0, 0, 0.6f);
        bg.ShadowSize = 12;
        _panel.AddThemeStyleboxOverride("panel", bg);
        AddChild(_panel);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(col);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 6);
        col.AddChild(header);
        var title = new Label { Text = "✦ Claude", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 22);
        title.AddThemeColorOverride("font_color", new Color("#f4d03f"));
        header.AddChild(title);
        header.AddChild(_clear);
        header.AddChild(_close);
        foreach (var b in new[] { _clear, _close })
        {
            b.FocusMode = Control.FocusModeEnum.None;
            Style(b, new Color("#212f3d"), new Color("#566573"));
        }

        var sub = new Label { Text = "Oyun içi yol arkadaşın. Taktik, kombolar ya da sohbet." };
        sub.AddThemeColorOverride("font_color", new Color("#99a3a4"));
        sub.AddThemeFontSizeOverride("font_size", 13);
        col.AddChild(sub);
        col.AddChild(new HSeparator());

        _transcript.BbcodeEnabled = true;
        _transcript.ScrollFollowing = true;
        _transcript.SelectionEnabled = true;
        _transcript.ContextMenuEnabled = true;
        _transcript.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _transcript.AddThemeFontSizeOverride("normal_font_size", 15);
        _transcript.AddThemeFontSizeOverride("bold_font_size", 15);
        _transcript.AddThemeConstantOverride("paragraph_separation", 6);
        col.AddChild(_transcript);

        _status.AddThemeColorOverride("font_color", new Color("#85c1e9"));
        _status.AddThemeFontSizeOverride("font_size", 13);
        col.AddChild(_status);

        var inputRow = new HBoxContainer();
        inputRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(inputRow);
        _input.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _input.CustomMinimumSize = new Vector2(0, 38);
        _input.AddThemeFontSizeOverride("font_size", 15);
        inputRow.AddChild(_input);
        _send.CustomMinimumSize = new Vector2(90, 38);
        Style(_send, new Color("#7b241c"), new Color("#f4d03f"));
        inputRow.AddChild(_send);

        _shareState.AddThemeFontSizeOverride("font_size", 13);
        _shareState.FocusMode = Control.FocusModeEnum.None;
        _shareState.TooltipText = "Açıkken karakterin, rakibin, kodeksin ve son savaş günlüğü her mesajla Claude'a gönderilir.\nKeşfetmediğin kombolar gönderilmez.";
        col.AddChild(_shareState);

        _input.TextSubmitted += _ => Submit();
        _send.Pressed += () =>
        {
            if (_service.Busy) _service.Cancel();
            else Submit();
        };
        _close.Pressed += () => SetOpen(false);
        _clear.Pressed += () =>
        {
            _service.Reset();
            _entries.Clear();
            _streaming = null;
            AddNote("Sohbet temizlendi. Claude önceki konuşmayı artık hatırlamıyor.");
        };
        _shareState.Toggled += on =>
        {
            var s = ChatSettings.Load();
            s.ShareGameState = on;
            s.Save();
        };
    }

    private static void Style(Button b, Color bg, Color border)
    {
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(bg, border, 2, 6));
        b.AddThemeStyleboxOverride("hover", UiStyle.Box(bg.Lightened(0.15f), border.Lightened(0.2f), 2, 6));
        b.AddThemeStyleboxOverride("pressed", UiStyle.Box(bg.Darkened(0.2f), border, 2, 6));
    }

    // ------------------------------------------------------------------ açık/kapalı

    public void Toggle() => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        _panel.Visible = open;
        _toggle.Visible = !open && _showFloating;
        if (open)
        {
            _dirty = true;
            _input.CallDeferred(Control.MethodName.GrabFocus);
        }
        else
        {
            _input.ReleaseFocus();
        }
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.F1)
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.Escape && IsOpen)
        {
            SetOpen(false);
            GetViewport().SetInputAsHandled();
        }
    }

    // ------------------------------------------------------------------ sohbet

    /// <summary>Paneli açıp bir mesaj gönderir (ör. menüden hazır soru).</summary>
    public void Ask(string text)
    {
        SetOpen(true);
        _input.Text = text;
        Submit();
    }

    private async void Submit()
    {
        var text = _input.Text.Trim();
        if (text.Length == 0 || _service.Busy) return;
        _input.Text = "";

        _entries.Add(new Entry(Who.Player, text));
        _streaming = new Entry(Who.Claude, "");
        _entries.Add(_streaming);
        _dirty = true;
        SetBusy(true);

        var settings = ChatSettings.Load();
        var state = _shareState.ButtonPressed ? SafeDescribe() : null;
        var error = await _service.SendAsync(text, state, settings, chunk => _incoming.Enqueue(chunk));

        DrainIncoming();
        if (_streaming is { } s && s.Text.Length == 0) _entries.Remove(s);
        _streaming = null;
        if (error is not null) AddNote(error);
        SetBusy(false);
        _dirty = true;
        if (IsOpen) _input.GrabFocus();
    }

    private static string? SafeDescribe()
    {
        try { return GameSession.DescribeForChat(); }
        catch (Exception ex)
        {
            GD.PushWarning($"Oyun durumu hazırlanamadı: {ex.Message}");
            return null;
        }
    }

    private void SetBusy(bool busy)
    {
        _send.Text = busy ? "Durdur" : "Gönder";
        _status.Text = busy ? "Claude yazıyor" : "";
        _clear.Disabled = busy;
    }

    private void AddNote(string text)
    {
        _entries.Add(new Entry(Who.Note, text));
        _dirty = true;
    }

    private void DrainIncoming()
    {
        while (_incoming.TryDequeue(out var chunk))
        {
            _streaming?.Text.Append(chunk);
            _dirty = true;
        }
    }

    public override void _Process(double delta)
    {
        DrainIncoming();
        if (_service.Busy)
        {
            _dotTimer += delta;
            _status.Text = "Claude yazıyor" + new string('.', 1 + (int)(_dotTimer * 3) % 3);
        }
        if (_dirty && IsOpen) Render();
    }

    private void Render()
    {
        _dirty = false;
        var sb = new StringBuilder();
        foreach (var e in _entries)
        {
            switch (e.Who)
            {
                case Who.Player:
                    sb.Append("[color=#f5b041][b]Sen[/b][/color]\n");
                    sb.Append("[color=#fdebd0]").Append(UiStyle.Esc(e.Text.ToString())).Append("[/color]\n\n");
                    break;
                case Who.Claude:
                    sb.Append("[color=#f4d03f][b]Claude[/b][/color]\n");
                    sb.Append(e.Text.Length == 0 ? "[color=#777777]...[/color]" : Markdown(e.Text.ToString()));
                    sb.Append("\n\n");
                    break;
                default:
                    sb.Append("[color=#85929e][i]").Append(UiStyle.Esc(e.Text.ToString())).Append("[/i][/color]\n\n");
                    break;
            }
        }
        _transcript.Text = sb.ToString();
    }

    /// <summary>Claude'un yazdığı basit Markdown'ı (kalın, italik, kod, madde) BBCode'a çevirir.</summary>
    public static string Markdown(string md)
    {
        var s = UiStyle.Esc(md);
        s = Bold().Replace(s, "[b]$1[/b]");
        s = Italic().Replace(s, "[i]$1[/i]");
        s = Code().Replace(s, "[code]$1[/code]");
        s = Heading().Replace(s, "[b]$1[/b]");
        s = Bullet().Replace(s, "$1• ");
        return s;
    }

    [GeneratedRegex(@"\*\*(.+?)\*\*")] private static partial Regex Bold();
    [GeneratedRegex(@"(?<![\*\w])\*(?!\s)(.+?)(?<!\s)\*(?!\*)")] private static partial Regex Italic();
    [GeneratedRegex(@"`([^`\n]+)`")] private static partial Regex Code();
    [GeneratedRegex(@"(?m)^#{1,6}\s+(.+)$")] private static partial Regex Heading();
    [GeneratedRegex(@"(?m)^(\s*)[-*]\s+")] private static partial Regex Bullet();

    // ------------------------------------------------------------------ geliştirici

    /// <summary>Ekran görüntüsü için API çağırmadan örnek bir konuşma gösterir (--chat-demo).</summary>
    public void ShowDemo()
    {
        _entries.Clear();
        _entries.Add(new Entry(Who.Player, "Bu rakibe karşı neden sürekli kaybediyorum?"));
        _entries.Add(new Entry(Who.Claude,
            "Rakibinde **3 ZEKA parçalı bir bölge** var, yani büyü hasarı yüksek. Senin *Büyü Direncin* düşük kalıyor.\n" +
            "- Gövdedeki sıradan GÜÇ parçasını büyü direnci veren bir parçayla değiştirmeyi dene.\n" +
            "- Bacaklarda simetri kurarsan gizli bir şeyler olabilir, ipucu: kodekse bak."));
        _entries.Add(new Entry(Who.Player, "Hangi kombomu güçlendirmeliyim?"));
        _streaming = null;
        SetOpen(true);
        _status.Text = "Claude yazıyor..";
        _dirty = true;
    }
}
