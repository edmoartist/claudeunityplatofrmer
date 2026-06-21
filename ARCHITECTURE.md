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
carry + controller + visual rig), an `OrbitCamera`, a light and the HUD, then
`GreyboxPlayground` builds the test arena from primitives. Building from code
means the prototype runs from one component and produces no binary assets to
review.

> The player is placed on the **Player** layer, which is removed from
> `MovementConfig.groundMask` at boot so sensing casts never hit the player's
> own collider.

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
