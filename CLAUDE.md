# ReplaceJointPlates

Oxygen Not Included mod. Lets the player place a joint plate ghost directly
on top of an existing joint plate; the replacement is queued as a normal
construction task. Covers `WireBridgeHighWattageConfig`,
`WireRefinedBridgeHighWattageConfig`, and `HEPBridgeTileConfig`. Targets
vanilla + Spaced Out (`VANILLA_ID,EXPANSION1_ID`), API v2.

## Build

- `net48`, builds against ONI's `Managed/` DLLs.
- Game install referenced from `.csproj`: `D:\Games\SteamLibrary\steamapps\common\OxygenNotIncluded\`
- Post-build target `CopyToONIModFolder` copies the DLL + `mod_info.yaml` + `mod.yaml` + `changelog.txt` into `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\ReplaceJointPlates\`. No manual install step.

## What the mod actually patches

Only two Harmony postfixes on `BuildingDef`, both gated on
`BuildLocationRule.HighWattBridgeTile` so DLC / modded joint-plate variants
inherit the fix:

- `IsValidHighWattBridgeLocation` — stock rejects with
  `HELP_BUILDLOCATION_WIRECONNECTORS_OVERLAP` because the existing joint
  plate already owns the WireConnectors slots at both linked cells. The
  patch allows placement when those slots point at the joint plate at the
  source cell (self-overlap is fine during replacement).
- `MarkArea` — when the replacement ghost's `Constructable` spawns with
  `IsReplacementTile = true`, stock `MarkArea` overwrites the WireConnectors
  slots with the ghost and tags the existing plate with `HasInvalidPorts`
  ("Invalid Port Overlap" status). The patch captures the WireConnectors
  state in Prefix and restores it in Postfix, then strips the tag. The
  existing plate keeps the slots until it's actually deconstructed; the new
  `BuildingComplete` claims them when it spawns.

Earlier patches on `GetReplacementCandidate`, `CanReplace`, and
`IsValidTileLocation` were tried first based on decompilation hypotheses
but proved to be no-ops — runtime logs confirmed all three already return
the right answer for joint plates in stock. Don't re-add them.

## Cosmetic gap

The build-tool hover card still shows "Must be built in unoccupied space"
when hovering over an existing joint plate. That's
`BuildToolHoverTextCard.UpdateHoverElements` calling
`IsValidPlaceLocation(replace_tile: false)` — the same flow that fires for
stock tile replacements. The click still places the ghost. Not worth
patching unless it becomes a real complaint.

## Reference docs

Local cache of community modding docs (shared across local ONI mod repos):
[../GasPressureEqualizer/docs/oni-modding/](../GasPressureEqualizer/docs/oni-modding/).

When game-internal behavior is unclear, decompile `Assembly-CSharp.dll` —
the project has a working `ilspycmd` setup. Game log:
`%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\player.log`.
