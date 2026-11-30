# Pawn Compatibility Editor – Global Slider

Source: https://github.com/jb-rimworld/pawn-compatibility-global-slider (MIT, see `LICENSE`).

Companion mod for **Pawn Compatibility Editor** by Jomar
(`jomar.pawncompatibilityeditor`). It adds a **global slider** on top of the
compatibility editor dialog (the one you open from the bottom button bar).

## What it does

Instead of editing one pair at a time, this add-on lets you adjust the
compatibility of **every pair of free colonists in your current faction** at
once. It works in two modes and adds a continuous **Auto** mode.

### Modes

- **Relative** – adds the chosen amount to each pair's *current* compatibility
  (positive improves, negative worsens). Can be applied repeatedly to stack.
- **Absolute** – sets every pair's compatibility to *exactly* the chosen value,
  ignoring its current value.

Pick the mode in **Options → Mod Settings → Compatibility Global Adjuster**, or
use the strip on top of the editor dialog. Both surfaces honour the same mode.
All values are clamped to the min/max you configured in the base mod's settings
and rounded to 0.01.

### Auto mode (continuous, absolute)

Enable **Auto mode** in the settings and pick a target. A lightweight
tick hook then re-asserts that target for every colonist pair roughly every
4 seconds, so **new colonists** (recruits, births, freed prisoners) are snapped
to the target automatically. While Auto is on:

- the in-dialog Apply button is replaced with an "Auto active" notice (manual
  edits would just be re-asserted on the next pass),
- a dirty-check skips pairs that already match the target, so it's cheap.

### Where the data lives

Adjustments are written into the **same override store** the base mod uses, so:

- they stack cleanly with per-pair edits you make in the dialog,
- they are saved with your game,
- the base mod's per-pair **Reset** button still restores the original
  game-generated value (the true "vanilla" value is preserved).

> Absolute-mode note: the base mod deletes a pair's override when it equals the
> pair's vanilla value. So if you set everyone to a value that happens to equal
> a pair's natural compatibility, that pair simply has no override entry — which
> is correct. Verify by reading the in-game compatibility, not the raw store.

Mode and the one-shot value are **global mod settings** (per user). The Auto toggle,
the Auto target and "leave lovers and family alone" are stored **per save** in their own
`pcgaAuto` node inside the save (not a GameComponent, so removing the mod is silent); the global values are only the default for new games, and a save
without stored values (new game, or a save from before this change) takes the
current global values once.

## How it works (for future-you)

- `BaseModAccess.cs` – reflection bridge into the base mod's `internal`
  `CompatibilityOverrideStore` and its public settings (resolved by name once,
  cached).
- `GlobalAdjustment.cs` – defines `enum AdjustMode { Relative, Absolute }` and
  iterates every free-colonist pair, applying either `clamp(current + value)`
  (Relative) or `clamp(value)` (Absolute), with a per-pair dirty-check.
- `GlobalAdjusterSettings.cs` – `ModSettings` holding `mode`, `adjustValue`,
  `autoEnabled`, `autoTarget` (Scribe_Values).
- `GlobalAdjusterMod.cs` – the `Verse.Mod` subclass (calls
  `GetSettings<GlobalAdjusterSettings>()` so the mod appears under Mod Settings)
  that renders the settings page, plus the separate
  `[StaticConstructorOnStartup] GlobalAdjusterStartup` that wires up the manual
  Harmony patches (the dialog type is internal, so it's patched by name).
- `AutoAdjustState.cs` – the per-save Auto values. Four small Harmony hooks
  (`Game.InitNewGame`, `Game.FinalizeInit`, `Game.ExposeSmallComponents`,
  `TickManager.DoSingleTick`) create, seed, save/load and tick it. The throttled
  tick forces every pair to the Auto target.
- `GlobalAdjusterTests.cs` – in-game suites, compiled only into test builds
  (`JBFramework/tools/jbmod PawnCompatibilityGlobalAdjuster test ...`, header of the file).
- `Patch_DialogGlobalSlider.cs` – Harmony prefix on `Dialog_CompatibilityEditor.
  DoWindowContents` draws the mode-aware global strip and shifts the original
  content down; postfix on `InitialSize` grows the window to fit.

## Building

Source is in `Source/GlobalAdjuster/`. One source, two builds; `LoadFolders.xml`
loads `Common` (texts) plus the version folder on both 1.6 and 1.7.

```sh
export PATH="$HOME/.dotnet:$PATH"
# RimWorld 1.7 (net10.0, against the installed 1.7 game) -> 1.7/Assemblies
dotnet build Source/GlobalAdjuster/PawnCompatibilityGlobalAdjuster.rw17.csproj -c Release
# RimWorld 1.6 (net472, against the REAL 1.6.4871 game DLLs) -> 1.6/Assemblies
Source/build16.sh [<RimWorldMac.app>/Contents/Resources/Data/Managed]
```

`build16.sh` defaults to the downloaded 1.6 game in `~/Library/Caches/RW16`
(see `_Tools/rw16/README.md` in the mods folder) and Harmony's `1.6/Assemblies`
from the Workshop. The build is deterministic. It also rewrites
`Source/Frozen16.sha256`, the hash list of `1.6/` that the JB release check
(`JBFramework/tools/release.py`) compares the shipped 1.6 folder against, since
that tool cannot build 1.6 against the real game itself.

Reference paths in the `.csproj` files use `$(HOME)`; adjust if your install moves.

Requires: Harmony, Pawn Compatibility Editor. Load this mod **after** both.

## Licence

MIT, see `LICENSE`.

<!-- github-only:start · shown on GitHub only; the release tools strip this block from the Workshop package -->
## Support

[![Like the mods? Feed the modder.](https://mods.jberger.de/kofi.png)](https://ko-fi.com/jbmods)

The mods are free and stay free. The tip jar is optional: [ko-fi.com/jbmods](https://ko-fi.com/jbmods). Missing a feature or a whole mod? [Commissions are open](https://ko-fi.com/jbmods/commissions), and whatever gets built is released for everyone.
<!-- github-only:end -->
