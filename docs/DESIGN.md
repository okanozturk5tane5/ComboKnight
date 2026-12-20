# Combo Knight — Tasarım Dokümanı (v0.3)

> Durum: ilk prototip. Bu doküman yaşayan bir belgedir; kararlar değiştikçe güncellenir.

## 1. Özet

Combo Knight, 2D karanlık fantastik bir **otomatik savaş (autobattler)** oyunudur. Oyuncu savaşı doğrudan
yönetmez; karakterini **18 zırh parçası** ile kurar, savaş kendiliğinden oynar. Derinlik, parçaların
birbiriyle oluşturduğu **gizli kombolardan** gelir. Sınıf seçilmez: "Nekromanser", "Barbar", "Suikastçı" gibi
kimlikler takılan parçaların sınıf ve etiketlerinden **kendiliğinden ortaya çıkar**.

Uzun vadede oyun **asenkron PvP** olacaktır (CATS benzeri): oyuncuların kurduğu yapılar sunucuya kaydedilir ve
başka oyunculara rakip NPC olarak çıkar. Gerçek oyuncu yapısı yokken **arketip tabanlı üretilmiş NPC'ler** kullanılır.
Şu anki öncelik: üretilmiş NPC'lere karşı savaş.

## 2. Teknik Temel

| Konu | Karar |
|---|---|
| Motor | Godot 4.8 (.NET), C#, .NET 10 |
| Mimari | `src/Core` motordan **tamamen bağımsız** saf C#. `src/Game` yalnızca Godot arayüzü. |
| Veri | `data/*.json` (parçalar, kombolar, arketipler). Yeni içerik kod yazmadan eklenir. |
| Determinizm | Kendi RNG'miz (SplitMix64). Aynı yapılar + aynı seed = birebir aynı savaş. |
| Test | `tests/ComboKnight.Core.Tests` (xUnit), çekirdeği Godot olmadan test eder. |

Çekirdeğin Godot'tan bağımsız olmasının sebebi: ileride savaşı **sunucuda doğrulamak** (hile önleme) ve
asenkron PvP'de tekrar oynatmak. Sunucu, istemciyle aynı DLL'i kullanabilir.

## 3. Karakter ve Zırh Sistemi

### 3.1 Bölgeler ve slotlar
6 bölge × 3 slot = **18 parça**:

| Bölge | Parça tipi |
|---|---|
| Baş | Head |
| Gövde | Torso |
| Sol Kol / Sağ Kol | Arm |
| Sol Bacak / Sağ Bacak | Leg |

Bir bölgenin 3 slotu eşdeğerdir; parça tipi bölgeye uyuyorsa herhangi birine takılır.

### 3.2 Parça
Her parçanın:
- **Sınıfı** (5 ana stat): STR / GÜÇ, DEX / ÇEV (çeviklik), INT / ZEK (zekâ), Faith / İNA (inanç), Memory / HAF (hafıza)
- **Etiketleri**: sınıflar arası kimlikler, bkz. 4.1 (`heavy`, `inquisitor`, `relic`, `dusk`, `devourer` …)
- **Statları** (seviye 1, Sıradan): Can, Güç, Büyü, Zırh, Büyü Direnci, Hız, Kritik
- **Aktif yeteneği**: bekleme süreli, bir veya birden çok etkiden oluşur
  (Hasar, İyileştirme, Kalkan, Zehir, Sersemletme, Minyon Çağırma, Kanama, İtiraf, Geciktirme, Hızlanma, Taklit)

#### Neden 5 sınıf?
Oyunda aksiyon yok; derinlik içerikten ve kombolardan geliyor. 3 slotlu bir bölgede 3 sınıfla "üçü farklı"
yalnızca 1 ihtimaldi; 5 sınıfla **10 farklı üçlü** çıkıyor ve her biri ayrı bir gizli kombo. Her sınıfın oyun tarzı:

| Sınıf | Kısa | Ağırlıklı statlar | Oyun tarzı |
|---|---|---|---|
| Güç (STR) | GÜÇ | Can, Güç, Zırh | Ön saf, ağır zırh, öfke, kanama |
| Çeviklik (DEX) | ÇEV | Hız, Kritik, Güç | Zehir, menzil, kadim silahlar |
| Zekâ (INT) | ZEK | Büyü, Büyü Direnci | Büyü, ölü çağırma, bozuk teknoloji |
| İnanç (Faith) | İNA | Can, Büyü Direnci, Büyü | İyileştirme, kalkan, engizisyon |
| Hafıza (Memory) | HAF | Büyü, Hız | Anı yutma, yankı çağırma, zamanı bükme |

`Memory` henüz kesinleşmedi (alternatifler: Will / İrade, Decay / Çürüme). Değiştirmek için: `PieceClass` enum'u,
`PieceClassInfo` (adlar), `UiStyle.ClassColor` ve `data/*.json` içindeki `"Memory"` değerleri.

### 3.3 Seviye ve nadirlik
- **Karakter seviyesi** temel statları artırır.
- **Parça seviyesi**: stat çarpanı `1 + 0.12 × (seviye − 1)`.
- **Nadirlik** çarpanı: Sıradan 1.0 · Nadir Olmayan 1.15 · Nadir 1.35 · Destansı 1.6 · Efsanevi 2.0.
- Ganimet **oyuncunun seviyesinde** düşer; nadirlik olasılığı seviyeyle hafifçe artar.
- Hedef: sınıf başına ~30 benzersiz parça (şu an sınıf başına 12, toplam 60).

## 4. Gizli Kombolar ve Kodeks

Kombolar oyuncuya **önceden gösterilmez**. Oyuncunun yapısında bir kombo ilk kez oluştuğunda
"YENİ KOMBO KEŞFEDİLDİ" olur ve **Kodeks**'e yazılır. Keşfedilmemiş kombolar kodekste yalnızca **ipucu** ile görünür.
Rakipteki keşfedilmemiş kombolar savaşta "??? gizli kombo" olarak görünür: oyuncu bir şeylerin olduğunu bilir ama ne olduğunu bilmez.

Kombo koşul tipleri (veriyle tanımlanır):

| Tip | Açıklama | Örnek |
|---|---|---|
| `RegionSameClass` | Bir bölgenin 3 slotu aynı sınıf. Her bölge 1 yığın. | Demir Duvar (3 STR) |
| `RegionAllClasses` | Bir bölgede 3 farklı sınıf; `classes` verilirse tam o üçlü. | Üçlü Denge (GÜÇ+ÇEV+ZEK) |
| `ClassTotal` | Toplamda N adet X sınıfı. | Dev (12 STR) |
| `TagTotal` | Toplamda N adet X etiketi; her N kat 1 yığın. | Nekromanser (4 `undead`) |
| `LimbSymmetry` | Sol/sağ uzuvların sınıf dağılımı aynı. | Ayna Simetrisi |

Kombolar stat bonusu (sabit / yüzde) ve **pasif** verir. Pasifler: `thorns`, `lifesteal`, `anticrowd`,
`splash`, `minion_master`, `first_strike`, `regen`, `starting_minions`, ve Yeni Güneş temalı `cruelty`, `remembrance`,
`dusk`, `overload`, `chrono`, `contract` (bkz. `src/Core/Combat/Passives.cs`).

Toplam 33 kombo: 5 "aynı üçlü" (her sınıf için bölge kombosu), 10 "farklı üçlü", 5 "toplam 12 parça", 12 etiket kombosu, 1 simetri.

| Farklı üçlü | Kombo |
|---|---|
| GÜÇ+ÇEV+ZEK | Üçlü Denge |
| GÜÇ+ÇEV+İNA | Haçlı |
| GÜÇ+ÇEV+HAF | Kıdemli Paralı |
| GÜÇ+ZEK+İNA | Sönen Şafak Şövalyesi |
| GÜÇ+ZEK+HAF | Hatırlayan Kılıç |
| GÜÇ+İNA+HAF | Şehit Anısı |
| ÇEV+ZEK+İNA | Hac Yolcusu |
| ÇEV+ZEK+HAF | Yıldız Sürgünü |
| ÇEV+İNA+HAF | Sessiz Tanık |
| ZEK+İNA+HAF | Kadim Kehanet |

### 4.1 Ortaya çıkan sınıflar (Diablo derinliği hedefi)
- **Nekromanser**: `undead` parçalar → minyon çağırma + Nekromanser kombosu (savaşa iskeletlerle başlama).
  Minyonlar en öne geçip efendisini korur, her tur çürür.
- **Kalabalık karşıtı (Barbar)**: `berserk` parçalar → Kalabalık Kıran: sıçrama hasarı + düşman sayısı başına bonus.
  Nekromansere karşı doğal sayaç.
- **Kale Muhafızı**: `heavy` → yüksek zırh, Dikenli Deri (hasar yansıtma). Büyüye karşı zayıf.
- **Zehirci**: zehir hasarı zırh ve kalkanı deler, Zehirli Kan ile can çalar.
- **Büyücü**: büyü hasarı zırhı yok sayar (Büyü Direnci'ne bakar), Ark Ustası ile yenilenme.

Hedeflenen "taş-kağıt-makas": Zırh ↔ Büyü, Minyon ↔ Alan hasarı, Kalkan ↔ Zehir.

### 4.2 Yeni Güneş temalı sınıflar
Gene Wolfe'un *Yeni Güneş'in Kitabı* serisinin **temalarından** (sönen güneş, loncalar, hafıza, çürüyen kadim teknoloji,
köksüzlük) beslenir; isim, karakter veya olay alınmaz. Sınıflar yine seçilmez, **etiketlerden** doğar ve etiketler
sınıflar arasında paylaşılır (ör. `inquisitor` hem GÜÇ hem İNA parçalarında var).

| Ortaya çıkan sınıf | Etiket (4 parça = 1 yığın) | Sınıflar | Mekanik |
|---|---|---|---|
| Hakikat Arayıcı | `inquisitor` | GÜÇ + İNA | Kanama ve **İtiraf** (savunmayı düşürür); kanayan/zehirli hedefe +%30 hasar (`cruelty`) |
| Hafıza Yiyici | `devourer` | HAF | **Taklit**: rakibin bir yeteneğini %75 güçte kopyalar; düşen her birim +%3 güç/büyü (`remembrance`, en fazla 10 anı) |
| Sönük Güneş Rahibi | `dusk` | İNA | Işığı tüketerek iyileştirir; her iyileştirme/kalkan "karanlık" biriktirir, alan hasarı yığın başına +%10 (`dusk`) |
| Kadim Teknoloji Avcısı | `relic` | ÇEV + ZEK | Çok güçlü ama **arıza** yapabilen silahlar (`chance` < 1); %25 ihtimalle yetenek tekrar ateşlenir (`overload`) |
| Kökten Kopmuş | `exile` | HAF + ZEK + ÇEV | **Geciktirme/Hızlanma** ile zamanı büker; her yetenek öndeki düşmanı %15 geri iter (`chrono`) |
| Lonca Askeri | `mercenary` | GÜÇ + ÇEV | Sözleşme: rakip kahramana +%5 hasar, düşen her düşman için kalkan (`contract`) |
| Hacı | `pilgrim` | İNA | Kalkan, zırh, yenilenme (Hac Yemini) |
| Yankı Ozanı | `echo` | HAF | Kısa ömürlü "yankı" minyonları (Yankı Korosu) |

Yeni etki tipleri: `Bleed` (fiziksel süreli hasar), `Expose` (İtiraf), `Delay` / `Haste` (gösterge), `Mimic` (taklit).
Hasar ve diğer etkilerde `chance` < 1 "arıza" riskidir; sersemletmede isabet şansıdır.

## 5. Savaş Sistemi

- **Zaman çizelgesi (ATB)**: her birimin hamle göstergesi hızı kadar dolar; 1000'e ulaşan hamle yapar.
  Eşitlikte gösterge, sonra birim kimliği belirler (deterministik).
- **Hamle seçimi**: hazır yetenekler içinden en uzun beklemeli (en güçlü) olanı; yoksa temel saldırı.
  İşe yaramayacak yetenekler (minyon sınırı dolu, can dolu iken iyileştirme) atlanır.
- **Hasar**: `ham × 100 / (100 + savunma)`. Fiziksel → Zırh, büyü → Büyü Direnci. Kritik ×1.5. Kalkan önce emer.
- **Hedefleme**: Ön düşman (minyonlar öndedir), rastgele, en düşük canlı, tüm düşmanlar, kendisi, en zayıf müttefik.
- **Bitiş**: bir kahraman düşünce savaş biter (minyonları da yok olur).
  200. hamleden sonra **Ölüm Sisi** artan hasar verir; 400 hamlede kalan can yüzdesi karar verir.
- Simülasyon **önceden tamamen hesaplanır**, arayüz olay günlüğünü (`BattleEvent`) oynatır.
  Bu, sunucuda doğrulama ve tekrar izleme için idealdir.

## 6. Rakip Üretici (Arketipler)

`data/archetypes.json` içindeki her arketip:
- `classWeights`: sınıf seçme ağırlıkları
- `preferredTags` + `tagAffinity`: tercih edilen etiketli parçaların ağırlık çarpanı
- `regionPurity`: bir bölgede ilk seçilen sınıfı tekrar seçme olasılığı (yüksekse bölge kombolarını kovalar)

Mevcut arketipler (15): Barbar, Kale Muhafızı, Suikastçı, Zehirci, Nekromanser, Büyücü, Gezgin, Hakikat Arayıcı,
Hafıza Yiyici, Sönük Güneş Rahibi, Kadim Teknoloji Avcısı, Kökten Kopmuş, Lonca Askeri, Hacı, Yankı Ozanı.

Denge ölçümü (v0.3, seviye 10, her eşleşme 60 savaş, ortalama kazanma %): Nekromanser 75, Yankı Ozanı 68,
Lonca Askeri 64, Hafıza Yiyici 60, Barbar 58, Sönük Güneş Rahibi 53, Suikastçı 49, Kökten Kopmuş 46, Hacı 46,
Büyücü 46, Kale Muhafızı 44, Hakikat Arayıcı 39, Kadim Teknoloji Avcısı 38, Zehirci 36, Gezgin 18.
Gezgin'in düşük olması beklenen: rastgele sınıf karışımı neredeyse hiç kombo açmıyor.
Üretici seed'lidir: aynı seed aynı rakibi verir.

## 7. Asenkron PvP Planı (henüz yok)

1. `CharacterBuild` zaten JSON'a dönüşebiliyor (sunucuya gönderilecek anlık görüntü).
2. Sunucu yapıları seviye/güç puanına göre havuzda tutar; eşleşmede oyuncuya bir yapı + seed döner.
3. İstemci savaşı simüle eder; sonuç sunucuya gönderilir, sunucu aynı simülasyonla doğrular.
4. Gerçek yapı bulunamazsa arketip üretici devreye girer.

## 8. Mevcut Prototip

Kilometre Taşı 2 (v0.3, 5 sınıf):
- [x] 5 ana sınıf (GÜÇ, ÇEV, ZEK, İNA, HAF), sınıf başına 12 parça, toplam 60
- [x] 10 farklı üçlü + her sınıfa aynı üçlü ve 12 parça kombosu, toplam 33 kombo
- [x] Yeni Güneş temalı 8 etiket sınıfı, 6 yeni pasif, 5 yeni etki tipi, 15 arketip
- [x] Geliştirici argümanı: `--player=<arketip> --enemy=<arketip>` (savaş sahnesi)
- [x] 32 birim testi

Kilometre Taşı 1:

- [x] 18 slotlu zırh, 24 parça, 12 gizli kombo, 7 arketip (JSON)
- [x] Deterministik seed'li otomatik savaş, minyonlar, zehir, kalkan, sersemletme
- [x] Kodeks (keşif kaydı, `user://codex.json`)
- [x] Ganimet + otomatik kuşanma (envanter yok), seviye atlama, kayıt
- [x] Basit arayüz: iki karakter paneli, savaş günlüğü, kodeks, hız seçimi
- [x] 15 birim testi (determinizm, kombolar, JSON gidiş-dönüş, üretici)

## 9. Sonraki Adımlar (öneri)

1. **Envanter ve elle kuşanma** (sürükle-bırak), parça karşılaştırma.
2. **Görseller**: karakter sprite'ı, savaş sahnesinde birimler, hasar sayıları, animasyon.
3. **İçerik**: sınıf başına 30 parça; "ikili + tekli" bölge kombinasyonları (ör. 2 İNA + 1 GÜÇ).
4. **Denge aracı**: arketip × arketip kazanma matrisini kalıcı bir araç yapmak (şu an elle ölçülüyor; Nekromanser ve Yankı Ozanı güçlü, Zehirci ve Kadim Teknoloji Avcısı zayıf).
5. **Zindan ilerleyişi**: Darkest Dungeon tarzı oda/kat yapısı, ardışık savaşlar.
6. **Sunucu**: yapı havuzu + eşleşme + doğrulama (ASP.NET Core, aynı Core DLL).

## 10. Proje Yapısı

```
project.godot, ComboKnight.csproj      Godot 4.8 .NET projesi
scenes/Main.tscn                       Ana sahne (arayüz kodla kurulur)
src/Core/Model                         Veri tanımları, yapı, kombo değerlendirici, karakter sayfası, kodeks
src/Core/Combat                        RNG, savaş simülatörü, olaylar, pasifler
src/Core/Generation                    Arketip tabanlı NPC üretici, ganimet
src/Core/Data                          JSON yükleyici + doğrulama
src/Game                               Godot arayüzü
data/                                  pieces.json, combos.json, archetypes.json
tests/ComboKnight.Core.Tests           xUnit testleri
```
