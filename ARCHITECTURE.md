# Architecture

This document explains how the movement system is wired together and how to
extend it. The guiding principle: **keep physics, intent, feel and behaviour in
separate, replaceable layers** so the system stays harmonious and easy to fix.

## Layers at a glance

```
            ┌─────────────────────────────────────────────┐
            │                PlayerController               │  hub + per-frame loop
            │  owns: Motor, Input, Carry, Visual, StateM.   │
            └───────┬───────────┬───────────┬───────────────┘
                    │           │           │
        ┌───────────▼──┐ ┌──────▼──────┐ ┌──▼───────────┐
        │ PlayerMotor  │ │ PlayerInput │ │ StateMachine │
        │ (geometry /  │ │ (intent /   │ │  + States    │
        │  collisions) │ │  buffering) │ │  (behaviour) │
        └──────────────┘ └─────────────┘ └──────────────┘
                    ▲                            │
                    └──────── MovementConfig ────┘   (all feel values)
```

- **`PlayerMotor`** — the only thing that touches `CharacterController`. It
  applies a velocity and performs all ground / wall / ceiling / ledge sensing.
  It knows geometry, nothing about moves.
- **`PlayerInputHandler`** — turns raw devices into clean, edge-detected,
  buffered intent (jump buffering lives here; coyote time lives on the
  controller because it is about ground state).
- **`PlayerStateMachine` + states** — all behaviour. Each move is one state.
- **`MovementConfig`** — a ScriptableObject holding every tunable number.
- **`PlayerController`** — the hub. It runs the frame loop, holds shared
  kinematic data (`PlanarVelocity`, `VerticalVelocity`, `Facing`), exposes a
  small helper API (`Accelerate`, `ApplyGravity`, `FaceDirection`, the
  `EnterXxx()` move launchers) and applies motion exactly once per frame.

## The frame loop

`PlayerController.Update` (clamped delta time) does, in order:

1. `Input.Tick` — sample devices.
2. `Motor.UpdateWallSensor` — refresh wall probe.
3. `StateMachine.Tick` — the active state mutates velocity / requests a
   transition. **States never call `CharacterController.Move`.**
4. `ApplyMotion` — combine planar + vertical velocity and move the motor once.
5. Update coyote timestamp, carry system and visuals.

Running everything in `Update` keeps ordering deterministic and is the standard,
well-behaved pattern for a `CharacterController`-based platformer. Motion is
applied in exactly one place, so two states can never fight over the body.

## State machine

`PlayerState` is the base class. States read intent and geometry through
protected accessors (`input`, `cfg`, `motor`, `sm`), set velocities and call
`sm.ChangeState(...)`. Transitions are deferred to the end of the tick, so a
state can safely request a change mid-update.

Two shared bases remove duplication:

- **`GroundedState`** — sticks the body to slopes, sends the player to `Fall`
  (with coyote time intact) when they walk off an edge, and forces a `Slide`
  on slopes steeper than `autoSlideAngle`.
- **`AirborneState`** — gravity, air control, and the mid-air branch points
  (dive, ground pound, wall slide, ledge grab) plus landing resolution
  (stomp bounce → rollout → run/idle). Subclasses tune behaviour with virtual
  flags (`AllowDive`, `AirControl`, `AllowRolloutLanding`, …) instead of
  re-implementing the plumbing, which keeps every air move consistent.

### State map

```
Idle ⇄ Run ⇄ Skid
  │      │      └─(jump)→ SideFlip ┐
  │      ├─(jump)────────→ Jump ───┤
  │      ├─(shift,fast)──→ Slide ──┤
  │      └─(ctrl)────────→ Crouch ─┤
  │                                │
Crouch ─(jump, moving)→ LongJump ──┤
Crouch ─(jump, still)─→ Backflip ──┤
Slide  ─(jump)────────→ LongJump ──┤
                                   ▼
                              (Airborne)
   Jump / Fall / LongJump / Backflip / SideFlip / Dive / WallKick
        │ ground pound ↓        │ wall ↓           │ ledge ↓
        GroundPound          WallSlide ─(jump)→ WallKick   LedgeGrab
        │ rebound ↑                                   │ climb ↓
        Jump                                          Idle/Run
   Landing → StompBounce | Rollout | Run | Idle
```

Coyote time (`coyoteTime`) and jump buffering (`jumpBufferTime`) make the jump
forgiving: a buffered press is remembered across the landing frame, and a jump
shortly after leaving a ledge still counts (handled in `FallState`).

The rhythm chain is bookkept on the controller: `EnterJump()` advances
`JumpChainStep` (1→2→3) when the next jump is timed within `chainWindow` while
still moving, picking `jumpSpeed` / `doubleJumpSpeed` / `tripleJumpSpeed`.

## World interaction

- **`StompTarget`** — anything bounce-able. `AirborneState` and
  `GroundPoundState` look it up on the surface they hit and call `OnStomped`.
- **`IGroundPoundReactable`** — buttons, cracked floors, switches; triggered by
  `GroundPoundState` on impact (see `PoundButton`).
- **`Grabbable` + `PlayerCarry`** — pick up / throw, independent of the state
  machine so an object can be carried through any move.

## Bootstrapping

`GameBootstrap` assembles the player (CharacterController + motor + input +
carry + controller + visual rig), an `OrbitCamera`, three-point lighting with
a procedural skybox and distance fog, a global URP post-processing volume,
and the HUD. `GreyboxPlayground` builds the test arena from primitives with
proper URP materials (smoothness, metallic, emission) and atmospheric point
lights. Building from code means the prototype runs from one component and
produces no binary assets to review.

> The player is placed on the **Player** layer, which is removed from
> `MovementConfig.groundMask` at boot so sensing casts never hit the player's
> own collider.

## Rendering

The project uses **Universal Render Pipeline** (URP 14, Unity 2022.3 LTS).

- **Setup** — `Tools > Platformer > Setup URP Pipeline` creates the pipeline
  asset and a post-processing `VolumeProfile` under `Assets/Settings/`. At
  runtime, `PostProcessSetup` configures the camera (SMAA, HDR, post-process
  on) and creates a global volume with bloom, ACES tonemapping, colour
  adjustments and vignette.
- **Materials** — `MaterialFactory` creates URP/Lit materials with tuneable
  smoothness, metallic and emission, plus unlit and transparent variants.
- **VFX** — `VFXFactory` provides one-shot particle helpers (burst, collect,
  dust puff, impact ring) used across gameplay events (collectibles, stomps,
  enemy death, hazard hits, ground pound).

## Adding a new move (recipe)

1. Add tunables to `MovementConfig`.
2. Create `Assets/Scripts/Player/States/MyMoveState.cs` deriving from
   `GroundedState` or `AirborneState`.
3. Add a field + instantiation for it in `PlayerController.BuildStateMachine`.
4. Add the entry condition (e.g. an `EnterMyMove()` launcher on the controller,
   called from whichever state(s) should branch into it).
5. Tune in the Inspector — no other code changes required.

Because behaviour is isolated per state and motion is centralised, new moves
compose with existing ones without destabilising them.

## Game systems

The movement kit sits inside a thin, event-driven scaffold. The rule: systems
talk *up* to `GameManager` by calling it, and `GameManager` talks *down* by
raising events — UI/HUD/world objects subscribe rather than being called back,
so nothing is tightly coupled.

```
        gameplay objects ───call──▶ GameManager ──events──▶ UIManager / HUD
        (Checkpoint, Collectible,        │
         Hazard, KillZone, Enemy)        ├── owns SaveData (via SaveSystem)
                                         ├── owns run state (lives, checkpoint)
                                         └── drives player lifecycle + cursor
```

- **`GameManager`** (`Core`) — the single orchestrator. Holds `GameState`,
  loaded `SaveData`, lives/checkpoint/collectible progress, and the player and
  camera references. Public methods (`NewGame`, `Continue`, `Pause`, `Resume`,
  `ReturnToMenu`, `RetryFromGameOver`, `CollectItem`, `ActivateCheckpoint`,
  `UpdateSettings`) are the entire game API; events (`StateChanged`,
  `LivesChanged`, `CollectiblesChanged`, `SessionReset`) are how the rest of the
  game stays in sync.
- **Saving** (`Core`) — `SaveSystem` reads/writes `SaveData` as JSON and fails
  safe (missing/corrupt → fresh data, with a migration hook). Swapping in
  cloud/console storage only touches `SaveSystem`.
- **Combat** (`Combat`) — `Health` is a reusable HP container with events and
  i-frames; `Hazard` and `KillZone` are trigger volumes that damage/kill it. The
  player's `Health.Died` drives `GameManager`'s lives/respawn loop.
- **Gameplay** (`Gameplay`) — `Checkpoint` and `Collectible` are trigger volumes
  that persist by id. Collectibles self-disable when already collected and
  restore on `SessionReset` (New Game).
- **Enemies** (`Enemies`) — `Enemy` runs a compact perception FSM
  (Patrol → Chase → Attack), moves via a `CharacterController`, deals contact
  damage, and dies through `Health` when stomped (it carries a `StompTarget`
  that routes the hit into `Health`).
- **UI** (`UI`) — `UIFactory` assembles TextMeshPro-based uGUI from code;
  `UIManager` builds the HUD (animated health bar with colour shift, lives,
  collectibles) and menus (main, pause, game over, settings) driven by
  `GameManager` events. Menu navigation works on mouse, keyboard and gamepad
  through the EventSystem.

### Input

`PlayerInputHandler` reads named Input-Manager bindings (defined for keyboard
and a generic gamepad in `ProjectSettings/InputManager.asset`) so the same code
drives either device. A radial dead zone removes stick drift. The player is on
the **Player** layer, removed from `MovementConfig.groundMask` at boot so sensing
casts never hit the player's own collider.

### Control gating

`GameManager` enables/disables `PlayerController` and `PlayerInputHandler.Enabled`
per state, and uses `Time.timeScale` for pause. Camera look is gated via
`OrbitCamera.LookEnabled`. Because movement runs on a clamped `Time.deltaTime`,
`timeScale = 0` freezes the player cleanly with no special-casing.

### Adding gameplay content

- **A pickup:** add a trigger collider + `Collectible` (unique id).
- **A checkpoint:** add a trigger collider + `Checkpoint` (unique id).
- **A hazard:** add a trigger collider + `Hazard` (damage/knockback) — or
  `KillZone` for instant death.
- **An enemy:** add `CharacterController` + `Health` + `Enemy` (+ `StompTarget`
  is auto-added) and tune perception/combat in the Inspector.
- **A ground-pound reactable:** implement `IGroundPoundReactable` (see
  `PoundButton`).
