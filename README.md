# Combo Knight

Godot 4.8 (.NET / C#) ile 2D otomatik savaş prototipi. 18 parçalı zırh, gizli kombolar, seed'li deterministik savaş.

Tasarım: [docs/DESIGN.md](docs/DESIGN.md)

## Gereksinimler
- Godot 4.8 **.NET** sürümü
- .NET 10 SDK

## Çalıştırma
1. Godot'ta `project.godot` dosyasını aç.
2. Sağ üstteki **Build** (çekiç) ile derle, sonra **F5**.

Geliştirici argümanları (`--` sonrasına): `--autofight` (anında bir savaş), `--screenshot=yol.png`.

## Testler
```
dotnet test tests/ComboKnight.Core.Tests
```

## İçerik ekleme
Kod yazmadan `data/pieces.json`, `data/combos.json`, `data/archetypes.json` dosyalarını düzenle.
