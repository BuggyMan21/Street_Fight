# Street Fight (Vibe Fighter)

A 2D rooftop fighting game I made in Unity 6. I wanted to build a classic arcade-style fighter with snappy movement, a solid roster, local 2-player versus, and a CPU opponent to practice against.

Still actively tweaking sprites, balance, and UI, so a few things may keep evolving.

## Screenshots

| Title | In-Match | Super Cut-In |
| :---: | :---: | :---: |
| ![Title](Assets/Captures/01_title_v2.png) | ![Gameplay](Assets/Captures/03_match_gameplay_v3.png) | ![Super Cut-In](Assets/Captures/04_super_cutin_v3.png) |

*(Older captures from earlier builds—the current version also has the Trade Winds font and updated multi-frame Ryu and Chun-Li sprites.)*

## What's in the game

- 8 playable fighters, each with their own speed, HP, portrait, and special move
- 2 modes: `1vCPU` and local `1v1` on the same keyboard
- 2 rooftop stages (`Rooftop Twilight` with animated turbines, and `Rooftop Sunset`)
- Light/heavy attacks, crouch, jump, high/low blocking, hitstun, knockback, hitstop flashes, and combo counters
- Super meter that fills as you land hits, block, or take damage—at 100%, it triggers a freeze frame and portrait cut-in
- Synthesized arcade SFX and looping rooftop background music, plus a simple settings overlay for volume and mute
- Custom UI built in code using TextMeshPro and the Trade Winds font (`SDF16`)

## Fighters

| Fighter | Style | Special | HP | Walk Speed |
| :--- | :--- | :--- | :---: | :---: |
| Red Brawler | All-Rounder Striker | Cyclone Uppercut | 100 | 230 |
| Jiu-Jitsu Fighter | Heavy Grappler & Sweeps | Spinarooni | 110 | 240 |
| Green Boxer | Speed & Rushdown | Rush Combo | 100 | 250 |
| Dragon Striker | Mishima Karate | Dragon Flurry | 105 | 245 |
| Retsu | Arcade Shaolin | Temple Hurricane | 110 | 225 |
| Psylocke | Psi-Blade Ninja | Psi-Blade Barrage | 95 | 265 |
| Ryu | Shotokan Karate | Hadouken | 105 | 240 |
| Chun-Li | Kung Fu Master | Spinning Kick | 98 | 265 |

## Controls

During a match:

| Move | Player 1 | P1 Alt (VS CPU only) | Player 2 (1v1) |
| :--- | :---: | :---: | :---: |
| Left / Right | `A` / `D` | `←` / `→` | `←` / `→` |
| Crouch | `S` | `↓` | `↓` |
| Jump | `W` | `↑` | `↑` |
| Block | `C` | — | `/` |
| Light Attack | `F` | `J` | `,` |
| Heavy Attack | `G` | `K` | `.` |
| Special (full meter) | `V` | `L` | `L` |

In menus:
- **Title screen:** any key or click
- **Navigate:** `WASD` or Arrow keys
- **Confirm / lock in:** `Enter`, `Space`, or click (`F` also works for P1)
- **Back / Pause:** `Esc` (or `Backspace` in menus)
- **Rematch (after KO):** `R`

## How to run it

Built with **Unity `6000.6.7f1`** (URP `17.6.0`, Input System `1.20.1`, uGUI / TextMeshPro `2.6.0`, Cinemachine `6.6.0`).

```bash
git clone https://github.com/BuggyMan21/Street_Fight.git
cd Street_Fight
```

1. Open the folder in **Unity Hub** using Unity `6000.6.7f1`.
2. Open `Assets/Scenes/StreetFighter.unity`.
3. Hit **Play**.

If you want a standalone build, just open **File → Build Profiles / Build Settings** and build for your platform (`Build/` and `Builds/` are already ignored by git).

## Project layout

```text
Assets/
  GameAssets/
    Audio/          # SFX and rooftop BGM
    Backgrounds/    # Rooftop Twilight & Sunset art
    Fighters/       # Portraits and 256x256 sprite sheets for all 8 fighters
    Fonts/          # TradeWinds-Regular.ttf + baked SDF16 font asset
    Stages/         # Stage prop atlas and manifest
    UI/             # HUD frames, mode cards, manifest
  Scenes/
    StreetFighter.unity
  Scripts/
    Combat/         # FighterController, CpuBrain, VfxManager
    Core/           # GameFlowController, AudioManager, Ease, FighterPalette
    Data/           # FighterDefinition, StageDefinition, GameAssetRegistry
    Stage/          # StageController, GroupCameraController
    UI/             # MatchHudView, MenuScreensView, SuperCutInView, UiBuilder
  TextMesh Pro/     # TMP settings (default font = TradeWinds-Regular SDF)
AgentScripts/       # Helper scripts for slicing sheets, fonts, and rebuilding the registry
```

## Quick notes

- Fighter sheets are sliced into `256x256` cells (5 columns per row), facing left by default and flipped with `SpriteRenderer.flipX`. If you swap a fighter's sprites, update the frame counts in both `Assets/Scripts/Data/FighterDefinition.cs` and `AgentScripts/SetupAssets.cs`.
- Characters like Ryu, Chun-Li, Retsu, and Psylocke belong to their respective owners—I'm only using them here as a personal/learning project.
- There's no license file yet; I'll add one if I decide to open this up further.
