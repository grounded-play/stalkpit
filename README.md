# StalkPit

**Cyberpunk survival roguelite — VR + Desktop — Unity 6 / URP 17.4**

You crash-land on a hostile alien planet. Crawl out of the wreckage, scavenge ship parts across an open surface world ringed by escalating danger zones, fight off alien snail enemies, and repair your ship before the planet kills you.

---

## Game Flow

```
Splash → Main Menu (cockpit desk) → [CLASS SELECT] → Crash Sequence → Open World → Escape / KIA
```

1. **Splash** — Dev logo, VR detection (`SplashBoot.IsVR`), fade to menu
2. **Main Menu** — First-person cockpit desk; star field parallax; class select (Scout / Engineer / Tank); mission briefing
3. **Crash Sequence** — Player sits in intact cockpit at altitude. Turbulence + alarm lights → camera shake → fade to black → crash impact → wake up dazed on alien surface
4. **Surface World** — Open 300 × 300m alien terrain, night cycle, concentric danger rings; collect 6 ship parts to trigger extraction
5. **Extraction / KIA** — Mission summary with survival time, scrap collected, retry/quit

---

## Surface World Systems

### Zone System (`ZoneManager.cs`)
Concentric rings radiating from the crash site:

| Zone | Radius | Difficulty Mult |
|------|--------|----------------|
| 0 — Crash Site | 0 – 18m | 1.0× |
| 1 — Outer Wreck | 18 – 40m | 1.5× |
| 2 — Badlands | 40 – 70m | 2.2× |
| 3 — Deep Wild | 70 – 110m | 3.5× |
| 4 — Outer Ring | 110m+ | 5.0× |

### Enemy — Alien Snail (`SnailEnemy.cs`)
- **NavMesh patrol** in spawn radius; aggro speed 1.7× on player detection
- **Shell bob** visual while moving
- **Boss** — one giant snail (3× scale, 800HP scaled, red/magenta NeonPulse) spawned in the outer ring
- FBX: `Assets/Art/3D/AlienSnail.fbx` — 18-segment spiral shell, eye stalks, 4 materials

### Ship Repair (`ShipPartPickup.cs` + `SurfaceWorldManager.cs`)
- 6 glowing ship parts scattered across 3 rings (1 + 2 + 3)
- HUD counter: **PARTS  0 / 6** updates live on collection
- Collecting all 6 triggers 4-second countdown then extraction summary

### Survival Resources
- O₂ pickups, health pickups, scrap piles scattered radially
- `SurvivalSystem` drains O₂ over time; class stats applied from `PlayerClassRegistry`

---

## Architecture

```
Assets/
├── Art/
│   ├── 3D/
│   │   ├── AlienSnail.fbx          — 18-seg spiral snail enemy
│   │   ├── CockpitInterior.fbx     — 60-part Blender cockpit (octagonal hull, dashboard, screens)
│   │   └── CrashSiteDebris.fbx     — Crash wreckage (hull sections, glass shards, wire sparks)
│   ├── Imports/Textures/           — PolyHaven PBR texture sets (normal, roughness, AO)
│   └── UI/                         — HUD decals, class emblems, screen art
├── Editor/
│   ├── GameSceneBuilder.cs         — Procedural surface world scene builder
│   ├── MenuSceneBuilder.cs         — Cockpit menu scene builder
│   ├── SplashSceneBuilder.cs       — Dev splash builder
│   └── MaterialLibrary.cs          — Auto-builds URP Lit .mat assets from PBR texture sets
├── Materials/                      — Generated URP Lit PBR materials + class suit textures
├── Scripts/
│   └── Core/
│       ├── CrashSequenceController.cs  — 6-phase crash intro coroutine
│       ├── VRFadeController.cs         — World-space quad fade (VR-safe)
│       ├── SurfaceWorldManager.cs      — Mission driver: spawn, collect, win/loss
│       ├── ZoneManager.cs              — Concentric zone radii + difficulty multipliers
│       ├── NightCycle.cs               — Rotating directional light, 200s alien day
│       ├── SnailEnemy.cs               — NavMesh snail: patrol, aggro, boss mode
│       ├── ShipPartPickup.cs           — Trigger pickup → SurfaceWorldManager.CollectShipPart()
│       ├── EnemyBase.cs                — Abstract: NavMeshAgent, HP, contact damage, loot
│       ├── SurvivalSystem.cs           — HP + O₂ drain, OnDeath event
│       ├── FPSController.cs            — Desktop WASD + mouse look; disabled in VR
│       ├── GameSceneManager.cs         — Scene load, class stats, fog-of-war
│       └── MapGenerator.cs             — Markov dungeon (legacy; surface world replaces)
└── Scenes/
    ├── Splash.unity
    ├── MainMenu.unity
    └── SampleScene.unity           — Active surface world scene
```

---

## Running the Project

**Requirements:** Unity 6.x · URP 17.4 · AI Navigation package · TextMeshPro · SteamVR (optional)

```
1. Open project in Unity 6
2. StalkPit > Build Splash Scene      — rebuilds Splash.unity
3. StalkPit > Build Menu Scene        — rebuilds MainMenu.unity
4. StalkPit > Build Game Scene        — rebuilds SampleScene.unity (surface world)
5. File > Build Settings — add scenes in order: Splash, MainMenu, SampleScene
6. Press Play or build
```

**VR:** Plug in headset before Play. `SplashBoot` detects XR at startup and sets `SplashBoot.IsVR`. SteamVR actions: `/actions/platformer/in/Move`, `/actions/default/in/Teleport`, `SnapTurnLeft/Right`. Falls back to Unity XRI if SteamVR is not active.

**Desktop:** WASD + mouse. E to interact. Tab/Escape to toggle cursor. Class selected at menu persists via PlayerPrefs.

---

## Audio Hookup

`CrashSequenceController` has `sirenClip` and `crashImpactClip` slots. Drop any `.wav`/`.ogg` files into `Assets/Audio/Generated/` and assign them in the Inspector — the crash sequence coroutine plays/stops them automatically.

---

## Branch Strategy

| Branch | Purpose |
|--------|---------|
| `mothership` | Stable main — PR target |
| `sprint-1` | Active development |

---

## Pending / Next Steps

- [ ] NavMesh bake verification at runtime (SurfaceWorldRoot enabled after crash)
- [ ] Siren + crash impact audio clips
- [ ] Scrap-to-upgrade shop at extraction terminal
- [ ] Additional enemy types (flying, armored)
- [ ] Steam achievement wiring (`SteamValidator.cs` scaffold in place)
- [ ] Polish: snail death VFX, ship part collect particle burst
