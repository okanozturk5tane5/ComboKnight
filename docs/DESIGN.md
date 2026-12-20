# Combo Knight — Tasarım Dokümanı (v0.4)

> Durum: ilk prototip. Bu doküman yaşayan bir belgedir; kararlar değiştikçe güncellenir.

## 1. Özet

Combo Knight (çalışma adı), 2D **fantastik bilim kurgu** bir **otomatik savaş (autobattler)** oyunudur. Oyuncu savaşı
doğrudan yönetmez; karakterini **18 zırh parçası** ile kurar, savaş kendiliğinden oynar. Derinlik, parçaların
birbiriyle oluşturduğu **gizli kombolardan** gelir. Sınıf seçilmez: "Dron Operatörü", "Kabuk Muhafızı", "Sürü Çobanı"
gibi kimlikler takılan parçaların sınıf ve etiketlerinden **kendiliğinden ortaya çıkar**.

Uzun vadede oyun **asenkron PvP** olacaktır (CATS benzeri): oyuncuların kurduğu yapılar sunucuya kaydedilir ve
başka oyunculara rakip NPC olarak çıkar. Gerçek oyuncu yapısı yokken **arketip tabanlı üretilmiş NPC'ler** kullanılır.
Şu anki öncelik: üretilmiş NPC'lere karşı savaş.

### 1.1 Dünya: İkiz Gezegenler (Okan'ın özgün hikayesi)

İleri gelecekte insanlık, birbirine yakın iki gezegene koloni gönderdi. Yüzyıllar içinde iki koloni bambaşka yönlere evrildi:

- **Habitatçılar (yeşil gezegen):** Doğayla birlikte yaşamayı ve biyomühendisliği seçtiler. Bedenlerinde **klorofil**
  taşırlar, hayvanları kendileri tasarlayıp onlarla birlikte yaşayabilecekleri şehirler kurdular; tüm yapıları ağaçlardan.
- **Cyborglar (sanayi gezegeni):** Sanayi ve teknolojide ilerlediler; ama sağlık koşulları ve atmosfer yüzünden
  bedenlerini implantlarla değiştirmek zorunda kaldılar. Şimdi yeşil gezegeni **kaynakları için** ele geçirmek istiyorlar.
- **Oyuncu:** İki gezegene de uzak, **Dünya'dan gelen bir kaşif**. Keşif için geldi. Ne Habitatçıdır ne Cyborg;
  bu yüzden iki tarafın parçalarını **aynı bedende karıştırabilen** tek kişidir. Organik ve mekanik parçaları
  karıştırmak (**Melez**) hikayede de oyunda da en esnek yol.

Hikayenin oyuna karşılığı:
- **Zırh parçaları:** Habitatçı parçalar yetiştirilmiş organik dokulardır (`bio`), Cyborg parçalar implanttır (`mech`).
- **Asenkron PvP:** Karşına çıkan başka oyuncuların kurulumları, gezegenlere düşen diğer kaşiflerin kayıtlarıdır.
- **Taraf:** Tek tarafa yaslanmak taraf kombosunu açar (Habitatçı Uyumu / Cyborg Çekirdeği); iki tarafı aynı bölgede
  karıştırmak Melez Doku'yu açar.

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
- **Sınıfı** (5 ana stat): GÜÇ (Str), ÇEV (Dex), ZEK (Int), FOT (Photosynthesis / Fotosentez), SİM (Symbiosis / Simbiyoz)
- **Kökeni**: `bio` (Habitatçı) ya da `mech` (Cyborg). Her parçada tam olarak biri var.
- **Etiketleri**: sınıflar arası kimlikler, bkz. 4.1 (`carapace`, `hydraulic`, `drone`, `bloom`, `swarm` …)
- **Statları** (seviye 1, Sıradan): Can, Güç, Büyü, Zırh, Büyü Direnci, Hız, Kritik
- **Aktif yeteneği**: bekleme süreli, bir veya birden çok etkiden oluşur
  (Hasar, İyileştirme, Kalkan, Zehir, Sersemletme, Minyon Çağırma, Kanama, Zayıf Nokta, Geciktirme, Hızlanma, Kopyalama)

#### Neden 5 sınıf?
Oyunda aksiyon yok; derinlik içerikten ve kombolardan geliyor. 3 slotlu bir bölgede 3 sınıfla "üçü farklı"
yalnızca 1 ihtimaldi; 5 sınıfla **10 farklı üçlü** çıkıyor ve her biri ayrı bir gizli kombo.

| Sınıf | Kısa | Habitatçı tarafı (bio) | Cyborg tarafı (mech) |
|---|---|---|---|
| Güç (Str) | GÜÇ | Kitin kabuk, yırtıcı pençe ve çene | Hidrolik kollar, pistonlar, hedefleme |
| Çeviklik (Dex) | ÇEV | Avcı hayvan genleri, zehir bezleri, kamuflaj | Refleks implantları, bilek tüfeği, prototip silahlar |
| Zekâ (Int) | ZEK | — | Dronlar, taretler, plazma, EMP ve hack (Cyborg tarafının kalbi) |
| Fotosentez | FOT | Işıkla iyileşme, spor, kök ve odun, dikenli sarmaşık (Habitatçıların kalbi) | — |
| Simbiyoz | SİM | Mühendislik ürünü hayvan yoldaşlar, gen örnekleme, feromon | — |

Sınıf adlarını değiştirmek için: `PieceClass` enum'u, `PieceClassInfo` (adlar), `UiStyle.ClassColor` ve `data/*.json`.

### 3.3 Seviye ve nadirlik
- **Karakter seviyesi** temel statları artırır.
- **Parça seviyesi**: stat çarpanı `1 + 0.12 × (seviye − 1)`.
- **Nadirlik** çarpanı: Sıradan 1.0 · Nadir Olmayan 1.15 · Nadir 1.35 · Destansı 1.6 · Efsanevi 2.0.
- Ganimet **oyuncunun seviyesinde** düşer; nadirlik olasılığı seviyeyle hafifçe artar.
- Hedef: sınıf başına ~30 benzersiz parça (şu an sınıf başına 12, toplam 60: 35 bio, 25 mech).

## 4. Gizli Kombolar ve Kodeks

Kombolar oyuncuya **önceden gösterilmez**. Oyuncunun yapısında bir kombo ilk kez oluştuğunda
"YENİ KOMBO KEŞFEDİLDİ" olur ve **Kodeks**'e yazılır. Keşfedilmemiş kombolar kodekste yalnızca **ipucu** ile görünür.
Rakipteki keşfedilmemiş kombolar savaşta "??? gizli kombo" olarak görünür: oyuncu bir şeylerin olduğunu bilir ama ne olduğunu bilmez.

Kombo koşul tipleri (veriyle tanımlanır):

| Tip | Açıklama | Örnek |
|---|---|---|
| `RegionSameClass` | Bir bölgenin 3 slotu aynı sınıf. Her bölge 1 yığın. | Saf Kuvvet (3 GÜÇ) |
| `RegionAllClasses` | Bir bölgede 3 farklı sınıf; `classes` verilirse tam o üçlü. | Öncü Asker (GÜÇ+ÇEV+ZEK) |
| `RegionHasTags` | Bir bölgede `tags` listesindeki her etiket var. | Melez Doku (`bio` + `mech`) |
| `ClassTotal` | Toplamda N adet X sınıfı. | Titan (12 GÜÇ) |
| `TagTotal` | Toplamda N adet X etiketi; her N kat 1 yığın. | Dron Filosu (4 `drone`) |
| `LimbSymmetry` | Sol/sağ uzuvların sınıf dağılımı aynı. | Simetrik Gövde |

Kombolar stat bonusu (sabit / yüzde) ve **pasif** verir. Pasifler: `thorns`, `lifesteal`, `anticrowd`, `splash`,
`minion_master`, `first_strike`, `regen`, `starting_minions`, `cruelty`, `adaptation`, `overgrowth`, `overclock`,
`jam`, `target_lock` (bkz. `src/Core/Combat/Passives.cs`).

Toplam 37 kombo: 5 aynı üçlü, 10 farklı üçlü, 5 "toplam 12 parça", 3 taraf kombosu, 13 etiket kombosu, 1 simetri.
Hiçbir kombo adı bir parça, yetenek ya da arketip adının içinde geçmez (test ediliyor), yoksa gizli kombo ekranda ele verilirdi.

| Farklı üçlü | Kombo |
|---|---|
| GÜÇ+ÇEV+ZEK | Öncü Asker |
| GÜÇ+ÇEV+FOT | Yaban Muhafızı |
| GÜÇ+ÇEV+SİM | Sürü Lideri |
| GÜÇ+ZEK+FOT | Biyomühendis |
| GÜÇ+ZEK+SİM | Savaş Bineği |
| GÜÇ+FOT+SİM | Orman Devi |
| ÇEV+ZEK+FOT | Fotonik Ajan |
| ÇEV+ZEK+SİM | Siber Avcı |
| ÇEV+FOT+SİM | Orman Gölgesi |
| ZEK+FOT+SİM | Gaia Zihni |

Taraf kombolar:
- **Habitatçı Uyumu** (12 `bio`): +%10 can, her tur %1 yenilenme.
- **Cyborg Çekirdeği** (12 `mech`): +%10 zırh, +%8 güç ve büyü gücü.
- **Melez Doku** (bölgede `bio` + `mech`): bölge başına +%3 can, güç, büyü gücü ve +%2 hız (en fazla 6).

### 4.1 Ortaya çıkan sınıflar

| Ortaya çıkan sınıf | Etiket | Taraf | Mekanik |
|---|---|---|---|
| Dron Operatörü | `drone` (4) | Cyborg, ZEK | Dron ve taret çağırır; Dron Filosu ile savaşa dronla başlar |
| Hidrolik Ezici | `hydraulic` (4) | Cyborg, GÜÇ | Hidrolik Öfke: sıçrama hasarı, kalabalık başına bonus. Dron ve sürülere karşı doğal sayaç |
| Plazma Teknisyeni | `plasma` | Cyborg, ZEK | Büyü hasarı zırhı yok sayar; Ağ Zihni (12 ZEK) ile nanit yenilenmesi |
| Prototip Avcısı | `prototype` (4) | Cyborg, ÇEV + ZEK | Güçlü ama **arıza** yapabilen silahlar (`chance` < 1); %30 tekrar ateşleme (`overclock`) |
| Sinyal Bozucu | `hack` (3) | Cyborg, ZEK + ÇEV | EMP ve sistem kilitleme; her yetenek öndeki düşmanı %15 geri iter (`jam`) |
| Ödül Avcısı | `bounty` (4) | Cyborg, GÜÇ + ÇEV | Hedef Kilidi: rakip kahramana +%5 hasar, düşen her düşman için kalkan |
| Kabuk Muhafızı | `carapace` (5) | Habitatçı, GÜÇ | Kitin zırh, Dikenli Kabuk (hasar yansıtma). Plazmaya karşı zayıf |
| Zehir Avcısı | `toxin` (4) | Habitatçı, ÇEV | Zehir zırh ve kalkanı deler, Zehir Bezleri ile can çalar |
| Diken Avcısı | `thorn` (4) | Habitatçı, GÜÇ + FOT | Kanama ve **zayıf nokta**; kanayan/zehirli hedefe +%35 hasar (`cruelty`) |
| Spor Rahibi | `bloom` (4) | Habitatçı, FOT | Işıkla iyileştirir; her iyileştirme/kalkan spor biriktirir (en fazla 8), alan hasarı spor başına +%10 |
| Kök Bekçisi | `root` (4) | Habitatçı, FOT | Kalkan, zırh, yenilenme (Kök Ağı) |
| Sürü Çobanı | `swarm` (4) | Habitatçı, SİM | Kurt ve savaş böceği yoldaşlar |
| Gen Örnekleyici | `adaptive` (4) | Habitatçı, SİM | Rakibin bir yeteneğini %75 güçte **kopyalar**; düşen her birim +%4 güç/büyü (en fazla 10) |
| Feromon Dokuyucu | `pheromone` (4) | Habitatçı, SİM | Kokuyla rakibi şaşırtır ve yavaşlatır (`jam`) |

Hedeflenen "taş-kağıt-makas": Zırh ↔ Plazma, Dron/Sürü ↔ Hidrolik alan hasarı, Kalkan ↔ Zehir/Kanama.
Hasar ve diğer etkilerde `chance` < 1 "arıza" riskidir; sersemletmede isabet şansıdır.

## 5. Savaş Sistemi

- **Zaman çizelgesi (ATB)**: her birimin hamle göstergesi hızı kadar dolar; 1000'e ulaşan hamle yapar.
  Eşitlikte gösterge, sonra birim kimliği belirler (deterministik).
- **Hamle seçimi**: hazır yetenekler içinden en uzun beklemeli (en güçlü) olanı; yoksa temel saldırı.
  İşe yaramayacak yetenekler (minyon sınırı dolu, can dolu iken iyileştirme) atlanır.
- **Hasar**: `ham × 100 / (100 + savunma)`. Fiziksel → Zırh, büyü → Büyü Direnci. Kritik ×1.5. Kalkan önce emer.
- **Hedefleme**: Ön düşman (minyonlar öndedir), rastgele, en düşük canlı, tüm düşmanlar, kendisi, en zayıf müttefik.
- **Bitiş**: bir kahraman düşünce savaş biter (minyonları da yok olur).
  200. hamleden sonra **Zehirli Atmosfer** artan hasar verir; 400 hamlede kalan can yüzdesi karar verir.
- Simülasyon **önceden tamamen hesaplanır**, arayüz olay günlüğünü (`BattleEvent`) oynatır.
  Bu, sunucuda doğrulama ve tekrar izleme için idealdir.

## 6. Rakip Üretici (Arketipler)

`data/archetypes.json` içindeki her arketip:
- `classWeights`: sınıf seçme ağırlıkları
- `preferredTags` + `tagAffinity`: tercih edilen etiketli parçaların ağırlık çarpanı
- `regionPurity`: bir bölgede ilk seçilen sınıfı tekrar seçme olasılığı (yüksekse bölge kombolarını kovalar)

Mevcut arketipler (17):
- Cyborg: Hidrolik Ezici, Refleks Ajanı, Dron Operatörü, Plazma Teknisyeni, Prototip Avcısı, Sinyal Bozucu, Ödül Avcısı
- Habitatçı: Kabuk Muhafızı, Zehir Avcısı, Diken Avcısı, Spor Rahibi, Kök Bekçisi, Gen Örnekleyici, Sürü Çobanı, Feromon Dokuyucu
- Dünya'dan: Kaşif (tamamen rastgele), Melez (GÜÇ/ÇEV/ZEK, bio ve mech karışık)

Denge ölçümü (v0.4, seviye 10, her eşleşme 60 savaş, ortalama kazanma %): Ödül Avcısı 67, Dron Operatörü 66,
Plazma Teknisyeni 61, Hidrolik Ezici 55, Kabuk Muhafızı 54, Refleks Ajanı 52, Melez 52, Sürü Çobanı 52,
Kök Bekçisi 51, Sinyal Bozucu 48, Feromon Dokuyucu 47, Zehir Avcısı 44, Gen Örnekleyici 43, Prototip Avcısı 40,
Spor Rahibi 40, Diken Avcısı 34, Kaşif 18. Kaşif'in düşük olması beklenen: rastgele karışım neredeyse hiç kombo açmıyor.
Üretici seed'lidir: aynı seed aynı rakibi verir.

## 7. Asenkron PvP Planı (henüz yok)

1. `CharacterBuild` zaten JSON'a dönüşebiliyor (sunucuya gönderilecek anlık görüntü).
2. Sunucu yapıları seviye/güç puanına göre havuzda tutar; eşleşmede oyuncuya bir yapı + seed döner.
3. İstemci savaşı simüle eder; sonuç sunucuya gönderilir, sunucu aynı simülasyonla doğrular.
4. Gerçek yapı bulunamazsa arketip üretici devreye girer.

## 8. Mevcut Prototip

Kilometre Taşı 2 (v0.4, ikiz gezegenler ve 5 sınıf):
- [x] 5 ana sınıf (GÜÇ, ÇEV, ZEK, FOT, SİM), sınıf başına 12 parça, toplam 60; her parça `bio` ya da `mech`
- [x] 10 farklı üçlü, Habitatçı/Cyborg/Melez taraf kombosu, toplam 37 kombo
- [x] 14 etiket sınıfı, 6 yeni pasif, 5 yeni etki tipi, 17 arketip
- [x] Eski kayıttaki parçalar artık yoksa oyun yeni karakterle başlar (çökmez)
- [x] Geliştirici argümanı: `--player=<arketip> --enemy=<arketip>` (savaş sahnesi)
- [x] 35 birim testi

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
3. **İçerik**: sınıf başına 30 parça; "ikili + tekli" bölge kombinasyonları (ör. 2 FOT + 1 GÜÇ); ZEK'e bio, FOT/SİM'e mech parçalar (ör. biyo-hesaplayıcı, güneş paneli implantı).
4. **Denge aracı**: arketip × arketip kazanma matrisini kalıcı bir araç yapmak (şu an elle ölçülüyor; Ödül Avcısı ve Dron Operatörü güçlü, Diken Avcısı zayıf).
5. **Keşif ilerleyişi**: iki gezegende bölge/kat yapısı, ardışık savaşlar; Habitatçı ve Cyborg tarafıyla ilişki.
6. **Görsel dil**: ana menüdeki zindan kapısı ve meşale temasını ikiz gezegen temasına çevirmek; "Knight" yerine yeni oyun adı.
7. **Sunucu**: yapı havuzu + eşleşme + doğrulama (ASP.NET Core, aynı Core DLL).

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
