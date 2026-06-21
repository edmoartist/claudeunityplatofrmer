# Claude Unity Platformer

A 3D character-action platformer prototype built around an expressive,
Mario-style movement kit, wrapped in a clean, modular **game scaffold**:
game-state flow, menus, saving, health/checkpoints, collectibles and enemy AI.
Every move is an isolated state in a finite state machine, all feel lives in one
tunable config, and the whole thing boots from a single component with zero
manual scene authoring.

> **Engine:** Unity **2022.3 LTS** — **Universal Render Pipeline** (URP 14).

---

## Quick start

1. Open the project in Unity 2022.3 LTS.
2. **Tools ▸ Platformer ▸ Setup URP Pipeline** — creates the pipeline and
   post-processing assets. Only needed once.
3. **Tools ▸ Platformer ▸ Build Test Scene** (or drop a `GameBootstrap`
   component onto an empty GameObject in any scene).
4. Press **Play** → Main Menu → **New Game**.

The greybox playground, player, camera, UI and managers are all generated at
runtime, so there are no prefabs or `.unity` scene files to author by hand and
nothing binary to review.

## Controls (keyboard + generic gamepad)

| Action | Keyboard / Mouse | Gamepad |
| --- | --- | --- |
| Move (analog) | WASD / Arrows | Left stick |
| Look | Mouse | Right stick |
| Jump (variable height, rhythm chain) | Space | A (button 0) |
| Crouch / **Ground Pound** (air) | Left Ctrl | B (button 1) |
| Slide (ground) / **Dive** (air) | Left Shift | X (button 2) |
| Grab / Throw | E | Y (button 3) |
| Pause | Esc | Start (button 7) |
| Debug HUD | F1 | — |

Menus are fully navigable with mouse, keyboard or gamepad.

### Contextual moves

- **Long jump** — crouch or slide while running, then jump.
- **Backflip** — crouch from a near standstill, then jump.
- **Side flip** — jump during a skid (hard direction reversal at speed).
- **Wall kick** — jump while sliding against a wall.
- **Ledge grab** — drift into a grabbable ledge; press up/jump to climb, crouch to drop.
- **Ground-pound rebound** — jump in the brief window right after a pound impact.
- **Stomp bounce** — land on an enemy; hold jump on contact for a higher bounce.
- **Rollout** — land fast from a dive / long jump to roll and keep momentum.

## Systems

- **Game flow** — `GameManager` drives `GameState` (Boot → MainMenu → Playing →
  Paused → GameOver), gates player control, manages the cursor and pause.
- **Saving** — `SaveSystem` persists `SaveData` (collectibles, last checkpoint,
  unlocks, options) as JSON under `Application.persistentDataPath`. Continue
  resumes from the last checkpoint; New Game resets run progress.
- **Health & damage** — reusable `Health` component; `Hazard` volumes and a
  `KillZone` apply damage/knockback; lives + checkpoint respawn.
- **Checkpoints & collectibles** — trigger volumes that persist by id.
- **Enemy AI** — `Enemy` with a Patrol → Chase → Attack perception FSM; defeat by
  stomping/ground-pounding from above, takes contact damage from the side.
- **UI** — runtime TextMeshPro HUD (lives, score, animated health bar), main
  menu, pause, game over and a settings panel — all built from code and driven
  by `GameManager` events.
- **Audio** — `AudioManager` two-bus (music/SFX) service with saved volumes.
- **Rendering** — URP with post-processing (bloom, ACES tonemapping, color
  grading, vignette), SMAA, three-point lighting, procedural skybox, distance
  fog, and particle VFX (collect bursts, stomp impacts, enemy death, dust puffs).

## The greybox playground

Proves every chain in the prototype order plus the systems: run/skid lane,
jump-chain stairs, long-jump gap, backflip overhang, wall-kick corridor, ledge
grab, ramps (slide/slope), ground-pound button, a patrolling enemy, a throwable
crate, collectibles, hazards, checkpoints and a kill zone.

## Project layout

```
Assets/Scripts/
  Player/        Controller, motor, input, carry, visual, config, debug HUD
    StateMachine/  FSM core
    States/        One file per move
  CameraRig/     OrbitCamera (mouse + gamepad)
  Combat/        Health, Hazard, KillZone
  Gameplay/      Checkpoint, Collectible
  Enemies/       Enemy (AI)
  Core/          GameManager, GameState, SaveData, SaveSystem
  Managers/      AudioManager
  Rendering/     PostProcessSetup, VFXFactory
  UI/            UIFactory (TMP), UIManager
  World/         Grabbable, StompTarget, PoundButton, MaterialFactory
  Bootstrap/     GameBootstrap + GreyboxPlayground (runtime assembly)
  Editor/        Tools ▸ Platformer menu items + URP setup
```

See **[ARCHITECTURE.md](ARCHITECTURE.md)** for how the pieces fit together and
how to extend them.

## Tuning

Movement feel lives on the `MovementConfig` ScriptableObject
(**Assets ▸ Create ▸ Platformer ▸ Movement Config**, or
**Tools ▸ Platformer ▸ Create Movement Config Asset**). Assign it to the
`GameBootstrap` to tune without touching code. Gameplay/run values live on
`GameManager`, and per-object values on the gameplay components.
