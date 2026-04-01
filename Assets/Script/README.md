# Sharkforce Script Setup Guide

Panduan ini dibuat untuk memudahkan setup prefab, scene, dan integrasi script di masa mendatang.
Fokus utamanya:

- Script apa yang wajib dipasang untuk tiap sistem
- Reference apa yang harus di-drag di Inspector
- Asset data apa yang harus dibuat
- Kapan suatu script bersifat wajib, opsional, atau hanya UI/visual

Catatan penting:

- Banyak script di project ini mengandalkan reference Inspector, bukan auto-discovery penuh.
- Jika suatu sistem tidak bekerja, cek dulu reference yang kosong di Inspector.
- Beberapa manager memakai pola singleton (`Instance`), jadi idealnya hanya ada satu per scene atau satu global instance sesuai kebutuhan.

## Struktur Folder Singkat

- `PlayerEffect/`
  Berisi logic, movement, UI, dan visual player.
- `Enemy/`
  Berisi musuh biasa, sensor, dan spawn helper.
- `Boss/Level1/`
  Berisi seluruh sistem boss level 1: health, movement, attack, cinematic, weapon, visual.
- `TrashEffect/`
  Berisi efek ScriptableObject yang bisa dipasang ke trash.
- `SystemLogic/`
  Berisi manager global seperti `GameManager`, `SoundManager`, `DialogueManager`, `TrashSpawner`, `CutscenePlayer`, `SaveSystem`.
- `Data/`
  Berisi ScriptableObject data untuk player progression, map, enemy, boss, trash, dialogue, tutorial.
- `Tutorial/`
  Berisi flow tutorial, objective, dan UI tutorial.

## 1. Setup Scene Minimum

Untuk scene gameplay normal, minimal siapkan:

- `GameManager`
- `SoundManager`
- `CameraShake`
- `ResultUI`
- `PauseMenuUI`
- `Player`
- `TrashSpawner` atau trash manual di scene

Untuk scene dengan dialog:

- `DialogueManager`
- `DialogueUI`
- `CharacterUI` kiri dan kanan
- `LocationUI`
- `DialogueLogUI`
- `CanvasGroup` dialog

Untuk scene dengan tutorial:

- `TutorialManager`
- `TutorialUI`
- `TutorialData`
- `TutorialStepOverride` bila butuh override object activation

Untuk scene boss:

- Semua komponen boss inti pada satu root boss atau sub-object sesuai kebutuhan
- `BossManager`
- `BossHealth`
- `BossMovement`
- `BossVisual`
- `BossCore`
- attack scripts yang dipakai
- UI boss (`BossHealthBarUI`)
- cinematic controller (`BossCinematic`)

## 2. Player Setup

### 2.1 Komponen inti player

Komponen yang umumnya dianggap inti:

- `Rigidbody2D`
- `Collider2D` pada root dan/atau child hitbox
- `PlayerFollowMouse`
- `PlayerDash`
- `PlayerHealth`
- `PlayerWaterPhysics`
- `PlayerKnockback`
- `PlayerStun`
- `PlayerAnimator`
- `PlayerWaterTrail`

Dependensi penting antar script:

- `PlayerHealth` membaca:
  `PlayerAnimator`, `PlayerDash`, `PlayerWaterTrail`, `PlayerFollowMouse`, `PlayerWaterPhysics`, `Rigidbody2D`, `WaterPressure`
- `PlayerDash` membaca:
  `Rigidbody2D`, `PlayerFollowMouse`, `PlayerHealth`
- `PlayerStun` membaca:
  `PlayerFollowMouse`, `PlayerHealth`, `PlayerDash`, `Rigidbody2D`

Checklist setup player:

1. Tambahkan `PlayerFollowMouse` untuk movement utama.
2. Tambahkan `PlayerDash` untuk dash dan damage ke musuh/trash.
3. Tambahkan `PlayerHealth` untuk HP, death flow, event death.
4. Tambahkan `PlayerKnockback` jika enemy/boss memberi knockback.
5. Tambahkan `PlayerStun` jika ada efek stun.
6. Tambahkan `PlayerWaterPhysics` bila player berinteraksi dengan area air.
7. Pastikan object player memiliki tag `Player`.

### 2.2 Script visual/UI player

Opsional tapi biasanya dipakai:

- `PlayerLight`
- `PlayerParticleThruster`
- `PlayerWaterSplash`
- `LowHealthEffect`
- `HealthBarUI`
- `PressureGaugeUI`
- `GameplayScoreUI`
- `ResultUI`
- `GameOverUI`

### 2.3 Upgrade player

Jika ingin sistem upgrade aktif:

- `PlayerUpgradeApplier`
- `MapProgressData`/data upgrade yang relevan
- Player harus punya `PlayerDash`, `PlayerFollowMouse`, dan `PlayerHealth`

Karena upgrade biasa memanggil:

- `PlayerDash.ApplyAttackUpgrade(...)`
- `PlayerFollowMouse.ApplySpeedUpgrade(...)`
- `PlayerHealth.ApplyDurabilityUpgrade(...)`

## 3. Trash Setup

Trash di project ini biasanya memakai:

- `DestructibleObject`
- `Rigidbody2D`
- `Collider2D`
- `SpriteRenderer`
- `TrashObjectData`

Script utama:

- [DestructibleObject](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/PlayerEffect/Logic/DestructibleObject.cs)

### 3.1 Wajib untuk prefab trash

Pada prefab trash, isi:

- `data` dengan asset `TrashObjectData`
- `spriteRenderer`
- `rb`
- `visualTransform`
- `objectCollider`

`TrashObjectData` menyimpan:

- identitas object
- skor
- rarity/spawn weight
- visual variation
- mass / impact / destroy rules
- health
- hit/destroy particles
- sink settings
- audio hit/destroy

### 3.2 Effect trash

Jika trash punya efek saat disentuh / dihancurkan / didekati:

- Buat asset `TrashEffectData`
- Isi list `effects`
- Assign ke `effectDataOverride` pada `DestructibleObject`

Trigger yang tersedia:

- `OnHit`
- `OnDestroy`
- `OnProximity`

Script effect dasar:

- [TrashEffect.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/TrashEffect/TrashEffect.cs)

Contoh effect yang tersedia:

- `DamageEffect`
- `SlowEffect`
- `PoisonEffect`
- `KnockbackEffect`
- `SpawnEffect`
- `StunEffect`
- `StealEffect`

Catatan:

- Effect umumnya menarget player.
- Effect membutuhkan `SoundManager` dan kadang `CameraShake`.
- Efek tertentu bergantung pada script player, misalnya:
  `SlowEffect` butuh `PlayerFollowMouse`,
  `StunEffect` butuh `PlayerStun`,
  `DamageEffect` butuh `PlayerHealth`.

## 4. Enemy Setup

### 4.1 Enemy data

Setiap enemy sebaiknya punya asset `EnemyObjectData`.

Isi minimal:

- `enemyId`
- `maxHealth`
- `scoreValue`
- `damageToPlayer`
- `knockbackForce`
- `knockbackDuration`
- `sfxHit`
- `sfxDeath`
- `hitParticlePrefab`
- `deathParticlePrefab`

### 4.2 CrabEnemy

Script utama:

- [CrabEnemy.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/Enemy/Crab/CrabEnemy.cs)

Komponen/field yang wajib atau sangat disarankan:

- `Rigidbody2D`
- collider untuk body/hit
- `EnemyObjectData`
- `PlayerDetector`
- `TrashDetector`
- `SpriteRenderer`
- `Transform groundCheckPoint`

Reference Inspector penting:

- `data`
- `playerDetector`
- `trashDetector`
- `spriteRenderer`
- `groundCheckPoint`
- `groundLayer`

Interaksi yang sudah didukung:

- Deteksi player melalui `PlayerDetector`
- Deteksi trash melalui `TrashDetector`
- Kena dash player melalui `PlayerDash`
- Menghancurkan trash saat tabrakan
- Memberi damage ke player melalui `PlayerHealth`
- Memberi knockback ke player melalui `PlayerKnockback`

Checklist setup crab:

1. Tambahkan `CrabEnemy`.
2. Tambahkan `PlayerDetector`.
3. Tambahkan `TrashDetector`.
4. Assign `EnemyObjectData`.
5. Pastikan ada `Rigidbody2D`.
6. Pastikan ground detection punya `groundCheckPoint` dan `groundLayer`.
7. Pastikan layer/collider player dan trash bisa terdeteksi oleh sensor dan collision.

## 5. Boss Setup

Boss level 1 dibangun dari banyak komponen yang saling terhubung.

### 5.1 Komponen inti boss

Komponen yang dianggap inti:

- `BossManager`
- `BossHealth`
- `BossMovement`
- `BossVisual`
- `BossCore`
- `BossHealthBarUI`
- `BossCinematic`

Komponen attack yang biasanya dihubungkan ke `BossManager`:

- `BossAttackAnchor`
- `BossAttackRocket`
- `BossAttackShockwave`
- `BossAttackDrone`
- `BossAttackBomb`

Komponen weapon/payload:

- `BossRocket`
- `BossBomb`
- `BossDrone`
- `AnchorChainHitbox`
- `AnchorDamage`
- `ShockwaveDamage`

### 5.2 BossManager

Script utama:

- [BossManager.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/Boss/Level1/BossManager.cs)

Field reference yang perlu diisi:

- `bossHealth`
- `bossMovement`
- `bossVisual`
- `attackAnchor`
- `attackRocket`
- `attackShockwave`
- `attackDrone`
- `bossUI`
- `bossCore`
- `bossCinematic`
- `attackBomb`
- `playerTransform`

Boss manager mengatur:

- start/pause/resume battle
- battle loop
- phase transition
- interrupt serangan
- sync dengan `PlayerHealth.onDeath`

### 5.3 BossHealth

Butuh:

- asset `BossData`

`BossData` adalah turunan `EnemyObjectData` dan menambah:

- `phase2At`
- `phase3At`

Event penting yang harus dihubungkan:

- `onPhase2`
- `onPhase3`
- `onDeath`
- `onHealthChanged`

Umumnya event ini dihubungkan ke:

- `BossManager.OnPhase2`
- `BossManager.OnPhase3`
- `BossManager.OnBossDeath`
- `BossHealthBarUI`

### 5.4 BossMovement

Tugas utama:

- patrol horizontal
- hover visual
- move to center
- proximity camera shake

Reference penting:

- `playerTransform` opsional, bisa cari otomatis via tag `Player`
- `BossVisual` biasanya ada di object yang sama

### 5.5 BossCore

Tugas utama:

- menerima dash player
- hanya vulnerable pada momen tertentu
- interrupt charge / attack boss
- knockback player saat memukul core yang belum vulnerable

Reference penting:

- `bossHealth`
- `glassShield` opsional
- `attackDrone`
- `coreSprite`
- `arrowIndicator`

BossCore sangat bergantung pada:

- `PlayerDash`
- `PlayerHealth`
- `PlayerKnockback`

### 5.6 Checklist cepat prefab/scene boss

1. Buat asset `BossData`.
2. Pasang `BossHealth` dan assign `BossData`.
3. Pasang `BossMovement`.
4. Pasang `BossVisual`.
5. Pasang `BossCore`.
6. Pasang attack scripts yang dibutuhkan.
7. Pasang `BossManager` lalu isi semua reference komponen boss.
8. Drag `playerTransform` ke `BossManager`.
9. Sambungkan event `BossHealth` ke phase/death handler.
10. Pastikan UI boss dan cinematic object ada di scene.

## 6. Spawner Setup

### 6.1 TrashSpawner

Script utama:

- [TrashSpawner.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/SystemLogic/TrashSpawner.cs)

Wajib diisi:

- `trashPrefabs`

Opsional:

- `spawnParent`
- `fixedSpawnPoints`
- pattern-specific values

Pattern yang tersedia:

- `Burst`
- `DropRandomX`
- `FixedPoints`

Prefab yang dispawn idealnya sudah berisi `DestructibleObject` + `TrashObjectData`.

Bobot spawn sekarang dipusatkan di:

- [TrashSpawnWeightTable.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/SystemLogic/TrashSpawnWeightTable.cs)

Prioritas bobot:

1. `TrashObjectData.customSpawnWeight`
2. fallback ke rarity weight di `TrashSpawner`

## 7. Dialogue Setup

Script utama:

- `DialogueManager`
- `DialogueUI`
- `CharacterUI` kiri
- `CharacterUI` kanan
- `LocationUI`
- `DialogueLogUI`
- `CanvasGroup`

Data yang dipakai:

- `DialogueScene`
- `DialogueLine`
- `CharacterData`

Checklist:

1. Tambahkan `DialogueManager`.
2. Assign semua UI reference.
3. Assign `currentScene` jika scene dialog mau auto-start.
4. Pastikan `CutscenePlayer` dan `Transition` ada jika memakai cutscene/scene transition.

## 8. Tutorial Setup

Script utama:

- `TutorialManager`
- `TutorialUI`
- `TutorialData`
- `TutorialStepOverride` opsional

Flow umum:

- `TutorialManager` membaca `TutorialData.steps`
- `TutorialUI` menampilkan panel/objective
- script lain melapor ke manager lewat:
  `ReportDash`, `ReportDestroyObject`, `ReportDestroyById`, `ReportCollectItem`, `ReportEnterWater`, `ReportEnterZone`, `ReportCustomObjective`

Jika objective bertipe target object atau trigger zone, gunakan:

- `ObjectiveTarget`

Checklist:

1. Tambahkan `TutorialManager`.
2. Assign `tutorialData`.
3. Assign `tutorialUI`.
4. Assign `stepOverride` jika perlu aktivasi object per-step.
5. Pastikan scene punya player yang sudah siap sebelum tutorial mulai.

## 9. System Managers

### GameManager

Tanggung jawab:

- session tracking
- score/trash/objective progress
- scene-type handling
- archive discovery/defeat sync

Pastikan hanya ada satu `GameManager` aktif.

### SoundManager

Dipakai hampir semua sistem:

- player dash
- enemy hit/death
- trash effects
- boss attack
- dialogue music

Jika audio tidak jalan, cek dulu apakah `SoundManager.Instance` ada.

### CameraShake

Dipakai oleh:

- player death
- boss movement/attack
- trash hit/impact
- enemy/boss feedback

### SaveSystem

Dipakai untuk:

- progress map
- archive progress
- bool flag / route flag

Helper JSON sekarang ada di:

- [JsonFileStorage.cs](/D:/GAMES/UnityGame/Sharkforce-CC/Assets/Script/SystemLogic/JsonFileStorage.cs)

## 10. Data Asset yang Umum Dipakai

Biasanya asset berikut perlu dibuat di project:

- `GameData`
- `MapProgressData`
- `LevelData`
- `TrashObjectData`
- `TrashEffectData`
- `EnemyObjectData`
- `BossData`
- `DialogueScene`
- `TutorialData`

Rule praktis:

- Object gameplay hampir selalu lebih stabil kalau semua angka penting ditaruh di ScriptableObject data.
- Prefab sebaiknya hanya menyimpan wiring/reference lokal, bukan balancing utama.

## 11. Checklist Debug Cepat

Kalau suatu sistem tidak jalan, cek urutan ini:

1. Apakah reference Inspector sudah terisi?
2. Apakah object data ScriptableObject sudah di-assign?
3. Apakah singleton yang dibutuhkan ada di scene?
4. Apakah tag/layer cocok dengan yang dicari script?
5. Apakah collider dan Rigidbody2D sudah sesuai?
6. Apakah event Unity sudah dihubungkan?

Contoh masalah umum:

- Enemy tidak menyerang:
  cek `PlayerDetector`, `PlayerHealth`, radius, dan layer/collider.
- Trash tidak bisa dihancurkan:
  cek `DestructibleObject`, `TrashObjectData`, collider, dan `PlayerDash`.
- Boss tidak masuk fase:
  cek `BossHealth`, `BossData`, event `onPhase2/onPhase3`.
- Dialog tidak muncul:
  cek `DialogueManager` UI references dan `CanvasGroup`.
- Tutorial berhenti:
  cek objective report dipanggil oleh script lain atau target object.

## 12. Rekomendasi Penambahan Fitur Baru

Kalau menambah sistem baru, ikuti pola ini:

- Data angka/balancing simpan di `Data/` sebagai ScriptableObject
- Logic runtime simpan di folder fitur yang relevan
- UI/visual pisahkan dari logic bila mulai membesar
- Jika class mulai terlalu besar, pecah dengan helper atau `partial` berdasarkan tanggung jawab

Rekomendasi naming:

- `XData` untuk ScriptableObject data
- `XManager` untuk orkestrasi sistem
- `XUI` untuk canvas/panel/tampilan
- `XEffect` untuk efek gameplay
- `XDetector` untuk sensor/radius check
- `XHandler` untuk state helper atau logic temporer

