# Faz 6 — Codex'e Devir Notu (2026-07-23)

Claude'un aylık limiti doldu. İş buradan devam edecek.

## Tek cümlelik durum

Faz 6'nın 9 görevinden **3'ü bitti ve commit'lendi**, **Task 4 yarım ve commit'siz** (kod yazıldı, derleme temiz, doğrulama+asset adımları kaldı).

## Repo durumu

- Branch: `tower-combination`
- Son commit: `fec93df` (Task 3)
- Faz 6 commit zinciri: `aae453e` (plan) → `b9bc465` (T1) → `fb5799c` (T2) → `fec93df` (T3)
- Testler: **93/93 PASS**, derleme **0 error**

**Commit edilmemiş değişiklikler:**

| Dosya | Durum |
|---|---|
| `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs` | Task 4 Step 1 — **bitti** (7 yıldız alanı eklendi) |
| `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs` | Task 4 Step 2-4 — **bitti** (iki impact hattı + bonus hedef zinciri) |
| `Assets/Scenes/SampleScene.unity` | ⚠️ **Benim işim değil** — Unity playmode'a girip çıkarken iki UI elemanının RectTransform anchor'ını çözüyor. Zararsız layout churn. Commit etme, ya `git checkout` ile at ya da en sonda ayrı bir "chore" commit'ine koy. |

## PLAN NEREDE

`docs/superpowers/plans/2026-07-20-fusion-06-yildiz-mekanikleri.md` — READY, tam kod içeriyor, 9 görev.

Bu plan **iki tur Codex adversarial review'undan geçti** (`gpt-5.6-sol`) ve 1 Critical + 11 Important + 5 Minor bulgunun hepsi plana işlendi. Plandaki kod bloklarını olduğu gibi uygula; içlerindeki ⚠️ uyarılar gerçek bug'ların regresyon korumasıdır, atlanamaz.

## HEMEN YAPILACAK: Task 4'ün kalan 4 adımı

Plan dosyasında `## Task 4:` başlığı altında. Kod adımları (Step 1-5) bitti. Kalanlar:

### Step 6 — Split-damage regresyon doğrulaması (ATLAMA, fazın en riskli yeri)

`Tower._splitDamageMultiplier` varsayılanı **0.75**, `TowerAttackData.starBonusTargetDamageMultiplier` varsayılanı **0.6**. Yanlış birleştirme yıldız olmayan HER multi-target kulesini sessizce %20 zayıflatır. Kodda buna karşı koruma yazıldı (`BonusTargetDamageMultiplier` içinde `starActive` kontrolü) ama **henüz çalıştırılarak doğrulanmadı** — playmode'da bunu doğrulamaya çalışırken limit doldu.

Playmode'da reflection ile `TowerProjectileAttack.BonusTargetDamageMultiplier` özelliğini oku:

| `starBonusTargets` | `HasMultiTarget` | Beklenen |
|---|---|---|
| 0 | false | **1.0** |
| 0 | true | **0.75** ← asıl regresyon testi, 0.6 çıkarsa BOZUK |
| 2 | false | **0.6** |
| 2 | true | **0.6** |

Yararlı alan adları: `Tower._hasMultiTarget`, `Tower._additionalTargets`, `Tower._splitDamageMultiplier` (hepsi private), `TowerAttackBehaviour.ownerTower` (protected).

### Step 7 — 5 asset'i doldur

`execute_code` + `SerializedObject` ile (YAML'a elle dokunma, GUID riski):

| Asset (`Assets/meuthings/Data/TowerAttacks/Stars/`) | Alan | Değer |
|---|---|---|
| `Semruk_Ates` | `starAoeRadius` | `3.0` |
| `Semruk_Ates` | `starAoeDamageMultiplier` | `0.5` |
| `Tulpar_Ruzgar` | `baseCooldown` | `0.55` |
| `Tulpar_Ruzgar` | `baseRange` | `22` |
| `Asena_Dis` | `starBleedDps` | `8` |
| `Asena_Dis` | `starBleedDuration` | `4` |
| `Asena_Dis` | `baseSlowOnHit` | `0.25` |
| `Asena_Dis` | `baseSlowDuration` | `1.5` |
| `Huma_Kut` | `starManaOnKill` | `6` |
| `KokBori_Parca` | `starBonusTargets` | `2` |
| `KokBori_Parca` | `starBonusTargetDamageMultiplier` | `0.7` |

`Bozkurt_Pence` ve `Kam_Rituel` **değişmez** (mekanikleri `TowerData` üzerinden, Task 5/6'da).

### Step 8 — Yıldız etkilerini playmode'da doğrula

MCP playmode `Time.time`'ı ilerletmez → mermi uçuşu tamamlanmaz. `HandleProxyImpact`'i **reflection ile doğrudan çağır**, impact hattını ölç. Tablo plan dosyasında; Hüma'nın negatif testi (öldürmeyen vuruşta mana ARTMAMALI) dahil.

### Step 9 — Commit

Plan dosyasındaki commit mesajı hazır. `git add` listesine 2 script + 5 asset.

## SONRA: kalan görevler

| Task | Ne | Kritik nokta |
|---|---|---|
| 5 | `ITowerIdentityModifier` katkı kaydı + Bozkurt frenzy | `Tower`'a yazılabilir çarpan alanı **AÇMA** — katkı modeli kasıtlı. Frenzy mermi *fırlatılınca* değil *hasar uygulanınca* sayılır. `TowerProjectileAttack`'ın iki impact hattında `// NOT: frenzy bildirimi ... Task 5'te eklenir.` yorumları var, çağrıları oraya koy (`if (!isBonusTarget) ownerTower.NotifyAttackDamageDealt();`). |
| 6 | Kam ritual buff | Ayin ortasında `RecalculateStack` çağrılınca buff **kaybolmamalı** (1.4 kalmalı) — eski tasarımdaki bugın regresyon testi. |
| 7 | Tengri zincir yıldırım + `PooledVFXAutoReturn` | `SimpleObjectPool` süreli iade PLANLAMAZ; VFX kendini iade etmezse her sıçrama havuz sızdırır. Ayrıca `CLAUDE.md` satır 30 player/tower diye ayrılacak (kullanıcı kararı: iki sistem kasıtlı ayrı, kule tarafına fabrika kurulmuyor). |
| 8 | Tengri asset tip göçü | 🔴 **`Tengri_Yildirim.asset.meta` dosyasını commit'e EKLE.** `DeleteAsset`+`CreateAsset` yeni GUID üretir, GUID `.meta`'da yaşar; unutulursa temiz checkout'ta kırık referans. Commit sonrası `git show HEAD:...meta \| grep guid` ile `Tengri.asset`'inkiyle karşılaştır. |
| 9 | Doğrulama + kapanış | 200 düşman soak (DoT+slow → 0), zincir VFX havuz soak, roadmap DONE + Omurga #20-#23, `.superpowers/sdd/progress.md` ledger. 10 maddelik **insan turu kullanıcıda**. |

## Çalışma kuralları

- Her görev sonunda: `refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode) → commit. Test sayısı **93'ün altına düşerse** görev başarısızdır.
- `git add -A` **KULLANMA** — `SampleScene.unity` karışıyor. Hedefli `git add` yap.
- Kullanıcı kararı (2026-07-23): **her görev bitince adversarial review**, sonra sonraki göreve geç. "Her şey çok kritik."
- CLAUDE.md zorunlu kalıpları geçerli: `proxy.TakeDamage` (asla `currentHP`), `GetEnemiesInRadius` (asla `Physics.OverlapSphere`), `SpawnFromPool` (asla `Instantiate`), static event'leri `OnDestroy`/`OnDisable`'da unsubscribe.
- `Shaman.FusionCore` saf kalır — `using UnityEngine;` yazma (asmdef bunu mekanik olarak zorlamıyor, disiplin meselesi).

## Faz 6'da şimdiye dek kapanan gerçek bug'lar

1. Oyuncu Frost aurası GPU'ya doğrudan `SetSpeedMultiplier` yazıp totem slow'unu eziyordu.
2. Aurayı `SlowTable`'a bağlamak tek başına yetmedi: tek kayıtlı model büyüklük ile ömrü birleştirdiği için sürekli yenilenen zayıf aura, güçlü kule slow'unun süresini **süresiz uzatıyordu**. `SlowTable` kanallandırıldı (`Tower` / `PlayerAura`).
