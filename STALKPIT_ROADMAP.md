# StalkPit — Game Development Roadmap
**Last Updated:** 2026-06-19 (pass 6)  
**Branch:** sprint-1  
**Stack:** Unity 6, URP 17.4, XR Interaction Toolkit 3.4.1, New Input System, Cinemachine 3

---

## What This Is

StalkPit is a **VR + Desktop dual-mode cyberpunk command game**. The player is a tactical commander in an industrial bunker cockpit, directing crew through procedurally generated missions in a derelict space facility. Aesthetic: neon green on near-black, Orbitron font, biopunk industrial.

**Design references:**
- `/home/caveman/Desktop/hunker-bunker` — extraction roguelike design (single-player, mission types, enemies, upgrades, lore)
- `/home/caveman/Desktop/mothership` — card-based tactical RPG (class system, procedural maps, combat resolution, persistent progression)

Reference art: `Assets/Art/UI/SplashVR.png`

---

## Scene Flow

```
DevSplash phase (inside Splash.unity)
  └── "ANTIGRAVITY INTERACTIVE presents" overlay (CanvasGroup fade)
        └── 3D hangar door opening + STALKPIT logo
              └── MainMenu.unity (cockpit desk, Cinemachine cameras)
                    └── SampleScene.unity (gameplay — command table, crew tokens, dungeon)
```

**Build Settings order:**
1. `Assets/Scenes/Splash.unity`
2. `Assets/Scenes/MainMenu.unity`
3. `Assets/Scenes/SampleScene.unity`

**Rebuild scenes from Unity menu:**
- `StalkPit > Build Splash Scene`
- `StalkPit > Build Menu Scene`

---

## Completed — Sprint 1

| Feature | Files |
|---------|-------|
| Octagonal cockpit room with glass windows | `MenuSceneBuilder.cs` |
| Cinemachine 3-cam rig (main, left, right) | `MenuSceneBuilder.cs` |
| Neon green TMP canvas menu (scan lines, glow, buttons) | `MenuSceneBuilder.cs`, `MenuButtonAnimator.cs` |
| Parallax starfield + background planets | `CockpitStarfield.cs` |
| Orbitron SDF font wired as TMP default | `MenuSceneBuilder.GetOrCreateOrbitronFont()` |
| 3D hangar door with particles/lights/audio | `SplashSceneBuilder.cs`, `HangarDoor.cs` |
| Pneumatic door transition to game scene | `PneumaticDoorController.cs`, `TransitionManager.cs` |
| VR/Desktop hybrid detection | `MenuBoot.cs`, `SplashBoot.cs` |
| Side-screen crew monitor + cargo manifest | `MenuSceneBuilder.CreateCockpitScreens()` |
| AudioManager + ambient bunker loop | `AudioManager.cs`, `MenuSceneBuilder.SetupAudioSystem()` |
| Settings panel (quality / audio / sensitivity / fullscreen) | `SettingsManager.cs` |
| Space vista (toxic planet, spiral galaxy, nebula) | `CockpitStarfield.cs`, `MenuSceneBuilder.CreateSpaceVista()` |
| PBR material library (9 materials) | `MaterialLibrary.cs` |
| Dramatic lighting (12 point lights) | `MenuSceneBuilder.AddDramaticLighting()` |
| Post-processing all 3 scenes | `MenuPostProcess.asset`, `SplashPostProcess.asset`, `GamePostProcess.asset` |
| Holographic command table + TacticalMapDisplay | `TacticalMapDisplay.cs`, `GameSceneBuilder.cs` |
| DFS procedural dungeon (4 biome types, fog-of-war) | `MapGenerator.cs` |
| CrewToken selection + movement + health system | `CrewToken.cs` |
| OrderController click/E command flow | `OrderController.cs` |
| SurvivalSystem O2 + HP depletion + death | `SurvivalSystem.cs` |
| WristDisplay VR + desktop HUD (timer, crew bars, vitals) | `WristDisplay.cs` |
| Steamworks.NET init + overlay + F10 dev hook | `SteamManager.cs` |
| 12 Steam achievements + toast UI | `AchievementManager.cs` |
| VR ray pointer (neon green LineRenderer + cursor dot) | `VRRayPointer.cs` |
| XR/Desktop input module switching in menu | `MenuBoot.cs` |
| Cinemachine conflict fix on VR activation | `MenuBoot.cs` |
| Steam integration validator editor tool | `SteamValidator.cs` |
| SteamVR smooth locomotion (left stick) + SteamVR action integration | `VRLocomotionManager.cs` |
| Desktop WASD for game scene | `CockpitDesktopMove.cs` (already wired in `GameSceneBuilder`) |
| Pink-text fix — TextMesh → TextMeshPro (3D) in Splash scene | `SplashSceneBuilder.cs`, `SplashSequence.cs`, `LoadingScreenController.cs` |

---

## PRIORITY 1 — Polish for Steam Greenlight ✅ SPRINT 1 COMPLETE

### P1-A: Settings Panel  ✅ DONE
### P1-B: Audio System Integration  ✅ DONE
### P1-C: Space Vista Visual Polish  ✅ DONE

---

## PRIORITY 2 — Core Gameplay Loop ✅ SPRINT 1 COMPLETE

### P2-A: Game Scene Revamp  ✅ DONE
### P2-B: Survival System Hookup  ✅ DONE
### P2-C: Wrist Display (VR)  ✅ DONE

---

## PRIORITY 3 — Visual Quality ✅ SPRINT 1 COMPLETE

### P3-A: Material / Texture Upgrade  ✅ DONE
### P3-B: Post-Processing Profiles  ✅ DONE
### P3-C: Typography Audit  ✅ DONE

---

## PRIORITY 4 — Steam Platform ✅ SPRINT 1 COMPLETE

### P4-A: Steamworks.NET Integration  ✅ DONE
### P4-B: Store Terminal / Microtransactions  ✅ DONE
- [x] `SteamMicrotxnManager.cs` — Steamworks callback listener
- [x] `MockServerBridge.cs` — local test backend simulating InitTxn/FinalizeTxn
- [x] `StoreTerminal.cs` — diegetic in-game shop terminal in hangar

### P4-C: Steam Achievements  ✅ DONE

---

## PRIORITY 5 — VR Experience (Sprint 1 partial)

### P5-A: VR Menu Interaction  ✅ DONE
### P5-B: VR Locomotion in Game Scene  ✅ DONE
- [x] Teleport-to-command-table (player teleports to the holographic table area)
- [x] Hand grab for moving crew tokens on the table
- [x] Comfort: snap-turn at 45° increments
- [x] Haptic pulse on critical O2 / wrist feedback path
- [x] **Smooth locomotion** — left thumbstick forward/back/strafe; direction relative to HMD yaw
- [x] **SteamVR action integration** — `/actions/platformer/in/Move` (Vector2), `/actions/default/in/Teleport` (Boolean), `/actions/default/in/SnapTurnLeft|Right` (Boolean); falls back to Unity XRI `InputDevices` API when SteamVR not active
- [x] **Desktop WASD** — `CockpitDesktopMove` wired to Desktop Rig Root in `GameSceneBuilder` (cursor stays unlocked for table click interaction; Shift = sprint)
- [ ] Hardware validation of WristDisplay position on real headset
- [ ] Deploy `actions.json` via `Window > SteamVR Input > Copy JSON > Save and Generate` to enable SteamVR action path look-up

---

---

# SPRINT 2 ROADMAP — Gap-Fill from Reference Designs

> This section tracks features present in the **hunker-bunker** and **mothership** reference designs that have not yet been implemented in StalkPit. Items are ordered by game-feel impact and dependency order.
>
> **hunker-bunker** = extraction roguelike reference  
> **mothership** = card-based tactical RPG reference

---

## PRIORITY 6 — Complete the Core Game Loop (CRITICAL — nothing is winnable yet)

> The single most important sprint. StalkPit currently has no win condition, no death screen, and no post-run state. Players can move crew tokens and die from O2 depletion; there is nothing to accomplish.

### P6-A: Extraction Win Condition + Countdown ✅ CLAIMED / IMPLEMENTED
**Source:** hunker-bunker (extraction loop)  
**Complexity:** Medium  
**Files created/modified:** `GameSceneManager.cs`, `GameSceneBuilder.cs`, `ExtractionTerminal.cs`, `MissionObjectivePickup.cs`

**Owner:** Codex  

- [x] Place an **Extraction Terminal** at the ship/start-room position (a world-space interactable object with neon green light)
- [x] When crew token reaches terminal: trigger 10-second extraction countdown
- [x] `ExtractionCountdownHUD` — screen-space overlay with large timer: "EXTRACTING IN :10... :09..."
- [x] On countdown complete: record run result and show summary overlay
- [x] Wire to `AchievementManager.Unlock("FIRST_EXTRACT")`
- [x] Wire to mission objective check (`GameSceneManager.CompleteExtraction()`)
- [x] Retrieval objective prop at far room completes RETRIEVAL before successful extraction

### P6-B: Mission Assignment System ✅ DONE (Claude Sonnet 4.6)
**Source:** hunker-bunker (3 mission types)  
**Complexity:** Medium  
**Files created:** `MissionManager.cs`, `MissionBriefingUI.cs`; **modified:** `MainMenuController.cs`, `WristDisplay.cs`, `GameSceneManager.cs`, `MenuSceneBuilder.cs`

Three mission types, shown as a briefing on the main menu before "NEW MISSION" launches:
- [x] **RETRIEVAL** — Collect a specific objective item from a marked room; bring it to extraction terminal
- [x] **SURVEY** — Navigate to a minimum depth (room distance from start) and extract alive
- [x] **ELIMINATION** — Destroy N enemy entities before extracting
- [x] `MissionManager` singleton: assigns mission type based on run count (first 3 always RETRIEVAL), stores `CurrentMission`
- [x] Briefing panel on main menu: displays mission type, objective description, suggested crew
- [x] In-game objective tracker in WristDisplay / desktop HUD (e.g. "OBJECTIVE: RETRIEVE ITEM [0/1]")
- [x] Compass marker on WristDisplay minimap pointing toward objective (implemented in P6-E minimap)

### P6-C: Post-Run Summary Screen ✅ IMPLEMENTED AS OVERLAY
**Source:** hunker-bunker + mothership  
**Complexity:** Medium  
**Files modified:** `GameSceneManager.cs`, `GameSceneBuilder.cs`

Replace the current "load MainMenu on death/extract" with a full summary screen:
- [x] **Death report** (typewriter animation): cause of death, rooms explored, crew survived, time taken
- [x] **Extract report**: mission status (SUCCESS / FAILED), total scrap collected, crew alive count, time taken
- [x] **Score calculation**: mission completion (+500), rooms explored, scrap collected, crew alive bonus, speed bonus
- [x] **Letter rating**: S / A / B / C / D
- [x] "NEW BEST" text badge when personal record beaten (`PlayerPrefs`)
- [x] RETURN TO MOTHERSHIP and RETRY buttons

### P6-D: O2 Refill Station (Ship Generator) ✅ CLAIMED / IMPLEMENTED
**Source:** hunker-bunker  
**Complexity:** Small  
**Files modified/created:** `GameSceneBuilder.cs`, `GameSceneManager.cs`, `SurvivalSystem.cs`, `O2RefillStation.cs`

**Owner:** Codex  

Currently O2 only depletes and random pickups partially refill it. Add a permanent O2 generator at the start/extraction room:
- [x] Place an **O2 Generator prop** at the start-room position (neon green, pulsing light)
- [x] Player crew token/player rig in range triggers full O2 refill over 2 seconds (animation bar)
- [x] `SurvivalSystem.TriggerO2Refill(float duration)` method
- [x] Makes return-to-base a real strategic decision (vs. pushing deeper)

### P6-E: Minimap / Compass in HUD ✅ IMPLEMENTED
**Source:** hunker-bunker (dual-marker compass), mothership (fog-of-war rooms)  
**Complexity:** Medium  
**Files created/modified:** `MinimapController.cs`, `WristDisplay.cs`, `GameSceneBuilder.cs`, `GameSceneManager.cs`

**Scope complete:** minimap panels, ship marker, fog-of-war, explored-room rendering, base compass readout, and objective compass marker.

- [x] Small minimap panel on WristDisplay + desktop HUD
- [x] Shows explored rooms as colored tiles (use `TacticalMapDisplay` logic, smaller scale)
- [x] **Ship marker** (home base — always shown, green arrow)
- [x] **Objective marker** (RETRIEVAL item or SURVEY depth indicator — gold marker)
- [x] Fog-of-war: unexplored rooms shown as dim outlines, explored rooms filled
- [x] Distance/direction readout "BASE: 4 ROOMS NW"

---

## PRIORITY 7 — Enemy System (No enemies exist at all)

> StalkPit has crew tokens but zero enemy entities. This entire priority tree must be built from scratch.

### P7-A: Enemy Base Class + Spawner ✅ CLAIMED / FOUNDATION IMPLEMENTED
**Source:** hunker-bunker (3 enemy types)  
**Complexity:** Large  
**Files created/modified:** `EnemyBase.cs`, `PlaceholderEnemy.cs`, `EnemySpawner.cs`, `GameSceneBuilder.cs`, `SurvivalPickup.cs`, `AudioManager.cs`

**Owner:** Codex Agent 2  
**Status:** Enemy foundation is in place with room-type placeholder spawns, aggro audio intensity hooks, death audio, and guaranteed scrap drops. Movement AI and enemy-specific classes remain downstream work.

- [x] `EnemyBase : MonoBehaviour` — abstract; HP, contact damage, neon particle death burst, `TakeDamage(float)`, `Die()`
- [x] `EnemySpawner` — reads `MapGenerator.Grid`, places placeholder cube/sphere enemies in non-start/non-end rooms by room type
- [x] `PlaceholderEnemy` concrete implementation so P7-B/C/D can replace visuals/AI without changing the spawner contract
- [x] Enemy "aggro radius" sphere trigger: activates AI hook when crew/player enters range
- [x] `GameSceneBuilder` creates and wires `EnemySpawner` into `SampleScene`
- [ ] NavMesh bake on the generated dungeon rooms (or A* custom grid — see P7-B)
- [x] Death audio hook at `EnemyBase` death / audio call in P14-C
- [x] Death drops loot pickup at death position

### P7-B: Cybersnail Enemy (A* Pathfinding)
**Source:** hunker-bunker (core enemy, always present)  
**Complexity:** Large  
**Files to create:** `CybersnailAI.cs`, `AStarPathfinder.cs` (or use Unity NavMesh)

Cybersnail is the base enemy present from the first room:
- [ ] HP: 2 (takes 2 hits to kill)
- [ ] **Patrol state**: random walk along room perimeter / between waypoints
- [ ] **Aggro state**: A* pathfind toward nearest crew token when in range; NavMesh or custom grid A*
- [ ] **Enrage at 1HP**: speed × 1.6, visual change (red glow, faster animation)
- [ ] Contact damage to crew token on overlap (calls `CrewToken.TakeDamage(25f)`)
- [ ] Visual: dark segmented shell mesh with neon circuit-trace emissive; glow on aggro
- [ ] Drops: 1 Scrap, chance of 1 TECH item

### P7-C: Crawler Enemy (Charge Attack)
**Source:** hunker-bunker (Bio sector, fast charger)  
**Complexity:** Large  
**Files to create:** `CrawlerAI.cs`

Fast, fragile Bio-sector enemy that charges on line-of-sight:
- [ ] HP: 1 (one-shot kill)
- [ ] Spawns only in BIOTECH rooms (depth ≥ 3 rooms from start)
- [ ] **Idle**: stationary, crouched pose
- [ ] **LOS detected**: charge in a straight line toward last seen position
- [ ] **Miss**: overshoot + brief cooldown before next charge
- [ ] Speed: ~3.5 units/sec during charge
- [ ] Contact damage: 30 to crew token
- [ ] Counter: sidestep perpendicular to charge direction (AI-hinted in UI)
- [ ] Drops: 1 ammo pickup

### P7-D: Sentinel Enemy (Stationary Turret)
**Source:** hunker-bunker (Deep/Abyss zones, best drops)  
**Complexity:** Large  
**Files to create:** `SentinelAI.cs`, `EnemyProjectile.cs`

Stationary turret, most dangerous enemy, best loot:
- [ ] HP: 3
- [ ] Spawns in COMMAND or PLASMA rooms (depth ≥ 5 rooms from start)
- [ ] **Idle**: rotates toward nearest crew token in range
- [ ] **Fire**: every 2.5 seconds, fires `EnemyProjectile` — slow-moving orb tracking last known position
- [ ] **Warning flash**: yellow edge vignette flash when Sentinel fires (before projectile arrives)
- [ ] Projectile: slow (1.5 units/sec), destroyable by player weapon fire
- [ ] Drops on death: 3 TECH + 1 COIN (best drop in game)
- [ ] Visual: stationary tripod mount, single red eye, slow turret rotation

### P7-E: Enemy Projectile System
**Source:** hunker-bunker  
**Complexity:** Medium  
**Files to create:** `EnemyProjectile.cs`, modify `SurvivalSystem.cs`

- [ ] `EnemyProjectile : MonoBehaviour` — moves in straight line at `velocity`; `fromEnemy = true` flag
- [ ] On collision with crew token: `CrewToken.TakeDamage(damage)`
- [ ] On collision with wall/floor: destroy + impact VFX
- [ ] Projectile pool (reuse 20 instances) for performance
- [ ] Player weapon projectile uses same system with `fromEnemy = false`

---

## PRIORITY 8 — Combat System (No way to fight back)

> Crew tokens can be damaged but there is no way for the player to attack enemies. Combat resolution is entirely missing.

### P8-A: Crew Token Active Abilities (F-key)
**Source:** hunker-bunker (class abilities), mothership (class affinity)  
**Complexity:** Medium  
**Files to create:** `CrewAbilityBase.cs`, `ScoutSprintBurst.cs`, `TankFortify.cs`, `EngineerFieldOverclock.cs`; modify `CrewToken.cs`, `WristDisplay.cs`

Each crew unit has a class ability triggered by selecting the token and pressing [F] (or VR grip button):
- [ ] **Scout — Sprint Burst**: 3× movement speed for 1.5s, 8s cooldown; leaves speed-trail VFX
- [ ] **Tank — Fortify**: 2.5s full damage immunity + immobile + shield bubble VFX; 14s cooldown
- [ ] **Engineer — Field Overclock**: O2 drain × 0.5 + O2 refill × 3 for 6s; 18s cooldown; neon green pulse
- [ ] Ability cooldown bar on WristDisplay/desktop HUD (per selected token)
- [ ] Ability icon per class (SVG-style TMP icon or sprite)
- [ ] `CrewAbilityBase.Activate()` / `UpdateCooldown(float dt)` abstract interface

### P8-B: Player Weapon System (Crew Token Fires)
**Source:** hunker-bunker (ammo resource, weapon upgrades)  
**Complexity:** Large  
**Files to create:** `WeaponController.cs`, `PlayerProjectile.cs`, `AmmoPickup.cs`; modify `CrewToken.cs`, `OrderController.cs`

Selected crew token can attack enemies via secondary input (right-click / VR trigger):
- [ ] **Attack input**: right-click on enemy target OR aim VR controller at enemy + trigger
- [ ] `WeaponController` on each `CrewToken`: ammo count, fire rate, damage per shot
- [ ] `PlayerProjectile` — fast-moving (8 units/sec), destroys on enemy hit; deals damage to `EnemyBase`
- [ ] **Ammo as resource**: displayed in WristDisplay ("AMMO 12/30"); depleted on fire
- [ ] `AmmoPickup` — new pickup type alongside O2/health/scrap pickups
- [ ] Class weapon differences: Scout = fast/low damage, Tank = slow/high damage, Engineer = medium/utility
- [ ] Wire to achievement: `AchievementManager.Unlock("NO_DAMAGE_RUN")` if extracted with no crew HP lost

### P8-C: Item Loot System (4 Rarity Tiers)
**Source:** hunker-bunker (TECH/COIN/MED/AMMO rarity tiers), mothership (rarity field, item types)  
**Complexity:** Large  
**Files to create:** `ItemDefinition.cs` (ScriptableObject), `LootTable.cs`, `LootPickup.cs`, `ItemRarity.cs` (enum)

Replace the single-type `SurvivalPickup` with a proper tiered loot system:
- [ ] `ItemRarity` enum: Basic / Uncommon / Rare / Legendary
- [ ] `ItemDefinition` ScriptableObject: name, description, rarity, type (TECH/COIN/MED/AMMO), value, icon, effect
- [ ] `LootTable` ScriptableObject: per-room type weighted probability table
- [ ] `LootPickup` replaces `SurvivalPickup` — applies `ItemDefinition.effect` on collect, shows rarity-colored glow
- [ ] Magnetic attractor for Scout class (pickup radius × 1.5 when Scout ability active)
- [ ] TECH and COIN tracked separately in `GameSceneManager` (not just scrap); displayed in HUD
- [ ] `LootTable` per room biome: COMMAND rooms = more TECH, BIOTECH rooms = more MED + BIO drops, PLASMA rooms = more AMMO, VOID rooms = rare loot

---

## PRIORITY 9 — Procedural Map Expansion

> The current `MapGenerator.cs` produces a flat 9×9 DFS grid with 4 room types. It needs biome layering, authored special rooms, and depth/distance progression.

### P9-A: Biome Zone System (3 Zones by Depth)
**Source:** hunker-bunker (Active → Cryo → Bio zones)  
**Complexity:** Large  
**Files to modify:** `MapGenerator.cs`, `GameSceneBuilder.cs`

The dungeon should transition through 3 distinct visual zones based on distance from start:
- [ ] **ACTIVE SECTOR** (rooms 0–4 from start): default industrial look, amber lights, Cybersnails only
- [ ] **CRYO SECTOR** (rooms 5–9): icy blue tint, frost particle effects on walls, O2 drain +20% in area, Crawlers added
- [ ] **BIO SECTOR** (rooms 10+): green bioluminescent, slime scatter props, O2 drain +40%, Crawlers + Sentinels
- [ ] `MapGenerator.GetBiome(room)` returns BiomeType enum based on BFS distance from start
- [ ] Room prefab set swaps based on biome: wall material, light color, particle effect type
- [ ] Biome transition logged to `PostRunSummaryController` (deepest biome reached)

### P9-B: Authored Special Room Templates (10 rooms)
**Source:** hunker-bunker (10 named template rooms)  
**Complexity:** Large  
**Files to create:** `SpecialRoomTemplate.cs` (ScriptableObject), `SpecialRoomSpawner.cs`; modify `MapGenerator.cs`

Rare (6% spawn chance per chunk) hand-authored room overlays that replace a generic room:
- [ ] **ARMORY** (Active, red light): dense ammo pickups, Sentinel guarding
- [ ] **OPS CENTER** (Active, blue light): TECH loot, lore terminal, no enemies
- [ ] **AGENT WRECKAGE** (Active, orange): guaranteed Legendary item, dead crew token prop (emotional beat)
- [ ] **STASIS BAY** (Cryo, blue): cryo pod props, possible Crawler ambush on interact
- [ ] **COOLANT SPILL** (Cryo): O2 drain ×2 in area, ammo reward
- [ ] **OBSERVATION DECK** (Cryo): wide geometry, map-fragment lore terminal
- [ ] **THE NEST** (Bio, dark green): 2 pre-enraged Cybersnails, dense TECH drops
- [ ] **REACTOR LEAK** (Bio): 3× loot + 3× O2 drain — risk/reward
- [ ] **CONTAINMENT UNIT** (Bio): 50/50 gamble; on interact: either 2 Legendary items OR 2 Crawlers spawn
- [ ] **THE LAST LOG** (Bio, always placed at max depth): pure narrative log terminal, no enemies

### P9-C: Multi-Floor Dungeon (3 Decks with UP/DOWN)
**Source:** mothership (3-deck 5×5 per floor with vertical links)  
**Complexity:** Large  
**Files to modify:** `MapGenerator.cs`, `TacticalMapDisplay.cs`, `GameSceneBuilder.cs`

Expand the single-floor grid into a multi-level facility:
- [ ] `MapGenerator` generates 3 "decks" (Z-levels) each as a 5×5 grid
- [ ] **Staircase/ladder nodes** connect decks at UP/DOWN directions
- [ ] `TacticalMapDisplay` shows current deck with deck selector (click to view other floors)
- [ ] Enemies and loot scale with deck level (deeper = harder + better)
- [ ] Boss room placed at maximum depth on deck 3 (see P9-D)

### P9-D: Boss Room + Final Encounter
**Source:** mothership (Core Horror boss, HP 18), hunker-bunker (THE LAST LOG)  
**Complexity:** Large  
**Files to create:** `BossEnemy.cs`, `BossRoom.cs`

Final room at maximum dungeon depth:
- [ ] **Core Horror**: large multi-segment enemy, HP 18, multiple attack patterns (charge, projectile burst, area pulse)
- [ ] Boss room: special geometry (arena-like, wider, higher ceiling), dramatic red lighting, boss health bar in HUD
- [ ] Boss defeated = optional extraction bonus (+500 score, "BOSS DEFEATED" flag in post-run summary)
- [ ] Wire to achievement: `AchievementManager.Unlock("FIRST_EXTRACT")` with bonus modifier

### P9-E: Trap Rooms
**Source:** mothership (TRAP room type)  
**Complexity:** Medium  
**Files to create:** `TrapRoom.cs`, `TrapTrigger.cs`; modify `MapGenerator.cs`

- [ ] Add TRAP room type to `MapGenerator` (5% of rooms)
- [ ] Trap variants: pressure plate (damage burst), alarm (Sentinel spawn surge), floor hazard (continuous O2 drain patch)
- [ ] Engineer ability (Field Overclock) partially negates trap effects
- [ ] `TacticalMapDisplay` shows TRAP rooms as warning-orange tiles after first crew visit

---

## PRIORITY 10 — Narrative & Lore System

### P10-A: Lore Terminal Content (27 Log Entries)
**Source:** hunker-bunker (27 authored logs, typewriter display)  
**Complexity:** Large  
**Files to create:** `LoreDatabase.cs` (ScriptableObject array), `LoreTerminalController.cs`, `LoreEntry.cs`; modify `EnvironmentTerminal.cs` (currently stub)

- [ ] 27 authored log entries split across 3 biomes: 12 Active Sector / 12 Cryo / 3 Bio — written for StalkPit's lore
- [ ] `LoreEntry` ScriptableObject: id, title, body, biome, discovered (bool)
- [ ] `LoreTerminalController` attached to environment terminals: E-key interact → panel slides in → typewriter animation
- [ ] Non-blocking display (player can still move crew while reading)
- [ ] Discovery tracked in `PlayerPrefs` (persistent across runs)
- [ ] "LOGS FOUND: 3/27" counter in main menu Bunker Archive section
- [ ] THE LAST LOG room (P9-B) auto-displays its log on crew token arrival

### P10-B: Reactive Mothership Transmissions
**Source:** hunker-bunker (15+ situational Mothership dialogue lines)  
**Complexity:** Medium  
**Files to create:** `MothershipCommsController.cs`, `TransmissionDatabase.cs`

Situational non-blocking radio transmissions triggered by game events:
- [ ] Triggers: first enemy kill, entering Cryo Sector, entering Bio Sector, crew health critical (< 25%), extraction window open, death incoming (O2 < 10%), Legendary item found, Sentinel killed
- [ ] Display: neon green "MOTHERSHIP UPLINK" card animates in from top-right, auto-dismisses after 4s
- [ ] 3–5 written lines per trigger (randomly chosen)
- [ ] Audio: static burst + voice clip (or TMP-only if no voice actors)
- [ ] Does not block gameplay

### P10-C: Field Codex / Bestiary
**Source:** hunker-bunker (discover-by-encounter bestiary)  
**Complexity:** Medium  
**Files to create:** `Codex.cs`, `CodexEntry.cs` (ScriptableObject), `CodexUI.cs`

- [ ] On first encounter with each enemy type, `CodexEntry` is unlocked in `PlayerPrefs`
- [ ] Accessible from main menu: "FIELD CODEX" button
- [ ] Per-entry: enemy name, lore blurb, HP, abilities, drops, first seen (run number)
- [ ] Also covers lore terminal discoveries and special room types encountered

---

## PRIORITY 11 — Persistent Progression

> StalkPit currently has no between-run state except achievement unlocks. These systems give players long-term goals.

### P11-A: Run Persistence + Discovery Ledger
**Source:** hunker-bunker (hb_world_memory localStorage), mothership (GameRun records)  
**Complexity:** Medium  
**Files to create:** `RunHistory.cs`, `DiscoveryLedger.cs`; modify `PostRunSummaryController.cs`

- [ ] `RunHistory`: `PlayerPrefs`-backed list of run results (class used, score, outcome, biome reached, time, run #)
- [ ] `DiscoveryLedger`: persistent flags for biomes first reached, special rooms found, logs discovered, enemies first killed
- [ ] Total run count tracked (unlocks content at milestones — see P11-B)
- [ ] Main menu "COMMAND LOG" section: shows last 5 runs summary + personal bests per class

### P11-B: Persistent Upgrade Bank (4-Tier)
**Source:** hunker-bunker (13 upgrades across 4 tiers, spent with TECH/COIN)  
**Complexity:** Large  
**Files to create:** `UpgradeBank.cs`, `UpgradeDefinition.cs` (ScriptableObject), `UpgradeBankUI.cs`; modify `MainMenuController.cs`

The most impactful between-run system — gives runs meaning:
- [ ] 13 upgrades in 4 tiers; unlocked by spending TECH/COIN earned from runs
- [ ] **Tier 1** (always available): O2 Generator Repair (O2 refill ×1.5 at base), Hull Expansion (+1 max HP)
- [ ] **Tier 2** (requires 1 T1): Radar Node (minimap compass), Suit Thermal Coating (Cryo O2 drain −50%), Decontamination Filters (Bio O2 drain −50%), Emergency Stim Cache (1 free heal per run)
- [ ] **Tier 2 class-specific**: Scout → Magnet Amplifier (pickup radius ×1.5), Tank → Reactive Plating (1 free block per run), Engineer → Fabrication Protocol (craft ammo at consoles)
- [ ] **Tier 3** (requires 2 T2): Reactor Compressor (O2 refill rate ×2), Weapons Fabricator (−50% ammo cost), Combat AI Core (enemy patrol routes on minimap), Cryo Matrix Archive (50% loot save on Cryo death)
- [ ] **Tier 4** (requires all T3): Extraction Beacon (extract from any room), Agent Revival Protocol (1 revival per run), Bunker Override (Cybersnail spawns halved)
- [ ] Upgrade bank accessible from main menu; shows current TECH/COIN balance
- [ ] Upgrades persist to next run via `PlayerPrefs` JSON blob

### P11-C: Unlock System (5 Meta-Unlocks)
**Source:** hunker-bunker (5 specific unlock conditions)  
**Complexity:** Medium  
**Files to create:** `UnlockManager.cs`; modify `AchievementManager.cs`

Content that is locked by default and unlocked through play:
- [ ] Kill 10 Cybersnails in one run → **Crawler unlocked** (appears in future runs)
- [ ] Reach Bio Sector alive → **Sentinel unlocked** (appears in Deep zones from next run)
- [ ] Die 5 times → **HARDENED MODE** option appears on class select (+40% enemy HP, +50% bank rate)
- [ ] Extract with all 13 upgrades bought → **VETERAN modifier** (start with Tier 2 ability pre-activated)
- [ ] Complete 10 successful extractions → **ENDLESS MODE** (no mission objective, run until death)
- [ ] Unlock notification on post-run summary screen ("FIELD REPORT: NEW INTEL UNLOCKED")
- [ ] `UnlockManager.IsUnlocked(string id)` checked by `EnemySpawner`, class select UI, mission manager

### P11-D: Pre-Run Modifier Selection
**Source:** hunker-bunker (optional COIN spend before run)  
**Complexity:** Small  
**Files to create:** `PreRunModifier.cs`, `PreRunConfigUI.cs`; modify `MissionBriefingUI.cs`

Before launching a mission, optional modifier purchase with COIN:
- [ ] REINFORCED SUIT (+1 extra HP this run) — costs 20 COIN
- [ ] AMMO CACHE (2× starting ammo) — costs 15 COIN
- [ ] OVERCHARGED O2 (O2 drain −40% for first 3 minutes) — costs 25 COIN
- [ ] TACTICAL UPLINK (Radar Node active from run start even if not in bank) — costs 30 COIN
- [ ] Shows current COIN balance; disabled if insufficient
- [ ] Added to mission briefing flow (after mission type shown, before launch)

### P11-E: Daily Seed Challenge
**Source:** hunker-bunker (deterministic daily seed)  
**Complexity:** Small  
**Files to modify:** `MapGenerator.cs`, `MissionManager.cs`; create `DailyChallenge.cs`

- [ ] `DailyChallenge.GetSeed()` — deterministic from `DateTime.Today.GetHashCode()`
- [ ] Daily challenge uses fixed seed + fixed mission type + harder modifiers
- [ ] One attempt per calendar day (tracked in `PlayerPrefs` with today's date string)
- [ ] Post-run summary shows "TODAY'S BEST" if daily seed run
- [ ] Main menu shows "DAILY CHALLENGE AVAILABLE" / "DAILY COMPLETED" status

---

## PRIORITY 12 — Card-Based Combat Resolution (Mothership System)

> From the **mothership** reference: combat resolution is card-based rather than real-time. This is the deepest system and would reshape the game's tactical identity. Implement after enemy system is playable.

### P12-A: Card Deck Foundation
**Source:** mothership (72-card dual deck)  
**Complexity:** XL  
**Files to create:** `Card.cs`, `CardDeck.cs`, `CardHand.cs`, `CardSuit.cs` (enum), `CardRank.cs` (enum)

- [ ] 72-card deck: 4 suits (COMMAND/VOID/BIOTECH/PLASMA) × 9 ranks × 2 copies + 4 Anomaly jokers
- [ ] Suits map to class affinities: COMMAND = Tank, BIOTECH = Engineer, VOID = Scout, PLASMA = mixed
- [ ] `CardDeck.Shuffle()`, `Draw(int n)`, `Discard(Card)`, `ReshuffleDiscard()`
- [ ] Each card has: suit, rank, effects list (attack/defense/utility/loot/scouting)
- [ ] Card effects scale with rank (3 = weak, Ace = powerful) and room suit bonus (+15% if matching)

### P12-B: Combat Round Phases
**Source:** mothership (DRAW→PLANNING→EXECUTION→RESOLUTION)  
**Complexity:** XL  
**Files to create:** `CombatManager.cs`, `CombatPhase.cs` (enum), `ActionQueue.cs`

When crew token enters an ENEMY room:
- [ ] **DRAW phase**: player draws to hand size (10 cards)
- [ ] **PLANNING phase**: player selects cards to play from hand; AP pool (3 base) limits how many
- [ ] **EXECUTION phase**: played cards animate and resolve in order; enemy attacks interleaved
- [ ] **RESOLUTION phase**: show damage dealt/taken, update HP bars, check for enemy death / crew death
- [ ] Round continues until enemy dead or crew retreats
- [ ] AP pool: 3 base; upgrades can raise it
- [ ] Hand display: bottom of screen, suit-filtered tabs (ALL/COMMAND/VOID/BIOTECH/PLASMA/ANOMALY)

### P12-C: Shared AP + Turn Order
**Source:** mothership (shared AP pool, turn order by lowest card)  
**Complexity:** Large  
**Files to modify:** `CombatManager.cs`, `CrewToken.cs`

With multiple crew tokens in combat:
- [ ] Shared AP pool scales with crew count (3 for 1 crew, +1 per additional crew token in room)
- [ ] Turn order: determined by lowest-rank card in each token's portion of hand
- [ ] Host (Scout by default) gets guaranteed 3 of COMMAND as first draw
- [ ] AP pool shared: any token's card play costs from the shared pool

### P12-D: Room Suit Bonuses
**Source:** mothership (suit affinity per room type)  
**Complexity:** Medium  
**Files to modify:** `CombatManager.cs`, `MapGenerator.cs`

- [ ] COMMAND room + COMMAND suit card = +15% effect magnitude
- [ ] BIOTECH room + BIOTECH card = +15%
- [ ] PLASMA room + PLASMA card = +15%
- [ ] VOID room + VOID card = +15%
- [ ] Room suit shown on minimap and in WristDisplay when crew token enters room

---

## PRIORITY 13 — Remaining VR Polish

### P13-A: VR Locomotion (P5-B completion)  ✅ DONE
- [x] Teleport-to-command-table (see P5-B)
- [x] VR hand grab crew tokens
- [x] Snap-turn 45°
- [ ] Hardware haptic + wrist display position validation

### P13-B: VR Combat Interaction
**Source:** P8-A/B adapted for VR  
**Complexity:** Medium  
**Files to modify:** `VRRayPointer.cs`, `OrderController.cs`

- [ ] VR trigger on enemy = attack order (fires weapon from selected crew token)
- [ ] VR grip on enemy = ability activation (F-key equivalent)
- [ ] Haptic feedback on hit (stronger) vs. miss (lighter)
- [ ] Combat card hand in VR: card objects float in VR space, physically grabbed + placed to play

### P13-C: VR Ultrawide / Resolution Fix (Bug #5)
**Source:** Known tech debt  
**Complexity:** Small  
**Files to modify:** `VRFadeController.cs:72`

- [ ] Replace fixed scale `(0.6, 0.4)` with camera-aspect-ratio-aware calculation
- [ ] `Camera.main.aspect` → compute correct quad scale to fill viewport regardless of display

---

## PRIORITY 14 — Settings & Quality-of-Life Expansion

### P14-A: Resolution Picker (Desktop)
**Source:** gap identified in P1-A  
**Complexity:** Small  
**Files to modify:** `SettingsManager.cs`, `MenuSceneBuilder.cs`

- [ ] Populate resolution options from `Screen.resolutions`
- [ ] Fifth settings row: RESOLUTION → cycles through available desktop resolutions
- [ ] Applies via `Screen.SetResolution()`; saved to `PlayerPrefs`

### P14-B: Per-Channel Audio Sliders ✅ IMPLEMENTED
**Source:** hunker-bunker, mothership (music vs. SFX separate)  
**Complexity:** Small  
**Files to modify:** `SettingsManager.cs`, `AudioManager.cs`, `MenuSceneBuilder.cs`

- [x] Split current single AUDIO LEVEL into MUSIC VOLUME and SFX VOLUME
- [x] `AudioManager` exposes `SetMusicVolume(float)` and `SetSFXVolume(float)` separately
- [x] Settings panel: replace single audio row with two rows

### P14-C: Dynamic Audio Intensity Switching ✅ IMPLEMENTED
**Source:** mothership (default.mp3 / intense.mp3 switching)  
**Complexity:** Small  
**Files modified:** `AudioManager.cs`, `EnemyBase.cs`, `MenuSceneBuilder.cs`

- [x] `AudioManager` gains combat-intensity AudioClip reference (wired to `Assets/Audio/NewTrack2.mp3`; project also contains `NewTrack3.mp3` / `NewTrack4.mp3`)
- [x] Crossfade to intense track when enemy is in aggro range of crew/player
- [x] Crossfade back to default when no enemies remain aggroed
- [x] `AudioManager.SetCombatIntensity(bool)` method called by `EnemyBase` on aggro/de-aggro

### P14-D: In-Game Mission Log Panel
**Source:** mothership (`MissionLog` component)  
**Complexity:** Small  
**Files to create:** `MissionLogController.cs`; modify `WristDisplay.cs`

- [ ] Scrollable running log panel on WristDisplay / desktop HUD overlay
- [ ] Log events: room entered, enemy killed, item collected, crew damaged, lore found, objective progress
- [ ] Max 20 entries shown; auto-scrolls to latest
- [ ] Toggle with Tab key (desktop) or VR menu button

---

## PRIORITY 15 — Long-Term / Post-Launch

### P15-A: Ghost Multiplayer Mode (Read-Only)
**Source:** hunker-bunker (Socket.io ghost overlay)  
**Complexity:** Large  
**Dependencies:** Backend server required

- [ ] Socket.io (or Mirror/Photon for Unity) relay: broadcasts class type + world position to other online players
- [ ] Other players render as 32%-opacity class-tinted ghost versions of the player sprite/token
- [ ] No interaction — no shared loot, no chat, no shared enemies
- [ ] WristDisplay: "ONLINE: N AGENTS ACTIVE" counter
- [ ] Max 8 visible ghosts

### P15-B: Full Server-Authoritative Multiplayer
**Source:** mothership (full multiplayer lobby + card session)  
**Complexity:** XL  
**Dependencies:** Backend (Next.js + Prisma or Nakama), P12 card system complete

- [ ] Lobby system (create/join with code, public browse)
- [ ] Shared game state on server: AP pool, turn order, action queue, game log
- [ ] Action deadline (60s per planning phase)
- [ ] Post-run record stored in DB per character

### P15-C: Persistent Server Character Progression
**Source:** mothership (character levels, credits, void tokens, AI portraits)  
**Complexity:** XL  
**Dependencies:** P15-B backend

- [ ] Characters with: level, credits, void tokens, death count, runs completed, deepest floor reached
- [ ] AI-generated character portrait (ComfyUI workflow)
- [ ] Roster view, character profile, stat history

### P15-D: Player-to-Player Marketplace
**Source:** mothership (item marketplace)  
**Complexity:** XL  
**Dependencies:** P15-C server characters, P8-C loot system

- [ ] List items from stash at price in Credits or Void Tokens
- [ ] Browse market, buy from other players
- [ ] Full transaction history per character

### P15-E: Hidden Arc State Machine (Pregalien Prelude)
**Source:** hunker-bunker (Sprint 18 hidden arc)  
**Complexity:** XL  
**Note:** This is the game's long-term narrative hook — implement last, when all other systems are stable

- [ ] 5-state hidden arc: human_prelude → cave_signal → cave_discovered → infected_blackout → hive_awakened_tease
- [ ] Readiness counters accumulate across runs: depth tier reached, black boxes recovered, enemies killed, blocked extractions
- [ ] Radio breadcrumbs escalate in Mothership transmissions (see P10-B)
- [ ] Organic anomaly props appear in deep zones: resin seams, boot prints, shed exoskeletons
- [ ] Cave entrance as interactable deep-zone objective: "INVESTIGATE SIGNAL"
- [ ] One-shot reveal sequence: control lock → blackout → silhouette tease → corrupted title sting
- [ ] Class-to-strain inheritance mapping: Scout → RUNNER strain, Tank → CARAPACE, Engineer → WEAVER

---

## Known Bugs & Tech Debt

| # | Issue | File | Priority |
|---|-------|------|----------|
| 1 | ~~Dead `[SerializeField] HangarDoor exitDoor` in `MainMenuController`~~ **FIXED** | `MainMenuController.cs` | Done |
| 2 | ~~`SplashSequence.skipInEditor = false` delays every editor playtest~~ **FIXED** | `SplashSequence.cs` | Done |
| 3 | ~~Dead `ScreenBg` constant in `MenuSceneBuilder`~~ **FIXED** | `MenuSceneBuilder.cs` | Done |
| 4 | ~~`MenuDesktopMouseLook` + `CockpitMouseLook` duplicate guard~~ **FIXED** | `MenuBoot.cs` | Done |
| 5 | `VRFadeController` fixed quad scale `(0.6, 0.4)` assumes 16:9 — clips on ultrawide | `VRFadeController.cs:72` | Low (P13-C) |
| 6 | ~~Splash 3D text and loading bar text render pink in URP (legacy `GUI/Text Shader` via `TextMesh`)~~ **FIXED** → switched to `TextMeshPro` (3D). Rebuild splash scene via `StalkPit > Build Splash Scene`. Font sizes may need tuning after rebuild. | `SplashSceneBuilder.cs`, `SplashSequence.cs`, `LoadingScreenController.cs` | Done |
| 7 | SteamVR actions not deployed — `Window > SteamVR Input > Copy JSON > Save and Generate` must be run once in Unity to generate `SteamVR_Actions.cs` and deploy `actions.json` to the StreamingAssets folder for path-based action look-up. Until then VRLocomotionManager falls back to Unity XRI. | `VRLocomotionManager.cs` | Low |

---

## Implementation Order Recommendation

The critical path to a **playable game loop** is:

```
P6-A Extraction Win Condition
  └─ P6-B Mission Assignment
       └─ P6-C Post-Run Summary
            └─ P7-A Enemy Base + Spawner
                 ├─ P7-B Cybersnail (first enemy)
                 │    └─ P8-B Player Weapon (can fight back)
                 │         └─ P8-C Loot System (rewards combat)
                 │              └─ P11-A Run Persistence (tracks progress)
                 │                   └─ P11-B Upgrade Bank (spend progress)
                 └─ P9-A Biome Zones (visual depth)
                      └─ P9-B Special Rooms (authored variety)
                           └─ P10-A Lore Terminals (narrative)
```

Start P6. Everything downstream depends on having a win condition first.

---

## Key File Index

| File | Role |
|------|------|
| `Assets/Editor/MenuSceneBuilder.cs` | Builds MainMenu.unity procedurally |
| `Assets/Editor/SplashSceneBuilder.cs` | Builds Splash.unity procedurally |
| `Assets/Editor/GameSceneBuilder.cs` | Builds SampleScene gameplay: command table, HUDs, pickups, post-process |
| `Assets/Editor/MaterialLibrary.cs` | Generates 9 PBR .mat files |
| `Assets/Scripts/Menu/MenuBoot.cs` | VR/Desktop detection, input module switching, Cinemachine brain disable |
| `Assets/Scripts/Splash/SplashBoot.cs` | VR detection for splash scene |
| `Assets/Scripts/Splash/SplashSequence.cs` | Splash + dev splash animation controller |
| `Assets/Scripts/Menu/MenuButtonAnimator.cs` | Button hover/press/normal color transitions |
| `Assets/Scripts/Menu/MainMenuController.cs` | Play/Settings/Quit + Cinemachine cam focus |
| `Assets/Scripts/Menu/VRRayPointer.cs` | LineRenderer neon green ray pointer + sphere cursor |
| `Assets/Scripts/HybridInitializationManager.cs` | Full VR/Desktop init (for game scene) |
| `Assets/Scripts/Core/VRFadeController.cs` | DontDestroyOnLoad fade quad singleton |
| `Assets/Scripts/Core/SceneTransitionManager.cs` | Scene loading with door animations |
| `Assets/Scripts/Core/SteamManager.cs` | Steamworks.NET bootstrap, callbacks, overlay |
| `Assets/Scripts/Core/AchievementManager.cs` | Steam/local achievement unlocks + neon toast |
| `Assets/Scripts/Core/CrewToken.cs` | Scout/Engineer/Tank tokens: selection, movement, health |
| `Assets/Scripts/Core/OrderController.cs` | Click/E order flow: select → target tile |
| `Assets/Scripts/Core/TacticalMapDisplay.cs` | Holographic table map renderer |
| `Assets/Scripts/Core/MapGenerator.cs` | DFS dungeon generation, fog-of-war, biome support |
| `Assets/Scripts/Core/EnemyBase.cs` | Abstract enemy health, aggro, contact damage, death VFX hooks |
| `Assets/Scripts/Core/EnemySpawner.cs` | Room-type placeholder enemy spawning from `MapGenerator.Grid` |
| `Assets/Scripts/Core/SurvivalSystem.cs` | O2 depletion + HP + death |
| `Assets/Scripts/Core/GameSceneManager.cs` | Mission timer, scrap/resource tracking, spawn, extract |
| `Assets/Scripts/Core/WristDisplay.cs` | VR wrist + desktop HUD: vitals, timer, crew bars |
| `Assets/Scripts/AudioManager.cs` | Audio singleton: music, SFX, volume |
| `Assets/Scripts/Core/SettingsManager.cs` | Quality/volume/sensitivity/fullscreen + PlayerPrefs |
| `Assets/Editor/SteamValidator.cs` | Editor tool: validates Steam integration pre-conditions |
| `STALKPIT_ROADMAP.md` | This file |

---

## Agent Task Board

| Agent | Track | Tasks |
|-------|-------|-------|
| **Sprint 1 (complete)** | Visual + Audio + Steam | P1-A Settings ✅, P1-B Audio ✅, P1-C Space Vista ✅, P2-A Game Scene ✅, P2-B Survival ✅, P2-C Wrist Display ✅, P3-A Materials ✅, P3-B Post-Process ✅, P3-C Typography ✅, P4-A Steam ✅, P4-C Achievements ✅, P5-A VR Menu ✅ |
| **Sprint 2 — Start here** | Core loop | **P6-A** Extraction win condition ✅ → **P6-B** Mission assignment ✅ → **P6-C** Post-run summary ✅ → **P6-D** O2 refill station ✅ → **P6-E** Minimap/Compass ✅ |
| **Sprint 2 — Parallel** | Enemies | **P7-A** Enemy base/spawner ✅ → **P7-B** Cybersnail → **P8-B** Weapon system → **P7-E** Projectile system |
| **Sprint 3** | Content | **P9-A** Biome zones → **P9-B** Special rooms → **P8-A** Crew abilities → **P8-C** Loot system |
| **Sprint 4** | Narrative + Progression | **P10-A** Lore terminals → **P10-B** Mothership comms → **P11-A** Run persistence → **P11-B** Upgrade bank → **P11-C** Unlock system |
| **Sprint 5** | Card combat | **P12-A** Card foundation → **P12-B** Combat phases → **P12-C** AP/turn order → **P12-D** Room bonuses |
| **Sprint 6** | VR polish + QoL | **P13-A/B** VR combat → **P14-A/B/C/D** Settings + audio + log |
| **Long-term** | Multiplayer + Arc | P15-A Ghost mode → P15-B Full MP → P15-E Hidden arc |

All scene geometry is procedurally built — edit the `*SceneBuilder.cs` files and re-run the Unity menu item to rebuild.
