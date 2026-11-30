# Jump-Bruteforcer-AIsnapshot

> [!WARNING]
> This is an AI-generated snapshot version and may be unstable. If you find any bugs please create an issue.

An AI-improved fork of [namelessiw/Jump-Bruteforcer](https://github.com/namelessiw/Jump-Bruteforcer).

A tool for automatically TASing Needle screens. It searches for a fast input sequence from a chosen start to a chosen goal, shows the explored states and the trajectory, and can copy a macro for use with [this fork of gm8emulator with macro support](https://github.com/TheBiob/OpenGMK).

<!-- New demo video goes here -->

## What's new

- English / 简体中文, remembered across restarts
- Two tabs: start parameters and search results; start and cancel stay available on both
- Search runs in the background and can be cancelled; elapsed time and nodes visited update live
- Heatmap with optional auto-update during search
- Configurable physics: walk speed, first jump, second jump, gravity, max fall speed, max jump segments (negative = infinite)
- Initial gravity direction (normal / inverted), with inverted display and click offsets matched to the engine
- Optional periodic boundaries: wrap left-right, wrap up-down
- Collision options: water check with or without a 1px gravity offset; spike+goal priority; platform-snap into spike
- Hitbox editor: replace PNG hitboxes, integer nearest-neighbor zoom (1/2/4/8/12), restore one or all defaults; CatharsisWater is editable too
- Invalid numbers are ignored and the current valid value is written back
- Rounded path corners; old path is cleared when a new search starts

## Usage

Click **Import Map** and choose a `.jmap`, `.cmap`, or gm82 `instances.txt`. Left click sets the start, right click sets the goal (or type the coordinates). Adjust parameters, then **Start Search**. When it finishes, switch to **Search Results** for the inputs, frame count, and path. **Copy Macro** copies the macro text (macro terms stay in English).

The bruteforcer supports solids, playerkillers, water (1, 2, and 3), platforms, vines, and gravity flippers. Dynamic objects (jump refreshers, apple animations, etc.) are still unsupported.

## Limitations

- Memory and time intensive on large screens
- Strats freely use window-trick, cactusing, and one-frame stutters; they are not made human-friendly
- Precise up to about a 0.2 range of v-aligns; tighter jumps are not guaranteed
- Targeted engine is Yuuutu (has been partly solved by adding options)
- Map size is fixed at 800×608
- No A/D support
- Wrap is optional; with wrap off, leaving the map is still fatal

## How it works

An A* search over the state transition graph, from the start node to the goal, using distance to the goal as the heuristic. Vertical movement is weighted less than horizontal movement, because jumping and falling are faster than walking. With wrap enabled, distance, collision, and path drawing use the periodic bounds.

## Language

The UI is English or 简体中文. Macro text and the terms `f`, `p`, `L`, `R`, Jump, Release, and Neutral stay in English.

## How it works
An A* search is performed over the state transition graph, starting from the start node and ending at the goal node, using the distance from the goal as a heuristic.
This distance weights vertical movement less than horizontal movement because jumping/falling is faster than walking.
