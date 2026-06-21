# Claude Unity Platformer

A 3D character-action platformer prototype built around an expressive,
Mario-style movement kit. The focus is a **clean, modular, playtestable**
codebase: every move is an isolated state in a finite state machine, all feel
lives in one tunable config, and the whole thing boots from a single component
with zero manual scene authoring.

> **Engine:** Unity **2022.3 LTS** (Built-in Render Pipeline).

---

## Quick start

1. Open the project in Unity 2022.3 LTS.
2. **Tools ▸ Platformer ▸ Build Test Scene** (or drop a `GameBootstrap`
   component onto an empty GameObject in any scene).
3. Press **Play**. A greybox playground and the player are generated at runtime.

No prefabs or `.unity` scene files need to be authored by hand — the world and
the player are assembled from primitives in code, which keeps the prototype
fully version-control friendly.

## Controls

| Action | Input |
| --- | --- |
| Move (analog) | **WASD** / Arrows |
| Look | **Right Mouse** drag |
| Jump (variable height, rhythm chain) | **Space** |
| Crouch (ground) / **Ground Pound** (air) | **Left Ctrl** |
| Slide (ground) / **Dive** (air) | **Left Shift** |
| Grab / Throw | **E** |
| Toggle debug HUD | **F1** |

### Contextual moves

- **Long jump** — crouch or slide while running, then jump.
- **Backflip** — crouch from a near standstill, then jump.
- **Side flip** — jump during a skid (hard direction reversal at speed).
- **Wall kick** — jump while sliding against a wall.
- **Ledge grab** — drift into a grabbable ledge; press up/jump to climb, crouch to drop.
- **Ground-pound rebound** — jump in the brief window right after a pound impact.
- **Stomp bounce** — land on an enemy; hold jump on contact for a higher bounce.
- **Rollout** — land fast from a dive / long jump to roll and keep momentum.

## The greybox playground

The generated arena proves every chain in the prototype order:

- Open flat lane — run, accelerate, brake, skid-turn.
- Stepped platforms — rhythm jump chain (single → double → triple).
- Raised platforms with a gap — long jump.
- Overhang pocket — backflip.
- Two facing walls — wall kicks (and the side-flip approach).
- Wall + top shelf — ledge grab and climb.
- Gentle & steep ramps — slide and slope behaviour.
- Floor button — ground pound.
- Patrolling cube — stomp bounce / dive bonk.
- Crate — grab & throw.

## Project layout

```
Assets/Scripts/
  Player/                 Controller, motor, input, carry, visual, config, HUD
    StateMachine/         FSM core (PlayerState, PlayerStateMachine)
    States/               One file per move (Idle, Run, Skid, Jump, Dive, …)
  CameraRig/              OrbitCamera (third-person follow)
  World/                  Grabbable, StompTarget, SimpleEnemy, PoundButton, …
  Bootstrap/              GameBootstrap + GreyboxPlayground (runtime assembly)
  Editor/                 Tools ▸ Platformer menu items
```

See **[ARCHITECTURE.md](ARCHITECTURE.md)** for how the pieces fit together and
how to add a new move.

## Tuning

All feel values live on the `MovementConfig` ScriptableObject
(**Assets ▸ Create ▸ Platformer ▸ Movement Config**, or
**Tools ▸ Platformer ▸ Create Movement Config Asset**). Assign it to the
`GameBootstrap` to tune without touching code.
