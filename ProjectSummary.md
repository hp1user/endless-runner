# Endless Runner Project Summary & Master Reference

This document serves as the master technical blueprint and living knowledge base for the **Endless Runner** project. It is structured to provide full architectural and gameplay context for developers and AI programming assistants resuming work across sessions.

---

## 📌 Quick Orientation for AI Assistants (Session Resume Guide)
> **If starting a new session or after a chat history reset:**
> 1. Read **Section 9 (Current Active Focus & Work in Progress)** below to immediately know what is currently being worked on.
> 2. Read the latest entries in [`DailyWorkReport.md`](file:///DailyWorkReport.md) for detailed day-by-day implementation notes.
> 3. Main scene: `Assets/Scenes/GameView_EndlessRunner.unity`.
> 4. Key singletons: `GameManager.Instance`, `PlayerController.Instance`, `LevelManager.Instance`, `UIManager.Instance`, `PoolManager.Instance`, `WeaponDatabase.Instance`.

---

## 1. Project Overview & Core Gameplay Loop
- **Genre:** 3D Sci-Fi / Cyberpunk Endless Runner + Shooter hybrid with Roguelike card upgrade progression.
- **Orientation & Camera:** Portrait (9:16 aspect, 1080x1920 reference). Standard Front Camera (`Cam`) is set at `Z = 10.5m, Y = 2.20m, Pitch = 5.5°, FOV = 56°` with seamless Cinemachine flipping to Boss Back Camera (`Cam_1`) during boss encounters.
- **Lanes:** 3-lane highway (`X = -2.0m, 0.0m, +2.0m`) with smooth ease-in/ease-out lane transition damping and responsive dodging.
- **Combat:** Multi-weapon shooting with raycast/spherecast detection, magazine reloading, touch/hold auto-fire, and skills/ultimates.
- **Wave Progression:** Enemies spawn according to level quotas (`GameManager.Instance.GetRequiredKillsForCurrentLevel()`). Clearing quotas advances levels, triggers card upgrade selection popups, and initiates boss encounters every 5 or 10 levels.

---

## 2. Weapon System & Modular Weapon Wheel
- **Architecture:** ScriptableObject-based weapons (`WeaponData.cs` stored in `Assets/Resources/Weapons/`). Master list managed by `WeaponDatabase.cs` Singleton.
- **Weapon Categories:** Pistol, Assault Rifle, Shotgun, SMG, Sniper, Heavy/LMG/Minigun, Rocket Launcher, Grenade.
- **Weapon Wheel Toolkit (`WeaponWheelToolkitManager.cs`):**
  - Built with modern UI Toolkit (`WeaponWheel.uxml`, `WeaponWheel.uss`).
  - Uses modular 1024x1024 sprite sheet (`Assets/UI/Sprite/WeaponWheel/`) divided into 6 distinct sectors (4 weapon slots + Skill + Ultimate) and center plate.
  - Slices highlight dynamically on touch or mouse hover.
  - **Dynamic Pickup & Wheel Activation:** Unacquired weapons remain hidden until collected via drops or unlocked via cards (`PlayerController.ApplyWeaponPickup()`, `PlayerController.UnlockWeapon()`).
  - Center hub displays weapon name, category, and real-time ammo counter.
  - Long-press (0.35s) on character or dedicated hotkeys open the wheel.
- **Droppable Weapons Suite (`LootManager.cs`):**
  - Complete drop prefab collection in `Assets/Prefabs/Items/Weapon/`: `AR.prefab` (M4), `Weapon_SMG.prefab` (smg1), `Weapon_Shotgun.prefab` (shotgun1), `Weapon_Sniper.prefab` (AWM), `Weapon_RPG.prefab` (GrandeLauncher), `Weapon_Minigun.prefab` (machineGun), `Weapon_Grenade.prefab` (Grenade).
  - Configured into `LootManager.weaponLootPool`. Collecting an already-owned weapon automatically converts into 2 magazines of reserve ammo.
- **Weapon Unlock Upgrade Cards & Boss-Exclusive Drops:**
  - Dedicated cards in `Assets/ScriptableObjects/Cards/`: `WeaponUnlock_Sniper` (Rare), `WeaponUnlock_Minigun` (Epic), `WeaponUnlock_RPG` (Legendary).
  - **Boss-Exclusive Drop Logic (`bossDropPool`):** Weapon unlock cards are completely removed from `allAvailableCards` to ensure regular level-ups only roll stat progression. They drop exclusively from Boss defeats via weighted chance (`GetWeightedBossDrop()`: Legendary RPG weight 4, Epic Minigun weight 10, Rare Sniper weight 25).
  - **Smart Unowned Prioritization:** If a player already owns a weapon, `GetWeightedBossDrop()` prioritizes unowned rare weapons/boss cards.
  - Unlocking grants the weapon directly into the weapon wheel with 2 full magazines of starting reserve ammo.
- **Smart Ammo Drop System:**
  - Supply crates dynamically inspect the player's owned weapons (`PlayerController.Instance.GetOwnedWeaponCategories()`).
  - Only ammo matching weapons currently in the player's Weapon Wheel will drop (`Ammo_AR`, `Ammo_SMG`, `Ammo_Shotgun`, `Ammo_Sniper`, `Ammo_Rocket`, `Ammo_Minigun`, `Ammo_Grenade`).
  - **Pistol Ammo Exclusion:** Pistol ammo is explicitly excluded from crate drops until pistol variants are introduced.
  - Consumable `Armor.prefab` (+25 armor) and `Health.prefab` drop from item loot pools.

---

## 3. Level Generation & Highway Chunks
- **Chunk System (`LevelManager.cs`, `ProceduralChunk.cs`):**
  - Chunks scroll along Z axis using constant pooled recycling (`PoolManager.cs`).
  - Active screen typically holds 3 chunks (Chunk 0 under player, Chunk 1 ahead, Chunk 2 at horizon).
  - 20 procedural highway chunk prefabs (`HighwayProcedural_Chunk_1` through `20`) configured via `New Highway Profile.asset`.
  - High-performance animated props and crowds powered by Vertex Animation Textures (`VATBakerWindow.cs`, `VATInstanceController.cs`).

---

## 4. Boss Battles & Road Chunk Arena Fallback
- **Multi-Part Boss Destruction (`BossBodyPart.cs`, `EnemyController.cs`):**
  - Total 1000 HP distributed across Head (600 HP), Left Leg (200 HP), and Right Leg (200 HP).
  - Progressive crippling: Breaking 1 leg slows boss to 75% speed; breaking both legs slows to 40% speed with heavy crawl locomotion without killing the boss.
  - Boss reaches the player triggers lethal contact damage.
- **Road Chunk Boss Arena (`LevelManager.cs`):**
  - When boss transition starts, the game uses regular road chunks (`currentTheme.chunkVariants`) as the combat arena instead of requiring a separate 3D bridge model.
  - Controlled via `useRoadChunksForBridge = true` on `LevelManager.cs`.
  - Cinematic 15-second approach run along the road builds anticipation before the 180° camera flip and boss spawn occur.
  - When the boss is defeated, regular road generation seamlessly resumes.
  - Optional `customBossRoadChunk` slot available on `LevelManager` if a dedicated flat chunk is preferred.
  - When a final 3D bridge model is created, it can simply be plugged into `transitionBridge` on `LevelThemeData` and `useRoadChunksForBridge` toggled to `false`.

---

## 5. Sci-Fi HUD Architecture (Side Wings HUD)
- **Builder Tool:** `SciFiHUDBuilder.cs` in `Assets/Scripts/Editor/HUD/` creates and wires the entire Canvas UI.
- **Compact 80px Dock Dimensions:** Reduced dock width from 110px to **80px** (`dockWidth: 80` in `Default_SciFi_Cyan.asset`), centered around $X = 40\text{px}$ with a sleek 24px track, leaving maximal field-of-view for runner gameplay.
- **Wuthering Waves Single Overlapping Bar System (Updated 2026-10-29):**
  - **Left Dock (Vitals):**
    - Single centered vertical track (24px width).
    - **Base Layer:** Solid Health Bar Fill (**Rich Grounded Emerald Green `#27AE60`**, 100% opaque, 16px inner width) + Health Ghost Damage Lag (`#C0392B`).
    - **Overlapping Layer:** Translucent Armor Bar Fill (**Tactical Sapphire Blue `#3182CE`**, **20% alpha**, full 24px width) allowing the emerald green health bar below to clearly show through while visibly framing and overlapping it.
    - **Dynamic Armor Frame (Border Highlight):** Sliced 9-slice bracket (`Armor_Frame`, `HUD_Bar_Bracket.png`) with a clean 2px steel-blue border (`#4A90E2`) that dynamically tracks fill height via `UIManager.UpdateCapPosition()`, framing the active shield section just like Wuthering Waves.
    - **Dynamic Armor Cap:** Clean steel-blue horizontal cap indicator (`Armor_Cap`, 26px width x 4px height, `#6BA4E8`) marking the shield boundary.
    - Symmetrical `Icon_Heart` (emerald green) and `Icon_Shield` (tactical blue) above; dual numbers (`100` HP in green, `100` Armor in blue) below.
  - **Right Dock (Ammo):**
    - Single centered vertical track (24px width).
    - **Base Layer:** Max / Reserve Ammo Fill (**Grounded Dark Bronze Amber `#8C4F1A`**, 16px inner width).
    - **Overlapping Layer:** Translucent Magazine Ammo Fill (**Warm Golden Brass `#D4973B`**, **20% alpha**, full 24px width) allowing the darker bronze reserve bar below to remain visible.
    - **Dynamic Ammo Frame (Border Highlight):** Sliced 9-slice bracket (`Ammo_Frame`, `HUD_Bar_Bracket.png`) with a clean 2px brass border (`#D4973B`) dynamically resizing to loaded bullet height.
    - **Dynamic Ammo Cap:** Clean brass horizontal cap indicator (`Ammo_Cap`, 26px width x 4px height) tracking remaining magazine rounds.
    - Symmetrical `Icon_Bullet` and `Icon_Reserve` (warm brass) above; dual numbers (`30` Mag in pure white `#FFFFFF`, `120` Reserve in warm brass `#D4973B`) below.
- **Dock Finish & De-Neonized Metallic Borders:**
  - Dock background panels (`HUD_Vertical_Dock_Left.png`, `HUD_Vertical_Dock_Right.png`) upgraded to matte charcoal slate chassis with **refined metallic cool-steel borders (`#6A7B90` / `[95, 110, 128]`)**, completely eliminating fluorescent neon glare on the dock perimeters.
  - Vitals header matched to clean metallic slate (`#B3C7DC`), Ammo header matched to warm bronze-slate (`#D1B899`).
- **Safety Backups:**
  - Script backups: `SciFiHUDBuilder.cs.backup2`, `UIManager.cs.backup2`, `Default_SciFi_Cyan.asset.backup2`.
  - Sprite backups: `HUD_Vertical_Dock_Left.png.backup`, `HUD_Vertical_Dock_Right.png.backup`.
  - Scene GameObject backup: `SideWings_HUD_4Bars_Backup` preserved inactive in `GameView_EndlessRunner.unity`.

---

## 6. Roguelike Card Upgrades & Skills
- **Upgrade System (`UpgradeManager.cs`, `UpgradeCard.cs`, `UpgradeCardUI.cs`):**
  - Card rarities: Common, Uncommon, Rare, Epic, Legendary (`CardRarityDatabase.cs`).
  - Stat bonuses: Damage Multiplier, Max HP, Armor capacity, Movement Speed, Reload Speed, Fire Rate, Weapon Unlocks, and **Armor Per Kill (`ArmorPerKill`)**.
  - **Armor-Gain Upgrade Cards:**
    - `Armor Siphon.asset` (**Rare**): Grants **+2 Armor per enemy kill**.
    - `Armor Matrix.asset` (**Epic**): Grants **+5 Armor per enemy kill** (also available in `bossDropPool`).
  - **Weapon Unlock Cards (Boss-Exclusive Drops):**
    - Unlocks rare weapons (Sniper, Minigun, RPG) directly into the weapon wheel with starting ammo.
    - Excluded from `allAvailableCards` and housed exclusively in `bossDropPool` with weighted drop chances and duplicate prevention.
  - Level-up triggers a modal 3-card selection popup (`CardsPanel`).
- **Skills & Ultimates:**
  - Buff abilities (e.g. Rapid Fire, Shields) and area damage ultimates (e.g. AOE blast with multi-collider deduplication preventing boss multi-hit exploits).
  - Enemy kills invoke `GameManager.OnEnemyKilled`, rewarding armor-on-kill and charging player ultimate meters even during boss fights.

---

## 7. Controls & Input Architecture
- **Touch Manager (`TouchManager.cs`):**
  - Full touch, swipe, and mouse support via Unity Input System.
  - Left/Right swipe: Immediate lane change (usable while shooting without cooldown locks).
  - Up swipe: Manual reload.
  - Tap / Short touch: Single-tap precision fire (1 bullet per tap for semi/burst/AR).
  - Hold (> 0.22s): Full-auto continuous fire.
  - Long-press on character (0.35s): Opens Weapon Wheel.
  - Swipes starting on the character model are prioritized as lane gestures rather than wheel triggers.
  - HUD elements are set to `raycastTarget = false` (`UIManager.MakeHUDClickThrough()`) so UI frames never block touch input.

---

## 8. Custom Editor Tools Suite
- **HUD Studio (`HUDStudioWindow.cs`):** Live theming, palette swaps, and dimension tuning for Sci-Fi HUD profiles (`HUDThemeProfile.cs`).
- **Data Manager Window (`DataManagerWindow.cs`):** UI Toolkit visual editor for Cards, Weapons, and Enemy/Boss databases.
- **Procedural Chunk Studio (`ProceduralChunkEditorWindow.cs`):** Visual generator and obstacle previewer for highway layouts.
- **Character Studio (`CharacterStudioWindow.cs`):** In-editor runner character customization and stats configuration.
- **VAT Baker (`VATBakerWindow.cs`):** Vertex animation texture generator for crowd meshes.
- **Sprite Customizer (`WeaponWheelSpriteCustomizerWindow.cs`):** Fast icon and sprite swapping for weapon wheel segments.
- **Boss Checkpoint System (`BossCheckpointSystem.cs`):** Instant play-mode jump to Level 5 or Level 10 boss fights with pre-granted cards, weapons, and ammo.

---

## 9. Current Active Focus & Work in Progress
- **Latest Work Done (2026-10-29):**
  1. Converted bridge requirement to use procedural **road chunks for boss battles** (`LevelManager.cs`).
  2. Overhauled HUD from 4 separate bars to **2 single overlapping bars** (Health base + Armor overlay; Reserve base + Mag ammo overlay).
  3. Reduced dock width to **80px** flush against screen edges.
  4. Implemented **Wuthering Waves style 20% alpha overlays** with wider 24px top bars wrapping around 16px inner base bars.
  5. Added **dynamic 9-sliced border highlight frames (`Armor_Frame`, `Ammo_Frame`)** and cap bloom lines resizing in real-time with fill ratios.
  6. **Grounded Normal Colors Overhaul**: Eliminated all loud fluorescent/neon glare:
     - Dock borders converted from neon cyan/orange to **sleek metallic cool-steel borders (`#6A7B90`)** over matte charcoal chassis.
     - Health shifted from radioactive neon lime to **rich grounded Emerald Green (`#27AE60`)**.
     - Armor shifted from electric neon cyan to **tactical Sapphire Blue (`#3182CE`)** with steel-blue frame (`#4A90E2`).
     - Ammo shifted to **warm natural Golden Brass (`#D4973B`)** and **grounded Bronze Amber (`#8C4F1A`)**.
  7. Created complete safety backups (script files, sprites, and in-scene `SideWings_HUD_4Bars_Backup`).
  8. **First Test Gameplay Systems Implemented**:
     - **Armor Gain on Kill**: Added `ArmorPerKill` upgrade type, wired `PlayerController` and `GameManager`, created `Armor Siphon` (+2 Rare) and `Armor Matrix` (+5 Epic).
     - **Universal Droppable Weapons Suite**: Created drop prefabs for all 7 weapons in `weaponLootPool` (SMG, Shotgun, Sniper, RPG, Minigun, Grenade, AR) with starting ammo conversion on duplicates.
     - **Smart Ammo Drops**: `LootManager` filters dynamic drops to match weapons currently owned in the player's Weapon Wheel. Explicitly excluded pistol ammo drops. Created consumable `Armor.prefab` (+25 armor) for item drops.
  9. **Boss-Exclusive Rare Weapon Drops & Weighted Chance**:
     - Removed weapon unlock cards from `allAvailableCards` so normal level-up progression never drops weapons.
     - Configured `UpgradeManager.bossDropPool` with `WeaponUnlock_Sniper` (Rare, wt 25), `WeaponUnlock_Minigun` (Epic, wt 10), `WeaponUnlock_RPG` (Legendary, wt 4), and `Armor Matrix` (Epic, wt 10).
     - Enhanced `DrawCards()` with duplicate card prevention in 3-card hand and smart unowned weapon prioritization.
  10. **Loot Crate Movement & Reliable Ammo Collection Overhaul**:
     - Fixed weapon supply crates frozen at the horizon (Z = -20) by standardizing all 6 weapon prefabs (Weapon_SMG, Weapon_Shotgun, Weapon_Sniper, Weapon_RPG, Weapon_Minigun, Weapon_Grenade) to have LootItem and BoxCollider directly on the root GameObject matching AR.prefab.
     - Synchronized LootItem.Update() speed dynamically with LevelManager.Instance track speed (worldMoveSpeed = 15f, transitionSpeed = 4.5f) so crates travel synchronously with the road down towards the player.
     - Fixed ammo pickup failures by expanding BoxCollider triggers on all 7 ammo prefabs to 2.0m x 2.0m x 1.0m (centered at Y = 1.0m), eliminating vertical misses and fast-frame tunneling.
     - Hardened LootItem.OnTriggerEnter with deep parent/root player checks and added OnEnable() { isCollected = false; } for clean pool reactivation.
  11. **Refined Drop Pools**: Removed RPG and Grenade from LootManager.weaponLootPool and UpgradeManager.bossDropPool for focused test gameplay (AR, SMG, Shotgun, Sniper, Minigun).
  12. **Option C (Direct Slot Replacement System) Implemented**:
     - Standardized 4 active weapon wheel slots: Slot 1 (Pistol), Slot 2 (Rifle/SMG/Sniper), Slot 3 (Shotgun), Slot 4 (Heavy: Minigun/RPG/Grenade).
     - When receiving a new weapon for an occupied slot, it cleanly replaces the existing weapon in that slot (with 2 full magazines of starting ammo), updates the weapon wheel, and equips the new gun.
     - Aligned keyboard hotkeys 1-4 directly to Slots 1-4 via SwitchToSlot().
  13. Maintained master documentation in ProjectSummary.md and DailyWorkReport.md.
  14. **Bug Death Splash & Hit VFX System + Tool Integration (2026-11-13)**:
     - Imported ToonLiquids VFX suite into `Assets/GabrielAguiarProductions/` with VFX Graph and Shader Graph enabled in `Packages/manifest.json`.
     - Pruned unused assets from ~180MB down to 3MB keeping strictly required dependencies.
     - Duplicated `v2`, `v3`, `v4`, and `v5` into 25% smaller `_Small` variants for regular Beetle, Bug, and minion swarms, while preserving full-size VFX for the Bug Boss.
     - Beetle / Fly Bug Death Splash: `vfx_RadioactiveWaste_Burst_v2_Small.prefab` & `v3_Small.prefab` (50/50 alternating variants).
     - Ground Bug Death Splash: `vfx_RadioactiveWaste_Burst_v4_Small.prefab`.
     - Hit Effect for bugs: `vfx_RadioactiveWaste_Burst_v5_Small.prefab`; Boss Hit Effect: full-size `v5.prefab`.
     - Synchronized ground splash & corpse movement with highway track speed (`VFXTrackMover.cs`, Local Space VFX Graph simulation) so decals and defeated bugs travel backwards seamlessly with the road and exit behind the camera.
     - Overhauled Bug Boss 2-lane acid spit attack (`BossProjectile.cs`, `Assets/Prefabs/VFX/Boss_AcidOrb.prefab`) using ToonLiquids `vfx_RadioactiveWaste_Loop_v1` with slowed-down dripping droplets, flat ground liquid puddles laying on the road, and pure organic volume-preserving liquid wobble without artificial mesh satellites or flat billboard quads.
     - Created `BossAcidOrbPrefabBuilder.cs` editor builder under `VFX.EditorTool` and resolved `Editor` namespace collision in `LootItemEditor.cs`.
     - Updated `DataManagerWindow.cs` with **"VFX & Combat Effects"** inspector section for configuring enemy Death VFX, Variants, Hit VFX, and pool lifetimes.
  15. **Player Ultimate AoE Attack (Cyber-EMP Radial Energy Discharge) VFX (2026-11-13)**:
     - Imported Electric Orbs VFX suite into `Assets/GabrielAguiarProductions/` with electric shaders and VFX Graphs.
     - Built `Assets/Prefabs/VFX/PlayerUltimate_EMP.prefab` (and `Assets/Resources/PlayerUltimate_EMP.prefab`) configured to scale across a 10m blast radius covering all 3 highway lanes with 50 radial lightning arcs, energetic purple/blue sizzle sparks, and central high-energy flash.
     - Created `EMPFlashLight.cs` adding dynamic point light flash illumination (`#00E5FF`, range 15m) that ramps smoothly down over 0.5s.
     - Assigned `PlayerUltimate_EMP.prefab` to `AOE.asset` (`visualEffectPrefab`) with `effectDuration = 2.0s` and `EMPScaleGrowth.cs` driving a 1.2s gradual expansion.
     - Provided `PlayerUltimatePrefabBuilder.cs` under `[MenuItem("Tools/VFX/Build or Rebuild Player Ultimate EMP Prefab")]` for repeatable automated configuration.
  16. **Weapon Archetypes Overhaul: Shotgun Multi-Target, Sniper Pierce, and Responsive Auto-Fire (2026-11-13)**:
     - Fixed automatic weapon firing delay in `PlayerController.cs` so SMG, AR, and LMG engage continuous fire instantly when holding down trigger/touch without awkward hold stutter pauses.
     - Implemented **Sniper Piercing Damage**: Sniper bullets (`isPiercing = true`) penetrate all enemies and boss parts in a straight line using `Physics.RaycastAll`, dealing 260 damage to each target penetrated.
     - Implemented **Shotgun Multi-Target Spread**: Fires 8 pellets across an 8-degree cone (`pelletCount = 8`, `spreadAngle = 8f`), allowing widespread damage across lanes and localized part damage on the Bug Boss.
     - Rebalanced weapon stats & magazines across `Assets/Resources/Weapons/`:
       - SMG: 40 mag, 16 damage, 18 fire rate (Auto).
       - LMG / Minigun: 80 mag, 24 damage, 16 fire rate (Auto, fixed from Single).
       - Shotgun: 8 mag, 22 damage/pellet (8 pellets = 176 point-blank), 1.8 fire rate.
       - Sniper: 5 mag, 260 piercing damage, 1.2 fire rate.
     - Updated supply crate ammo drop quantities (`Ammo_SMG: 60`, `Ammo_Minigun: 80`).
  17. **Upgrade Cards Descriptions & Stat Normalization (2026-11-13)**:
     - Populated all remaining cards in `Assets/ScriptableObjects/Cards/` with concise, informative in-game descriptions and aligned upgrade values (e.g. Damage Boost +10%/+20%, Vitality Boost +10/+15/+25 HP, Swift Reflexes +10%/+25% lane change speed).
  18. **Boss Health Scaling (+70%) & Weapon Damage Nerf (2026-11-13)**:
     - Scaled Bug Boss health from 1000 HP to **1700 HP** (+70% increase): Head **1000 HP** (was 600), Left Leg **350 HP** (was 200), Right Leg **350 HP** (was 200).
     - Nerfed weapon damage to prevent chunking/melting: Sniper (110, was 250), LMG (12, was 24), Shotgun (11/pellet = 88 max, was 22/pellet = 176), SMG (10, was 16), AR (14, was 22), Pistol (12, was 18).
  19. **Heavy/Power Weapon Rarity Overhaul (Shotgun, Sniper, Minigun) (2026-11-13)**:
     - Addressed heavy weapon saturation and boss melting by transitioning Shotgun, Sniper, and Minigun into rare drops across all loot pathways.
     - **Weighted Weapon Drops (`LootManager.cs`)**:
       - Restored weapon crate drop chance to `59.4%` so weapon crates drop frequently as before.
       - Implemented weighted weapon selection: Standard weapons (`AR: 50`, `SMG: 50`) make up **87.8% of all weapon crates** (~52% of all crate drops overall). Power weapons are rare (`Shotgun: 8`, `Sniper: 4`, `Minigun: 2`). Minigun is now ~1.75% of weapon crates (~1% of all crates).
     - **Smart Ammo Drop Weighting (`LootManager.cs`)**:
       - Health and Armor: weight 30; Standard ammo (AR, SMG): weight 30.
       - Heavy ammo drops are weighted down (Shotgun: 10, Sniper: 6, Minigun: 5) so players cannot stockpile huge heavy ammo reserves.
     - **Ammo Acquisition Limits (`PlayerController.cs`)**:
       - Duplicate weapon pickups convert into 1 magazine of ammo for heavy weapons instead of 2 magazines.
       - Initial weapon unlock starting reserve ammo is 1 magazine for heavy weapons instead of 2 magazines.
     - **Upgrade Card Rarities (`UpgradeCard` & `Cards/*.asset`)**:
       - Shotgun: **Rare** (Rarity: 2).
       - Sniper: **Epic** (Rarity: 3) with Epic frame and purple styling.
       - Minigun: **Legendary** (Rarity: 4) with Legendary frame and gold styling.
       - Directly integrates with `UpgradeManager`'s rarity-weighted level up and boss reward pools.
      - **Damage Multiplier Rebalance & Card Normalization**:
        - Rebalanced disproportionate damage cards (`Dead Mans Switch`: +30% was +150%; `Tactical Severance`: +20% was +40%; `Singularity Chambers`: +15% was +25%).
        - Added strict `damageMultiplier = 1.0f` reset to `PlayerController.InitializeStats()`.
        - Capped checkpoint test cards to 2-5 to prevent stat bloat during test jumps.
   20. **Configurable Enemy Damage Reduction System (Boss & Elite Resistance) (2026-11-13)**:
      - Implemented configurable `damageReduction` percentage (0-100%) in `EnemyDatabase.cs`, `EnemyController.cs`, and `BossBodyPart.cs`.
      - Incoming bullet and skill damage scales via $\text{damage} \times (1 - \frac{\text{damageReduction}}{100})$.
      - **Boss**: Default `40%` reduction ($14 \rightarrow 8.4$, $34 \rightarrow 20.4$).
      - **Elite**: Default `20%` reduction.
      - **Standard**: `0%` reduction.
      - **Data Manager Tool**: Integrated an interactive `Damage Reduction (%)` slider with float field into `DataManagerWindow.cs` under Combat Stats, with auto-default assignment on Category switch and live preview display.
   21. **Advanced Mesh-Based Boss Acid Spit (2026-11-14)**:
      - New `Assets/VFX/AcidSpitAdvanced/` effect replaces the live boss projectile path while preserving the original Boss_AcidOrb prefabs.
      - Opaque custom URP HLSL, generated 352-triangle liquid droplet, animated mesh trail, mesh splash and bubbling residue; no VFX Graph/compute dependencies.
      - Modular swept-collision controller, bounded pools, optional raycast-gated ground-skimming; existing two-lane attack and supplied damage preserved.
      - Isolated test scene plus actual boss Main Camera portrait flight/splash inspection completed. Collision/lifecycle/skimming/pool-limit validation passed. Android device performance and player build remain unverified.
      - Details: `Assets/VFX/AcidSpitAdvanced/README.md`; evidence: `Captures/AcidSpitAdvanced/`.
   22. **3D Weapon Models & Color-Coded Ammo Visual Overhaul (2026-11-27)**:
      - Replaced generic flat crate drop models with the **actual 3D weapon models** corresponding to the gun being dropped (Assault Rifle M4, SMG, Shotgun, Sniper AWM, Minigun/LMG, RPG, Grenade Launcher).
      - Replaced primitive cube ammo drops with the military **Ammo Box (`AmmoBoxLarge`)** model featuring **category-specific color tinting** (Teal AR, Blue SMG, Orange Shotgun, Purple Sniper, Gold Minigun, Red Rocket, Green Grenade, Silver Pistol).
      - Added smooth continuous 3D rotation ($60^\circ/\text{s}$ for weapons, $45^\circ/\text{s}$ for ammo) and vertical hovering bob animation in `LootItem.cs`.
      - Expanded collision triggers ($2.5\text{m} \times 2.5\text{m}$ for weapons, $2.0\text{m} \times 2.0\text{m}$ for ammo) for effortless highway collection and verified track speed synchronization ($15\text{ m/s}$).
      - Preserved exact prefab root GameObject fileIDs matching scene bindings in `GameView_EndlessRunner.unity`, ensuring `LootManager`'s weapon and ammo pools resolve without missing object references.
   23. **Toon-Style Ammo Boxes Integration & Scale Tuning (2026-11-27)**:
      - Replaced small/flat ammo drops with the newly imported **Toon Style Ammo Boxes** (`Assets/3d/Weapons/ammo-boxes-toon-style/`).
      - Scaled the visual models to **7x scale** (`localScale = (7, 7, 7)`) elevated at $Y = 0.85\text{m}$ with a generous $5.0\text{m} \times 4.0\text{m} \times 5.0\text{m}$ trigger collider for prominent visibility from afar at high gameplay speeds.
      - Reverted weapon drops back to standard **1x normal scale** (`localScale = (1, 1, 1)`).
      - Assigned category-specific hand-painted toon textures (`lambert1_Base_Color*.png`) to URP Lit materials: Teal (AR), Green (SMG), Purple (Shotgun), Yellow (Pistol/Sniper), and Red (Minigun/Rocket/Grenade).
      - Rebuilt all 8 ammo drop prefabs using direct, native Unity `MeshFilter`/`MeshRenderer` linking directly to box sub-meshes inside `Ammo Boxes.fbx` while strictly preserving scene root fileIDs for 100% collision and spawning integrity.
      - **Data Manager Integration**: Added a dedicated **Loot & Drops** tab to `DataManagerWindow.cs` (`Tools > Endless Runner > Data Manager`), enabling one-stop visual scaling, spin/bob animation tuning, trigger collider sizing, and drop stat adjustments directly in the editor.
   24. **Ammo Visual Scale (25x) & BoxCollider Standardization (2026-11-27)**:
      - Standardized visual model scale to **(25, 25, 25)** across all 8 toon ammo drop prefabs (Ammo_AR, Ammo_Grenade, Ammo_Minigun, Ammo_Pistol, Ammo_Rocket, Ammo_Shotgun, Ammo_SMG, Ammo_Sniper) for high arcade visual presence.
      - Standardized trigger BoxCollider to Size: (0.5, 0.5, 0.5) and Center: (0, 1.8, 0) with IsTrigger: true.
      - **Project Window Cleanup**: Identified and resolved duplicate .prefab items shown with white document icons in Unity's Project view. Relocated all .backup files from Assets/ into _ProjectBackups/ outside the asset pipeline, ensuring Unity only imports and displays native prefab assets. Updated .gitignore accordingly.
   25. **Loot & Drop Pickup Sound Effects Suite (2026-11-30)**:
      - Implemented 4 custom, high-clarity 16-bit 44.1kHz sound effects for pickups (Assets/Audio/SFX/Pickups/):
        - Pickup_Ammo.wav: Crisp metallic dual-clink & ammo shell rattling sound for Ammo Box collection.
        - Pickup_Weapon.wav: Heavy mechanical weapon cock and energetic sci-fi unlock power chime for Weapon drops.
        - Pickup_Health.wav: Warm, uplifting major-arpeggio harmonic shimmer for Health pack healing.
        - Pickup_Armor.wav: High-tech electromagnetic forcefield pulse with metallic resonance for Armor pack recharge.
      - **System Architecture**: Added LootSoundType enum in AudioEnums.cs, sound fields and GetLootSound resolver in AudioDatabase.cs, PlayLootSound(LootSoundType, Vector3) in AudioManager.cs with subtle pitch randomization (.96 - 1.04$) to avoid repetition fatigue, and auto-playback in LootItem.cs.
      - **Tooling Support**: Integrated audio clip controls with ▶ Test SFX playback buttons into both the **Audio & Sound System** and **Loot & Drops** tabs of DataManagerWindow.cs (Tools > Endless Runner > Data Manager), plus custom sound override in LootItemEditor.cs.
   26. **Category-Specific Weapon Fire & Complete UI Audio Suite (2026-11-30)**:
      - **Weapon Audio Suite (Assets/Audio/SFX/Weapons/)**:
        - Synthesized and assigned dedicated, category-authentic gunshot audio for all weapons: Fire_Pistol.wav (punchy 9mm/.50 crack), Fire_Shotgun.wav (heavy 12-gauge scatter blast + pump), Fire_SMG.wav (rapid-fire cycle chatter), Fire_Sniper.wav (thunderous high-caliber crack + whip + reverb), Fire_Minigun.wav (rotary cyclic Gatling thump), Fire_Rocket.wav (ignition pop + roaring rocket propellant roar), and Fire_Grenade.wav (hollow 40mm launch tube thump).
        - Added universal handling sounds: Weapon_EmptyClick.wav (dry mechanical hammer strike) and Weapon_Equip.wav (crisp slide rack and draw sound).
        - Updated WeaponData.cs, all 8 weapon assets in Assets/Resources/Weapons/, and AudioDatabase.asset weapon profiles.
        - Integrated WeaponSoundType.Equip on weapon switch and rate-limited WeaponSoundType.EmptyClick on empty trigger pull in PlayerController.cs.
      - **Full UI Audio Suite (Assets/Audio/SFX/UI/)**:
        - Created and mapped 8 tactile sci-fi sound effects: UI_ButtonClick.wav, UI_CardPopup.wav, UI_CardClick.wav, UI_CardSwipeConfirm.wav, UI_LevelUpBanner.wav, UI_WeaponWheelOpen.wav, UI_WeaponWheelClose.wav, and UI_WeaponWheelSelect.wav.
        - Fully connected with pre-existing PlayUISound calls in UpgradeManager, PauseMenuUI, WeaponWheelToolkitManager, ActiveBuffsModalUI, and UpgradeCardUI.
      - **Data Manager Tool Integration**:
        - Added interactive **Audio SFX Test & Controls** toolbar at the top of the **Weapon** tab with instant preview buttons (▶ Fire, ▶ Reload, ▶ Empty Click, ▶ Equip, ■ Stop).
        - Populated all UI Sound slots and added weapon profile Equip Sound controls in the **Audio & Sound System** tab.
   27. **User-Provided Weapon & UI Sound Effects with Auto/Single Fire Modes (2026-11-30)**:
      - Imported and mapped all 16 user sound effects from Assets/Audio/SoundEffects/:
        - **Pistol**: mrfriends-pistol-shot-233473.mp3 (Single) and pistol-reload-89523.mp3 (Reload).
        - **Shotgun**: reesound_community-080902_shotgun-39753.mp3 (Single) and reesound_community-shotgun-reload-sfx-36524.mp3 (Reload).
        - **SMG**: moniker_subriquet-gunshot_smg_shot_1-203471.mp3 (Single) and reesound_community-smgshoot2-35768.mp3 (Auto loop).
        - **Sniper**: reesound_community-sniper-rifle-5989.mp3 (Single) and reesound_community-080991_sniper-rifle-reload-39840.mp3 (Reload).
        - **Minigun / LMG**: reesound_community-072807_heavy-machine-gun-50-caliber-39765.mp3 (Single) and dragon-studio-machine-gun-sfx-631486.mp3 (Auto loop).
        - **M4 Assault Rifle**: sovetsky_rastov72-ak74-sound-effect-351437.mp3 (Single), reesound_community-m4-assault-rifle-long-burst-102682.mp3 (Auto burst), and reesound_community-m4-rifle-reload-103528.mp3 (Reload).
        - **UI Sounds**: ui_card_popup.mp3 (Card Popup), dragon-studio-air-swipe-570439.mp3 (Swipe Confirm), and universfield-computer-mouse-click-02-383961.mp3 (Button Click & Card Click).
      - **Dual Firing Mode Audio Architecture**: Added utoFireClip / udioAutoFire to WeaponAudioProfile and WeaponData. Updated AudioManager.PlayWeaponSound and PlayerController.ShootBullet() to dynamically route single vs auto audio.
      - **Data Manager Tool Integration**: Added preview buttons for both [▶ Fire] (single) and [▶ Auto Fire] (burst) in the **Weapon** tab, plus distinct single/auto rows in the **Audio & Sound System** tab.
- **Next Potential Steps / Open Tasks:**
  - Play-testing in Unity Editor to evaluate gameplay balance for weapon drops, ammo replenishment, and armor siphon sustainability.
  - Testing boss combat on road chunks using `BossCheckpointSystem.JumpToBossCheckpoint(5)`.
  - Adding audio/visual particle effects when armor breaks or magazine hits low ammo warning.
