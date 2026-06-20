# StalkPit — Game Development Roadmap
**Last Updated:** 2026-06-19 (pass 7 — pivot to first-person dungeon)
**Branch:** sprint-1
**Stack:** Unity 6, URP 17.4, XR Interaction Toolkit 3.4.1, New Input System, Cinemachine 3

---

## What This Is

StalkPit is a **VR + Desktop dual-mode cyberpunk extraction roguelike**. You are a lone operative inside a derelict procedural facility — navigate corridors, fight enemies, collect loot, extract alive. Neon green on near-black. Industrial bunker. Orbitron font.

**Design reference:**
- `/home/caveman/Desktop/icecave/hunker-bunker` — the source game. 3D orthographic corridor crawler. WASD movement. Three.js engine. Infinite DFS maze. Three unit classes. O2/HP survival. Extract or die.

**What StalkPit adds on top of hunker-bunker:**
- True first-person VR (not orthographic top-down)
- Desktop WASD + mouse-look first-person
- URP PBR materials with normal maps and emissive trim
- SteamVR smooth locomotion + snap turn
- Steamworks achievements and store integration
- Card-based tactical combat layer (longer-term, from mothership reference)

---

## Design Pivot (sprint 2A)

The original Sprint 1 design was a **top-down commander** — you sit at a cockpit, click crew tokens on a holographic table. That is scrapped as the primary gameplay mode.

**New gameplay loop:**
```
Main Menu → class select (Scout / Engineer / Tank)
  └── Procedural dungeon generates
        └── YOU spawn in the start room, first-person
              └── Walk corridors (VR teleport/smooth OR desktop WASD)
                    └── Fight enemies, loot rooms, manage O2/HP
                          └── Reach extraction terminal → extract
```

**What carries forward from Sprint 1 (unchanged):**

| System | Status |
|--------|--------|
| Splash scene + hangar door | ✅ Keep as-is |
| Main Menu cockpit (becomes class select / mission briefing) | ✅ Keep, extend |
| VR/Desktop hybrid init (MenuBoot, SplashBoot, HybridInitializationManager) | ✅ Keep as-is |
| SteamVR smooth locomotion + snap turn | ✅ Keep as-is |
| MaterialLibrary (9 PBR materials) | ✅ Keep as-is |
| SurvivalSystem (O2 + HP depletion + death) | ✅ Keep as-is |
| AudioManager + combat intensity switching | ✅ Keep as-is |
| AchievementManager + SteamManager | ✅ Keep as-is |
| MapGenerator (DFS grid) | ✅ Keep — now drives geometry |
| EnemyBase + EnemySpawner (foundation) | ✅ Keep, extend with NavMesh AI |
| WristDisplay (VR HUD) + vitals panel | ✅ Keep — minimap is main nav |
| MissionManager (RETRIEVAL / SURVEY / ELIMINATION) | ✅ Keep as-is |
| ExtractionTerminal + countdown + summary | ✅ Keep as-is |
| Post-run summary screen | ✅ Keep as-is |
| Bloom + Vignette + ACES post-processing | ✅ Keep as-is |

**What is replaced / demoted:**

| Old System | Replacement |
|------------|-------------|
| CommandTable (holographic top-down map) | → Becomes the mission-briefing prop only; no gameplay use |
| TacticalMapDisplay (overhead minimap table) | → Demoted to pre-run scene decoration; gameplay minimap is on WristDisplay |
| CrewToken (clickable top-down tokens) | → Replaced by: player IS the operative; AI companions optional later |
| OrderController (click-to-move crew) | → Replaced by direct FPS controls |
| GameSceneBuilder command room | → Replaced by DungeonGeometryBuilder generating walkable 3D rooms |

---

## Scene Flow

```
DevSplash phase (Splash.unity)
  └── 3D hangar door + STALKPIT logo
        └── MainMenu.unity (cockpit — class select, mission briefing)
              └── SampleScene.unity (first-person dungeon — walk, fight, loot, extract)
```

**Build Settings order:**
1. `Assets/Scenes/Splash.unity`
2. `Assets/Scenes/MainMenu.unity`
3. `Assets/Scenes/SampleScene.unity`

**Rebuild scenes from Unity menu:**
- `StalkPit > Build Splash Scene`
- `StalkPit > Build Menu Scene`
- `StalkPit > Build Game Scene`

---

## Completed — Sprint 1

| Feature | Files |
|---------|-------|
| Octagonal cockpit room with glass windows | `MenuSceneBuilder.cs` |
| Cinemachine 3-cam rig (main, left, right) | `MenuSceneBuilder.cs` |
| Neon green TMP canvas menu (scan lines, glow, buttons) | `MenuSceneBuilder.cs` |
| Parallax starfield + background planets | `CockpitStarfield.cs` |
| Orbitron SDF font as TMP default | `MenuSceneBuilder.cs` |
| 3D hangar door with particles/lights/audio | `SplashSceneBuilder.cs`, `HangarDoor.cs` |
| Pneumatic door transition to game scene | `TransitionManager.cs` |
| VR/Desktop hybrid detection | `MenuBoot.cs`, `SplashBoot.cs` |
| AudioManager + ambient + combat intensity switching | `AudioManager.cs` |
| Settings panel (quality / audio / sensitivity / fullscreen) | `SettingsManager.cs` |
| Space vista (toxic planet, spiral galaxy) | `CockpitStarfield.cs` |
| PBR material library (9 materials) | `MaterialLibrary.cs` |
| Soft distributed lighting (3 scenes) | `MenuSceneBuilder.AddDramaticLighting()` |
| Post-processing all 3 scenes (Bloom/Vignette/ACES/Grain) | `*.asset` |
| DFS procedural dungeon (4 room types, fog-of-war) | `MapGenerator.cs` |
| SurvivalSystem O2 + HP + death | `SurvivalSystem.cs` |
| WristDisplay VR + desktop HUD | `WristDisplay.cs` |
| Steamworks.NET init + overlay + achievements | `SteamManager.cs`, `AchievementManager.cs` |
| VR ray pointer + XRI menu interaction | `VRRayPointer.cs`, `MenuBoot.cs` |
| SteamVR smooth locomotion + snap turn | `VRLocomotionManager.cs` |
| Mission system (RETRIEVAL / SURVEY / ELIMINATION) | `MissionManager.cs`, `MissionBriefingUI.cs` |
| Extraction terminal + countdown + summary | `ExtractionTerminal.cs`, `GameSceneManager.cs` |
| Enemy base class + placeholder spawner | `EnemyBase.cs`, `EnemySpawner.cs` |
| O2 refill station | `O2RefillStation.cs` |
| Minimap on WristDisplay | `MinimapController.cs` |
| Aesthetic overhaul (PBR textures, room detail geometry, soft lights) | `*SceneBuilder.cs` |

---

## PRIORITY 0 — First-Person Dungeon (THE PIVOT — do this first)

> This is the architecture pivot that transforms StalkPit from a top-down commander into a first-person corridor crawler matching the hunker-bunker feel. Everything downstream depends on having a walkable 3D dungeon.

### P0-A: DungeonGeometryBuilder (3D walkable rooms)
**Complexity:** Large
**Files to create:** `Assets/Editor/DungeonGeometryBuilder.cs`; **modify:** `MapGenerator.cs`, `GameSceneBuilder.cs`

MapGenerator currently produces a grid of abstract room nodes. This system turns that into actual walkable 3D geometry at runtime or editor-time.

- [ ] Each room cell → a box: 6m × 6m footprint, 3m ceiling; 4 walls, floor, ceiling
- [ ] Room connections → 2m-wide × 2.8m-tall doorway cut into the shared wall face (cube subtraction or separate doorframe mesh)
- [ ] Apply `Mat_WallPanel` (tiled 3×3) to all walls; `Mat_Floor` to floors; `Mat_MetalDark` to ceiling
- [ ] Room type visual overrides: COMMAND → neon green accent lights; BIOTECH → green bioluminescent point light; PLASMA → amber accent; VOID → blue-white accent
- [ ] Emissive floor edge trim strips per room (geometry, same pattern as CommandRoomDetails)
- [ ] One `GameSceneBuilder.SetupEnvironment()` call triggers generation; rooms spawn at `MapGenerator.DungeonOffset` (already `(40,0,0)`)
- [ ] `DungeonGeometryBuilder.Build(MapGenerator gen)` static entry point

### P0-B: Player spawns inside the dungeon
**Complexity:** Medium
**Files to modify:** `GameSceneBuilder.cs`, `VRLocomotionManager.cs`, `HybridInitializationManager.cs`

- [ ] On game scene load, place the XR/Desktop rig at the **start room world position** (MapGenerator.StartRoom converted to world space)
- [ ] Desktop: swap `CockpitDesktopMove` for a full FPS controller: CharacterController on the player root, mouse look drives camera pitch/yaw, gravity applied
- [ ] VR: existing smooth locomotion (left stick) already works — just teleport-snap rig to start room at scene load
- [ ] Remove the command table as a required spawn anchor (demote it to decoration at start room)
- [ ] Keep VRLocomotionManager's `tablePosition` teleport shortcut as a "return to base" binding (B button / VR grip)
- [ ] Gravity: `Physics.gravity = new Vector3(0, -9.8f, 0)` on scene load; CharacterController handles vertical locking

### P0-C: FPS camera + collision
**Complexity:** Medium
**Files to create:** `FPSController.cs`; **modify:** `GameSceneBuilder.cs`

- [ ] `FPSController.cs` on Desktop rig root: CharacterController (radius 0.3, height 1.75), mouse X → yaw transform, mouse Y → pitch camera (clamped ±85°)
- [ ] WASD → `CharacterController.Move()` in world-forward space
- [ ] Sprint: Left Shift → speed × 1.8
- [ ] E key → raycast 2m forward → trigger `IInteractable.Interact()` (terminals, O2 stations, loot)
- [ ] Cursor locked by default in game scene; Escape / Tab → unlock + show minimap overlay
- [ ] VR: XR rig already has CharacterController via XRI — just ensure room-scale collision with dungeon walls
- [ ] `IInteractable` interface: implement on `ExtractionTerminal`, `O2RefillStation`, lore terminals, loot pickups

### P0-D: Enemy NavMesh AI (enemies actually chase you)
**Complexity:** Large
**Files to modify:** `EnemyBase.cs`, `EnemySpawner.cs`; **files to create:** `DungeonNavMeshBaker.cs`

- [ ] `DungeonNavMeshBaker.cs` — after dungeon geometry is built, call `NavMeshBuilder.BuildNavMeshData()` at runtime with all room + corridor surfaces
- [ ] `EnemyBase` gets `NavMeshAgent` component; in `FixedUpdate()` when aggroed: `agent.SetDestination(playerTransform.position)`
- [ ] Patrol state: random waypoint inside home room when not aggroed
- [ ] Aggro radius trigger already exists — connect it to agent enable/disable
- [ ] `PlaceholderEnemy` updates to use NavMeshAgent; Cybersnail inherits this
- [ ] Enemy spawns placed at room-center world positions after dungeon generates (EnemySpawner already reads MapGenerator.Grid — just needs world-space conversion)

### P0-E: Class Select at Main Menu
**Complexity:** Small
**Files to modify:** `MainMenuController.cs`, `MenuSceneBuilder.cs`, `GameSceneManager.cs`; **files to create:** `PlayerClass.cs`

- [ ] `PlayerClass` ScriptableObject: enum Scout/Engineer/Tank; base speed, max HP, max O2, ability type
- [ ] Main menu "NEW MISSION" flow: click → class select panel (3 cards with art) → briefing → launch
- [ ] Selected class stored in `PlayerPrefs` / static before scene load
- [ ] `GameSceneManager` reads chosen class on Awake; sets SurvivalSystem HP max, movement speed multiplier on FPSController
- [ ] Scout: speed ×1.4, HP 60, O2 medium; Tank: speed ×0.75, HP 120, O2 slow-drain; Engineer: speed ×1.0, HP 80, O2 drain ×0.7

---

## PRIORITY 1 — Core Combat (nothing to fight back with)

### P1-A: Player Weapon (shoot enemies)
**Complexity:** Medium
**Files to create:** `WeaponController.cs`, `PlayerProjectile.cs`; **modify:** `FPSController.cs`, `VRLocomotionManager.cs`

- [ ] Desktop: left-click → hitscan raycast from camera forward; hit `EnemyBase` → `TakeDamage(damage)`
- [ ] VR: right-hand controller trigger → same hitscan or short-range sphere cast
- [ ] Visual: short cyan line renderer flash (0.08s) on fire
- [ ] Ammo count: displayed on WristDisplay; starts at 30; depleted on fire; pickups refill
- [ ] Class weapon: Scout = fast/low-damage (8 shots, 0.3s fire rate, 15 dmg), Tank = slow/heavy (5 shots, 0.9s fire rate, 40 dmg), Engineer = burst (3-shot burst, 0.6s cycle, 20 dmg each)
- [ ] `EnemyBase.TakeDamage(float)` already exists — wire to it

### P1-B: Cybersnail Enemy (first real enemy)
**Complexity:** Large
**Files to create:** `CybersnailAI.cs`; **modify:** `EnemyBase.cs`

- [ ] HP 2; contact damage 20 to player (via `SurvivalSystem.TakeDamage`)
- [ ] NavMesh patrol when not aggroed: pick random walkable point in room, loop
- [ ] NavMesh chase when aggroed: `agent.SetDestination(player)` at speed 1.2 units/sec
- [ ] Enrage at 1HP: speed × 1.6, emissive color shifts red
- [ ] Visual: dark segmented cylinder body (procedural primitive), neon circuit-trace emissive strip on dorsal side
- [ ] Death: particle burst (already in EnemyBase), drops 1 Scrap pickup

### P1-C: Crawler Enemy (fast charger)
**Complexity:** Medium
**Files to create:** `CrawlerAI.cs`

- [ ] HP 1; spawns only at depth ≥ 3 from start
- [ ] Stationary idle; on LOS detect → charge straight-line at 3.5 units/sec toward player last position
- [ ] Miss: overshoot + 1.2s cooldown
- [ ] Contact damage: 30
- [ ] Visual: flat fast-moving disc/wedge shape, glowing leading edge

### P1-D: Sentinel Enemy (ranged turret)
**Complexity:** Large
**Files to create:** `SentinelAI.cs`, `EnemyProjectile.cs`

- [ ] HP 3; spawns at depth ≥ 5
- [ ] Stationary; rotates toward nearest player in range (360° sweep)
- [ ] Every 2.5s: fires slow orb projectile (1.5 units/sec, tracks last-known player pos)
- [ ] Warning flash vignette (yellow, 0.15s) before projectile arrives
- [ ] Player weapon can destroy projectile mid-air
- [ ] Death: drops 3 TECH + 1 COIN (best drop in game)

---

## PRIORITY 2 — Dungeon Feel & Loot

### P2-A: Biome Zones (3 visual zones by depth)
**Complexity:** Large
**Files to modify:** `MapGenerator.cs`, `DungeonGeometryBuilder.cs`

- [ ] **ACTIVE SECTOR** (rooms 0–4): default industrial, amber fill lights, Cybersnails only
- [ ] **CRYO SECTOR** (rooms 5–9): blue-tinted walls, frost particle effect on walls, O2 drain +20%, Crawlers added
- [ ] **BIO SECTOR** (rooms 10+): green bioluminescent point lights, green mist particles, O2 drain +40%, Crawlers + Sentinels
- [ ] `MapGenerator.GetBiome(room)` returns BiomeType based on BFS depth
- [ ] `DungeonGeometryBuilder` checks biome when placing room geometry: swaps accent light color and particle type

### P2-B: Loot System (4 rarity tiers)
**Complexity:** Large
**Files to create:** `ItemDefinition.cs` (ScriptableObject), `LootTable.cs`, `LootPickup.cs`; **modify:** `SurvivalPickup.cs` → retire or repurpose

- [ ] `ItemRarity` enum: Basic / Uncommon / Rare / Legendary
- [ ] `ItemDefinition` ScriptableObject: name, desc, rarity, type (TECH/COIN/MED/AMMO), value, effect
- [ ] `LootTable` ScriptableObject: per-room-type weighted table
- [ ] `LootPickup`: rarity-colored glow; `IInteractable.Interact()` to collect; magnetic pull on Scout
- [ ] TECH and COIN tracked separately (not just scrap); displayed in WristDisplay

### P2-C: Special Rooms (10 authored room types)
**Complexity:** Large
**Files to create:** `SpecialRoomTemplate.cs`, `SpecialRoomSpawner.cs`; **modify:** `MapGenerator.cs`, `DungeonGeometryBuilder.cs`

- [ ] 6% spawn chance per map chunk to replace a generic room with an authored one
- [ ] 10 rooms: ARMORY, OPS CENTER, AGENT WRECKAGE, STASIS BAY, COOLANT SPILL, OBSERVATION DECK, THE NEST, REACTOR LEAK, CONTAINMENT UNIT, THE LAST LOG (always at max depth)
- [ ] Each special room: unique prop layout, specific biome, specific enemy/loot preset, optional lore terminal

### P2-D: Crew Abilities (class F-key)
**Complexity:** Medium
**Files to create:** `CrewAbilityBase.cs`, `ScoutSprintBurst.cs`, `TankFortify.cs`, `EngineerFieldOverclock.cs`

- [ ] Scout: Sprint Burst — 3× speed 1.5s, 8s cooldown
- [ ] Tank: Fortify — full damage immunity 2.5s, immobile, shield bubble VFX, 14s cooldown
- [ ] Engineer: Field Overclock — O2 drain ×0.5 + refill ×3 for 6s, 18s cooldown
- [ ] Desktop: F key; VR: grip button on selected hand
- [ ] Cooldown bar on WristDisplay

---

## PRIORITY 3 — Content & Narrative

### P3-A: Lore Terminals (27 log entries)
**Files to create:** `LoreDatabase.cs`, `LoreTerminalController.cs`, `LoreEntry.cs`

- [ ] 27 authored logs across 3 biomes (12 Active / 12 Cryo / 3 Bio)
- [ ] E-key interact → typewriter display panel slides in
- [ ] Discovery flagged in PlayerPrefs; "LOGS FOUND: N/27" on main menu

### P3-B: Mothership Transmissions (situational radio)
**Files to create:** `MothershipCommsController.cs`, `TransmissionDatabase.cs`

- [ ] Situational non-blocking radio card (top-right): first kill, entering biomes, critical O2, Legendary find, Boss kill
- [ ] Auto-dismisses after 4s; 3–5 lines per trigger randomly chosen

### P3-C: In-Game Mission Log Panel
**Files to create:** `MissionLogController.cs`; **modify:** `WristDisplay.cs`

- [ ] Scrollable log on WristDisplay / desktop overlay: room entered, kill, loot, damage, objective progress
- [ ] Toggle: Tab (desktop) / VR menu button

---

## PRIORITY 4 — Persistent Progression

### P4-A: Run Persistence + Discovery Ledger
**Files to create:** `RunHistory.cs`, `DiscoveryLedger.cs`

- [ ] PlayerPrefs-backed run result list (class, score, outcome, biome reached, time, run#)
- [ ] Main menu "COMMAND LOG": last 5 runs + personal bests per class

### P4-B: Upgrade Bank (13 upgrades, 4 tiers)
**Files to create:** `UpgradeBank.cs`, `UpgradeDefinition.cs`, `UpgradeBankUI.cs`

- [ ] Tier 1: O2 Gen Repair, Hull Expansion
- [ ] Tier 2: Radar Node, Thermal Coating, Decontam Filters, Emergency Stim Cache; class-specific: Magnet (Scout), Reactive Plating (Tank), Fabrication Protocol (Engineer)
- [ ] Tier 3: Reactor Compressor, Weapons Fabricator, Combat AI Core, Cryo Matrix Archive
- [ ] Tier 4: Extraction Beacon, Agent Revival, Bunker Override
- [ ] Spend TECH/COIN from runs; persisted in PlayerPrefs JSON blob

### P4-C: Unlock System (5 meta-unlocks)
- [ ] Kill 10 Cybersnails → Crawler unlocked; reach Bio alive → Sentinel unlocked; die 5× → HARDENED MODE; 10 successful extractions → ENDLESS MODE

### P4-D: Pre-Run Modifiers
- [ ] Buy optional modifiers with COIN before each run: Reinforced Suit, Ammo Cache, Overcharged O2, Tactical Uplink

### P4-E: Daily Seed Challenge
- [ ] `DailyChallenge.GetSeed()` deterministic from `DateTime.Today`; one attempt per day; harder modifiers; "TODAY'S BEST" on summary

---

## PRIORITY 5 — VR Depth

### P5-A: VR Hand Presence
- [ ] Hand models (or controller ray) visible in dungeon
- [ ] VR trigger fires weapon (P1-A); VR grip activates ability (P2-D)
- [ ] Haptic pulse: on hit (strong), on miss (light), on critical O2 (pulse)
- [ ] Hardware validation of WristDisplay position on real headset

### P5-B: VR Locomotion Tuning
- [ ] Comfort vignette during smooth locomotion (optional, PlayerPrefs toggle)
- [ ] Teleport-only mode option (arc pointer + blink)
- [ ] `VRFadeController` quad scale fix for non-16:9 displays (`VRFadeController.cs:72`)

### P5-C: VR Dungeon Feel
- [ ] Door frame trigger volumes: when player enters doorway, SurvivalSystem.OnRoomEntered() fires
- [ ] Audio: 3D spatial point sources in each room; volume attenuates through walls (Audio Mixer + reverb zones)
- [ ] Enemy audio: footstep sounds from NavMeshAgent; growl on aggro; death burst

---

## PRIORITY 6 — Card Combat Layer (long-term, post-playable)

> From the mothership reference. Deepest tactical system — only implement after the dungeon crawler is fun without it.

### P6-A: Card Deck Foundation
- [ ] 72-card deck: 4 suits (COMMAND/VOID/BIOTECH/PLASMA) × 9 ranks × 2 copies + 4 Anomaly jokers
- [ ] `CardDeck`, `CardHand`, draw/discard/reshuffle

### P6-B: Combat Round Phases
- [ ] When player enters occupied room: DRAW → PLANNING → EXECUTION → RESOLUTION phases
- [ ] Hand displayed at bottom of screen (desktop) or as floating cards in VR space

### P6-C: AP + Turn Order
- [ ] Shared 3 AP pool; lowest-rank card determines turn order

### P6-D: Room Suit Bonuses
- [ ] COMMAND room + COMMAND card = +15%; etc.

---

## PRIORITY 7 — Long-Term / Post-Launch

### P7-A: Ghost Multiplayer Mode (Socket.io/Mirror relay)
- [ ] Up to 4 players share dungeon as 32%-opacity ghosts; no shared loot; no chat; "N AGENTS ONLINE" counter

### P7-B: Full Server-Authoritative Multiplayer
- [ ] Lobby system; shared AP pool; action deadline 60s; post-run record in DB

### P7-C: Persistent Server Characters
- [ ] Character levels, AI portrait, death count, roster view

### P7-D: Hidden Arc State Machine (Pregalien Prelude)
- [ ] 5-state arc: human_prelude → cave_signal → cave_discovered → infected_blackout → hive_awakened_tease
- [ ] Accumulates across runs; radio breadcrumbs; cave entrance at max depth; one-shot reveal cutscene
- [ ] Class-to-strain mapping: Scout → RUNNER, Tank → CARAPACE, Engineer → WEAVER

---

## Known Bugs & Tech Debt

| # | Issue | File | Priority |
|---|-------|------|----------|
| 1–4 | Fixed in Sprint 1 | — | Done |
| 5 | `VRFadeController` fixed quad scale `(0.6, 0.4)` clips on non-16:9 | `VRFadeController.cs:72` | Low (P5-B) |
| 6 | ~~Pink TMP text in Splash~~ Fixed — TextMesh → TextMeshPro | `SplashSceneBuilder.cs` | Done |
| 7 | SteamVR `actions.json` not deployed — run `Window > SteamVR Input > Save and Generate` once | `VRLocomotionManager.cs` | Low |
| 8 | CommandTable / TacticalMapDisplay / CrewToken / OrderController are now stub code — should be stripped from GameSceneBuilder once P0 is done | `GameSceneBuilder.cs` | Medium (P0) |

---

## Implementation Order — Critical Path

```
P0-A DungeonGeometryBuilder (3D rooms)
  └── P0-B Player spawns in dungeon
        └── P0-C FPS controller + collision
              └── P0-D Enemy NavMesh AI
                    └── P0-E Class select at menu
                          └── P1-A Player weapon (can fight)
                                └── P1-B Cybersnail (first real enemy)
                                      └── P2-A Biome zones (visual depth)
                                            └── P2-B Loot system (rewards)
                                                  └── P4-A Run persistence
                                                        └── P4-B Upgrade bank
```

P1-C Crawler and P1-D Sentinel can start in parallel with P2-A.
P3-A Lore terminals and P3-B Comms can start any time after P0 is done.
P6 Card combat starts after P2-B loot system exists.

---

## Key File Index

| File | Role |
|------|------|
| `Assets/Editor/MenuSceneBuilder.cs` | Builds MainMenu.unity — class select, mission briefing, cockpit |
| `Assets/Editor/SplashSceneBuilder.cs` | Builds Splash.unity |
| `Assets/Editor/GameSceneBuilder.cs` | Builds SampleScene — currently command room stub; will host DungeonGeometryBuilder output |
| `Assets/Editor/DungeonGeometryBuilder.cs` | **TO CREATE** — converts MapGenerator grid to 3D walkable rooms |
| `Assets/Editor/MaterialLibrary.cs` | 9 PBR .mat files |
| `Assets/Scripts/Core/FPSController.cs` | **TO CREATE** — desktop WASD + mouse-look first-person controller |
| `Assets/Scripts/Core/MapGenerator.cs` | DFS dungeon grid; fog-of-war; biome depth |
| `Assets/Scripts/Core/EnemyBase.cs` | Abstract: HP, aggro, contact damage, death VFX; gets NavMeshAgent in P0-D |
| `Assets/Scripts/Core/EnemySpawner.cs` | Room-type enemy placement |
| `Assets/Scripts/Core/SurvivalSystem.cs` | O2 depletion, HP, death |
| `Assets/Scripts/Core/GameSceneManager.cs` | Mission timer, scrap, spawn, extract |
| `Assets/Scripts/Core/ExtractionTerminal.cs` | Countdown + wire to summary |
| `Assets/Scripts/Core/VRLocomotionManager.cs` | SteamVR + XRI smooth loco + snap turn + teleport |
| `Assets/Scripts/Core/WristDisplay.cs` | VR wrist + desktop HUD: vitals, minimap, timer |
| `Assets/Scripts/Core/MissionManager.cs` | RETRIEVAL / SURVEY / ELIMINATION assignment |
| `Assets/Scripts/Menu/MenuBoot.cs` | VR/Desktop detection + input switching |
| `Assets/Scripts/AudioManager.cs` | Music, SFX, combat intensity crossfade |
| `Assets/Scripts/Core/SteamManager.cs` | Steamworks bootstrap |
| `Assets/Scripts/Core/AchievementManager.cs` | Steam + local achievements |
| `STALKPIT_ROADMAP.md` | This file |

---

## Agent Task Board

| Sprint | Track | Tasks |
|--------|-------|-------|
| **Sprint 1 (done)** | Foundation | Splash, menu, cockpit, materials, lighting, PBR, VR init, SteamVR loco, enemy foundation, mission system, survival, achievements, store |
| **Sprint 2A — NOW** | Pivot | **P0-A** DungeonGeometryBuilder → **P0-B** Player in dungeon → **P0-C** FPS controller → **P0-D** Enemy NavMesh → **P0-E** Class select |
| **Sprint 2B** | Combat | **P1-A** Weapon → **P1-B** Cybersnail → **P1-C** Crawler → **P1-D** Sentinel |
| **Sprint 3** | Content | **P2-A** Biomes → **P2-B** Loot → **P2-C** Special rooms → **P2-D** Abilities |
| **Sprint 4** | Narrative | **P3-A** Lore → **P3-B** Comms → **P3-C** Mission log |
| **Sprint 5** | Progression | **P4-A** Run history → **P4-B** Upgrade bank → **P4-C** Unlocks → **P4-D** Pre-run mods |
| **Sprint 6** | VR depth | **P5-A** Hand presence → **P5-B** Locomotion tuning → **P5-C** Dungeon feel |
| **Long-term** | Tactics | P6 Card combat |
| **Post-launch** | Multiplayer + Arc | P7-A Ghost mode → P7-B Full MP → P7-D Hidden arc |
