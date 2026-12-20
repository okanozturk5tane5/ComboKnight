# Combo Knight

Godot 4.8 (.NET / C#) ile 2D otomatik savaş prototipi. 18 parçalı zırh, gizli kombolar, seed'li deterministik savaş.

Tasarım: [docs/DESIGN.md](docs/DESIGN.md)

## Gereksinimler
- Godot 4.8 **.NET** sürümü
- .NET 10 SDK

## Çalıştırma
1. Godot'ta `project.godot` dosyasını aç.
2. Sağ üstteki **Build** (çekiç) ile derle, sonra **F5**.

Oyun ana menüyle açılır: **Devam Et**, **Yeni Oyun** (arketip seçimi), **Kodeks**, **Claude ile Konuş**, **Ayarlar**.

Geliştirici argümanları (`--` sonrasına): `--screenshot=yol.png` (+ `--frames=N`), menüde `--settings`, `--new-game`, `--chat-demo`; savaş sahnesinde (`scenes/Battle.tscn`) `--autofight`, `--chat-demo`.

## Claude ile oyun içi sohbet
- Her ekranda **F1** (ya da sağ alttaki düğme) sohbet panelini açar, **Esc** kapatır. Yanıtlar akış hâlinde gelir; **Durdur** ile kesilebilir.
- Savaştan sonra üst çubuktaki **Claude [F1]** düğmesi son savaşı yorumlatır.
- API anahtarı: Ana Menü → Ayarlar (yalnızca bu bilgisayarda `user://settings.json` içinde düz metin saklanır) ya da `ANTHROPIC_API_KEY` ortam değişkeni. Anahtar [platform.claude.com](https://platform.claude.com) → API Keys'ten alınır.
- Varsayılan model `claude-opus-5-5`, düşünme derinliği `low` (hızlı sohbet). Ayarlardan değiştirilebilir.
- "Oyun durumunu paylaş" açıkken karakter, rakip, kodeks ve son savaş günlüğü her mesajla gönderilir. Keşfedilmemiş kombolar adıyla gönderilmez (`src/Core/Chat/GameContextBuilder.cs`, testli).
- Güvenlik sınıflandırıcısı bir yanıtı reddederse sunucu tarafı yedek model (`fallbacks: "default"`) devreye girer.

## Testler
```
dotnet test tests/ComboKnight.Core.Tests
```

## İçerik ekleme
Kod yazmadan `data/pieces.json`, `data/combos.json`, `data/archetypes.json` dosyalarını düzenle.
