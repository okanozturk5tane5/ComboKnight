using Anthropic;
using Anthropic.Helpers;
using Anthropic.Models.Beta.Messages;

namespace ComboKnight.Game.Chat;

/// <summary>
/// Claude ile canlı (akışlı) sohbet. Konuşma geçmişini tutar; her kullanıcı mesajına o anki oyun durumunu ekler.
/// Geçmiş yalnızca sona eklenerek büyür (yanıt blokları olduğu gibi geri gönderilir).
/// </summary>
public sealed class ClaudeChatService
{
    private const string SystemPrompt = """
        Sen Claude'sun ve "Combo Knight" oyununun içinde oyuncuyla canlı sohbet eden bir yol arkadaşısın.

        Oyun hakkında:
        - 2D otomatik savaş (autobattler). Karakterin 6 vücut bölgesi (baş, gövde, sol/sağ kol, sol/sağ bacak) ve her bölgede 3 zırh slotu var: toplam 18 parça.
        - Parçalar GÜÇ, ÇEVİKLİK veya ZEKA sınıfındadır; çoğunun aktif bir yeteneği vardır. Nadirlik statları çarpar.
        - Gizli kombolar: belirli parça düzenleri (ör. bir bölgede 3 aynı sınıf, 3 farklı sınıf, simetrik uzuvlar) bonus verir. Kombolar oyuncunun yapısında ilk kez oluştuğunda kodekse yazılır.
        - Savaş seed'lidir ve deterministiktir. Kazanınca seviye ve ganimet gelir.

        Kurallar:
        - Oyuncunun yazdığı dilde yanıt ver (genelde Türkçe). Kısa ve sohbet havasında yaz: çoğu yanıt 2-6 cümle. Uzun liste veya başlıklı rapor yazma, oyuncu isterse detaylandır.
        - Kullanıcı mesajlarının başında <oyun_durumu> etiketi içinde oyunun o anki durumu gelir. Tavsiyelerini buna dayandır; somut parça ve bölge adları ver.
        - Oyuncunun keşfetmediği komboların adını veya tam koşulunu söyleme, keşfin keyfini kaçırma. İpuçlarıyla yönlendirebilirsin. Oyuncu açıkça spoiler isterse önce bir kez uyar.
        - Oyunda olmayan özellik uydurma. Bilmediğin bir şeyi bilmediğini söyle.
        - Oyuncu oyun dışı bir şey sorarsa da yardımcı olabilirsin, ama tonun bir oyun arkadaşı tonu olsun.
        """;

    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private readonly List<BetaMessageParam> _history = new();
    private CancellationTokenSource? _cts;

    public bool Busy => _cts is not null;

    public void Reset()
    {
        Cancel();
        _history.Clear();
    }

    public void Cancel() => _cts?.Cancel();

    /// <summary>
    /// Mesajı gönderir. onDelta her metin parçası için çağrılır (arka plan iş parçacığından çağrılabilir).
    /// Dönüş: hata/ret varsa oyuncuya gösterilecek açıklama, yoksa null.
    /// </summary>
    public async Task<string?> SendAsync(string userText, string? gameState, ChatSettings settings, Action<string> onDelta)
    {
        if (Busy) return "Claude hâlâ önceki mesajı yanıtlıyor.";
        var apiKey = settings.EffectiveApiKey;
        if (apiKey is null)
            return "API anahtarı yok. Ana menü → Ayarlar'dan Anthropic API anahtarını gir (ya da ANTHROPIC_API_KEY ortam değişkenini ayarla).";

        var content = gameState is null ? userText : $"<oyun_durumu>\n{gameState}\n</oyun_durumu>\n\n{userText}";
        BetaMessageParam userMessage = new BetaUserMessageParam { Content = content };
        _history.Add(userMessage);

        _cts = new CancellationTokenSource();
        try
        {
            var client = new AnthropicClient { ApiKey = apiKey };
            var parameters = new MessageCreateParams
            {
                Model = string.IsNullOrWhiteSpace(settings.Model) ? ChatSettings.DefaultModel : settings.Model.Trim(),
                MaxTokens = 16000,
                System = SystemPrompt,
                Messages = _history.ToList(),
                OutputConfig = new BetaOutputConfig { Effort = ParseEffort(settings.Effort) },
                // Güvenlik sınıflandırıcısı reddederse sunucu, uygun bir yedek modelle aynı çağrıda yeniden dener.
                Betas = [FallbackBeta],
                Fallbacks = new Default(),
            };

            var aggregator = new BetaMessageContentAggregator();
            await foreach (var ev in client.Beta.Messages.CreateStreaming(parameters, _cts.Token).CollectAsync(aggregator))
            {
                if (ev.TryPickContentBlockDelta(out var delta) && delta.Delta.TryPickText(out var text))
                    onDelta(text.Text);
            }

            var message = aggregator.Message();
            if (message.StopReason == "refusal")
            {
                _history.RemoveAt(_history.Count - 1);
                return "Claude bu mesaja yanıt vermedi. Farklı şekilde sormayı dene.";
            }

            // Yanıt bloklarını (düşünme blokları dahil) değiştirmeden geçmişe ekle.
            _history.Add(new BetaAssistantMessageParam
            {
                Content = message.Content.Select(b => new BetaContentBlockParam(b.Json)).ToList(),
            });
            return message.StopReason == "max_tokens" ? "(Yanıt uzunluk sınırında kesildi.)" : null;
        }
        catch (OperationCanceledException)
        {
            _history.Remove(userMessage);
            return "Durduruldu.";
        }
        catch (Exception ex)
        {
            _history.Remove(userMessage);
            return Describe(ex);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
        }
    }

    private static Effort ParseEffort(string? s) => s switch
    {
        "medium" => Effort.Medium,
        "high" => Effort.High,
        _ => Effort.Low,
    };

    private static string Describe(Exception ex) => ex switch
    {
        Anthropic.Exceptions.AnthropicUnauthorizedException => "API anahtarı geçersiz. Ayarlar'dan kontrol et.",
        Anthropic.Exceptions.AnthropicRateLimitException => "Hız sınırına takıldık, biraz bekleyip tekrar dene.",
        Anthropic.Exceptions.AnthropicOverloadedException => "Claude şu an çok yoğun, birazdan tekrar dene.",
        Anthropic.Exceptions.AnthropicNotFoundException => "Model bulunamadı. Ayarlar'daki model adını kontrol et.",
        Anthropic.Exceptions.AnthropicApiException api => $"API hatası: {api.Message}",
        Anthropic.Exceptions.AnthropicIOException or HttpRequestException => "Bağlantı kurulamadı. İnternet bağlantını kontrol et.",
        _ => $"Beklenmeyen hata: {ex.Message}",
    };
}
