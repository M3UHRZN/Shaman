# Faz 4 — Kimlik Çözümleme + Yıldız Dönüşümü + Retroaktif — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir. Kapsam ve interface sözleşmeleri bağlayıcıdır.

**Hedef:** Stack'in efektif kimliğini çözen algoritmayı (FUSION_DESIGN §3) kur: tam yıldız eşleşmesi > alt-çift yıldızı (aynı-totem > çapraz) > saf türetilmiş. Yıldız = tam kimlik değişimi (kendi TowerData'sı + saldırı seti, §4); artık küp modifier'ı üstüne biner; reçete sonradan açılınca sahadaki stackler retroaktif yükselir (§10 UX zorunluluklarıyla).

**Önkoşul:** Faz 2. (Faz 3 önerilir — yıldız statları totem arketiplerine göre anlamlı olur.)

## Kapsam

- IN: `TowerFusionData` v2 şeması; `StackResolver` (FusionCore, testli — 2 ve 3 kat tablolarının 27 satırı test seti); `Tower.RecalculateStack` v2 (efektif kimlik + `ConfigureAttackBehaviours(EffectiveData)` + artık modifier); 10 yıldız TowerData asset'i **v0 statlarla** (özel mekanikler Faz 6-8); tepe VFX işareti; retroaktif yeniden çözümleme + "X uyandı!" bildirimi; uyanmamış yıldız göstergesi (minimum: `TowerInteractable.PromptText` + ghost ipucu); ölü `SpawnTower`/`SpawnTowerWithUpgrades` yardımcılarının temizliği.
- OUT: yıldız özel mekanikleri (Bozkurt yığması, Asena DoT, Tengri zinciri, Ak Ana duvarı, Ötüken kubbesi, Kam ritual buff'ı — Faz 6/7/8), skill tree düğümleri (Faz 5 — bu fazda kilitler `FusionUnlockManager`'a debug/inspector yoluyla açtırılıp test edilir).

## Dosya Haritası (öngörü)

- Create: `Assets/meuthings/Scripts/FusionCore/StackResolver.cs` (+ `Assets/meuthings/Tests/EditMode/StackResolverTests.cs`)
- Modify: `Assets/meuthings/Scripts/Building/TowerFusionData.cs` (v2 şema: `{baseTotem, upperA, upperB(null=2kat), resultTower}` + `MatchesStack(TowerData base, IReadOnlyList<TowerData> uppers)`; eski `tower1/tower2/Matches` silinir)
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`EffectiveData` property, `RecalculateStack` v2, `ConfigureAttackBehaviours`'ın `EffectiveData.attacks` okuması, tepe işaret VFX'i)
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs` (reçete kayıt defteri: tüm reçeteler inspector listesi; `GetUnlockedRecipeKeys()`; `OnFusionUnlocked` → global re-resolve)
- Modify: `Assets/meuthings/Scripts/Building/TowerInteractable.cs` (PromptText'e stack/kimlik + uyanmamış yıldız satırı)
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs` (`starCrownPrefab` — yıldız tepe işareti; `isFusionResult/stackLevel` alanlarının kaldırılması ya da `[Obsolete]`)
- Create (UI): basit dönüşüm bildirimi (mevcut DamageNumber/HUD altyapısına bakılır — detaylandırmada)
- Asset: `Resources/FusionData/` — 10 yeni reçete asset'i (6 iki-kat + 4 üç-kat, §7-§8 tabloları); `Resources/TowerData/` — 10 yıldız asset'i (Semrük, Tulpar, Bozkurt, Asena, Hüma, Ak Ana, Tengri, Kök Böri, Kam, Ötüken Ana) + v0 attack SO'ları; eski 2 fusion asset'i silinir/dönüştürülür

## Interface Sözleşmeleri

```csharp
// FusionCore — saf, string anahtarlı (asset adı), UnityEngine'siz test edilebilir
public enum ResolveKind { Derived, SubPairStar, FullStar }
public struct ResolveResult
{
    public string effectiveKey;      // yıldız asset adı VEYA taban adı
    public string matchedRecipeKey;  // eşleşen reçete asset adı (Derived'da null)
    public List<string> leftoverUpperKeys; // modifier olarak uygulanacak artık küpler (§4)
    public ResolveKind kind;
}
public struct RecipeDef { public string baseKey; public string[] upperKeys; public string resultKey; }

public static class StackResolver
{
    // unlockedRecipeKeys: kilitli adaylar havuza HİÇ girmez (§3 adım 1)
    // Öncelik: tam eşleşme > alt-çift (aynı-totem çifti > çapraz) > türetilmiş (§3 adım 2)
    public static ResolveResult Resolve(string baseKey, IReadOnlyList<string> upperKeys,
                                        IReadOnlyList<RecipeDef> recipes,
                                        ISet<string> unlockedRecipeKeys);
}
```

- `Tower.EffectiveData` → `TowerData` (yıldızsa yıldız asset'i, değilse `_data`). `Tower._data` DEĞİŞMEZ (Omurga #1). `RecalculateStack`: resolver çağır → EffectiveData değiştiyse `ConfigureAttackBehaviours` yeniden koş (upgrade'ler `_appliedUpgrades`'te duruyor — `attackBehaviour.OnTowerUpgraded` yeniden bildirilmeli; detaylandırmada mevcut akış incelenir) → artık küpler `ModifierMath.Accumulate`'e girer (yalnız leftover! reçetede kullanılanlar yıldıza pişik — §4).
- Kat çarpanı yıldızda da uygulanır (§4: "kat çarpanı evrenseldir").
- Retroaktif akış: `FusionUnlockManager.UnlockFusion` → `OnFusionUnlocked` → dinleyici (BuildingManager ya da yeni `StackResolveService`) tüm `GridSystem.GetAllTowers()` üzerinde `RecalculateStack`; kimliği değişen kulede VFX + bildirim ("Semrük uyandı!").
- Uyanmamış gösterge: resolver'ı `unlockedRecipeKeys = TÜMÜ` ile bir daha çalıştır; sonuç mevcut kimlikten farklıysa tooltip'te "Uyanmamış yıldız: ?" göster (§10 — reçete adı gizli).

## Görevler (kaba)

- [ ] StackResolver + 27 satırlık test seti (tablo §7 + §8 birebir; ör. Kartal+{Kartal,Kurt}: Semrük açık→Semrük+Kurt-modifier; yalnız Tulpar açık→Tulpar+Kartal; ikisi kilitli→türetilmiş)
- [ ] TowerFusionData v2 + FusionUnlockManager reçete defteri/anahtar seti + save uyumu (`unlockedFusionNames` aynı kalabilir)
- [ ] Tower.EffectiveData + RecalculateStack v2 + attack rebuild + artık modifier + tepe VFX
- [ ] 10 yıldız TowerData + reçete asset'leri (v0: hepsi `TowerProjectileData` tabanlı ayırt edici statlarla; Semrük v0'da AoE'yi Faz 6'ya bırakır ya da mevcut splash upgrade altyapısı geçici kullanılır — detaylandırmada karar)
- [ ] Retroaktif re-resolve + bildirim/VFX + uyanmamış gösterge (PromptText + ghost)
- [ ] Ölü kod temizliği (`SpawnTower`, `SpawnTowerWithUpgrades`) + playmode senaryoları

## Kabul Kriterleri

1. Testler: §7-§8 tablolarının tamamı resolver testlerinde birebir doğrulanıyor (kilit kombinasyonlarıyla).
2. Kartal+Kartal (reçete açık) yerleştirme anında Semrük saldırı setine geçiyor; küp görselleri DEĞİŞMİYOR, tepe işareti beliriyor (§4 görsel kural).
3. Reçete kapalıyken kurulan stack, reçete açılınca kendiliğinden yükseliyor + bildirim (§10).
4. Save→Load: efektif kimlik kayıttan OKUNMUYOR, yeniden çözümleniyor (§2 — kilit durumu değişmiş senaryosu test edilir: kayıt al → reçeteyi aç → yükle → yükselmiş).
5. Tip upgrade'leri: Kartal-taban Semrük, Kartal tip upgrade'lerini almaya devam ediyor (`tower.Data` taban kaldığı için otomatik — regresyon testi).

## Keşif Notları / Riskler

- `ConfigureAttackBehaviours` yeniden koşumunda upgrade special-effect bildirimleri (`OnTowerUpgraded`) yeni behaviour'lara tekrar uygulanmalı — `Tower.ApplyUpgrade`'in çarpan cache'i zaten Tower'da, ama pierce/splash flag'leri behaviour'a event ile gidiyor; detaylandırmada `_appliedUpgrades` üzerinden replay adımı planlanmalı.
- Bildirim UI'ı için mevcut altyapı: `DamageNumberManager` / `PlayerStatsHUD` incelenir; yoksa minimal dünya-uzayı popup.
- Ghost önizlemede "bu küpü eklersen ne olur" hesaplaması `StackResolver`'ın ghost hedefi + seçili küple spekülatif çağrısıdır — ucuz (saf fonksiyon).
