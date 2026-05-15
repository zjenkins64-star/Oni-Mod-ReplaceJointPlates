# Replace Joint Plates

An Oxygen Not Included mod that lets you build a joint plate over an existing
joint plate. The replacement is queued as a normal construction task, exactly
like placing a different tile over a stock tile — no need to order
deconstruction first.

Covers Heavi-Watt Joint Plate, Heavi-Watt Conductive Joint Plate, and Radbolt
Joint Plate. Targets vanilla + Spaced Out.

## Cosmetic notes

The build tool tooltip still says "Must be built in unoccupied space" while
you're hovering. This matches stock tile-replacement behavior — the ghost
will still place when you click, and the existing plate is queued for
deconstruction as part of the replacement.

## Build

`dotnet build` from this directory builds `net48` against ONI's `Managed/`
DLLs. A post-build target installs the DLL + `mod_info.yaml` + `mod.yaml` into
`%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\ReplaceJointPlates\`.
No manual copy step.

Override `ONI_INSTALL` / `ONI_MODS_DIR` environment variables if your install
path differs from the defaults baked into the csproj.

## Why this is needed (decompilation notes)

Joint plates use `BuildLocationRule.HighWattBridgeTile` and live on
`ObjectLayer.Building`. Most of the stock replacement path already works for
them — `GetReplacementCandidate`, `CanReplace`, and `IsValidTileLocation`
all return the right answer. Two checks are the actual blockers:

1. `BuildingDef.IsValidHighWattBridgeLocation` rejects with
   `HELP_BUILDLOCATION_WIRECONNECTORS_OVERLAP`. The existing joint plate
   wrote itself into `Grid.Objects[linked_cell, WireConnectors]` at both
   adjacent cells when it was placed (`BuildingDef.MarkArea` lines 831-838
   of the decompile). The replacement attempt sees those entries and treats
   them as a conflicting overpass.

2. When the replacement ghost's `Constructable` spawns (with
   `IsReplacementTile = true`), it calls `MarkArea(layer = ReplacementLayer)`.
   `MarkArea`'s WireConnectors block runs unconditionally for
   `HighWattBridgeTile` defs: it tags the existing plate with
   `HasInvalidPorts` (showing "Invalid Port Overlap" on the existing plate)
   and overwrites the WireConnectors slots with the ghost.

The mod is two Harmony postfixes on `BuildingDef`, gated on
`BuildLocationRule.HighWattBridgeTile`, so DLC or modded joint-plate
variants pick up the fix automatically:

- `IsValidHighWattBridgeLocation` — allow placement when the only "overlap"
  is the joint plate at the source cell with itself.
- `MarkArea` — for replacement-tile spawns, capture the WireConnectors
  state in Prefix and restore it in Postfix, clearing any `HasInvalidPorts`
  tag added in between. The existing plate keeps its slots until it's
  actually deconstructed; the new `BuildingComplete` then claims them
  normally when it spawns.
