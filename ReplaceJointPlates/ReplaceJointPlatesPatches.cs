using HarmonyLib;
using UnityEngine;

namespace ReplaceJointPlates
{
    // ROOT CAUSE
    //
    // Joint plates (HighWattBridgeTile rule, e.g. WireBridgeHighWattageConfig)
    // already replace cleanly through the stock path EXCEPT for two checks:
    //
    // 1. BuildingDef.IsValidHighWattBridgeLocation rejects with
    //    HELP_BUILDLOCATION_WIRECONNECTORS_OVERLAP because each joint plate
    //    writes itself into Grid.Objects[linked_cell, WireConnectors] at
    //    both adjacent cells when placed (BuildingDef.MarkArea lines 831-838
    //    of the decompile). When a new joint plate is placed over an
    //    existing one, the new plate's link cells already hold the existing
    //    plate as their WireConnectors entry, so the overlap check fires.
    //
    // 2. When the replacement ghost's Constructable spawns (with
    //    IsReplacementTile=true), it calls MarkArea(layer=ReplacementLayer).
    //    MarkArea's WireConnectors block runs unconditionally for
    //    HighWattBridgeTile defs - it calls MarkOverlappingPorts on the
    //    existing connectors (tagging the existing joint plate with
    //    HasInvalidPorts -> "Invalid Port Overlap" status item), then
    //    overwrites Grid.Objects[linked_cell, WireConnectors] with the
    //    ghost. The existing plate's eventual UnmarkArea would then fail to
    //    clear the slot (it checks == self, but self has been overwritten).
    //
    // Decompilation traces confirmed all earlier suspected blockers
    // (GetReplacementCandidate / CanReplace / IsValidTileLocation) already
    // pass for joint plates in stock - the two patches below are the only
    // ones needed.

    [HarmonyPatch(typeof(BuildingDef), "IsValidHighWattBridgeLocation")]
    public static class BuildingDef_IsValidHighWattBridgeLocation_Patch
    {
        public static void Postfix(BuildingDef __instance, GameObject source_go, int cell, Orientation orientation, ref string fail_reason, ref bool __result)
        {
            if (__result) return;
            if (source_go == null) return;
            if (__instance.BuildLocationRule != BuildLocationRule.HighWattBridgeTile) return;
            if (fail_reason != STRINGS.UI.TOOLTIPS.HELP_BUILDLOCATION_WIRECONNECTORS_OVERLAP) return;

            var link = source_go.GetComponent<UtilityNetworkLink>();
            if (link == null) return;
            link.GetCells(cell, orientation, out int linked_cell1, out int linked_cell2);

            var existingAtSource = Grid.Objects[cell, (int)ObjectLayer.Building];
            if (existingAtSource == null) return;
            var existingBuilding = existingAtSource.GetComponent<Building>();
            if (existingBuilding == null) return;
            if (existingBuilding.Def.BuildLocationRule != BuildLocationRule.HighWattBridgeTile) return;

            if (!IsSelfOrEmpty(linked_cell1, existingAtSource)) return;
            if (!IsSelfOrEmpty(linked_cell2, existingAtSource)) return;

            __result = true;
            fail_reason = null;
        }

        private static bool IsSelfOrEmpty(int cell, GameObject existing)
        {
            var occupant = Grid.Objects[cell, (int)ObjectLayer.WireConnectors];
            return occupant == null || occupant == existing;
        }
    }

    // While the replacement ghost exists, prevent MarkArea from stealing
    // WireConnectors ownership from the existing joint plate (and tagging
    // it with HasInvalidPorts). Capture state in Prefix, restore in
    // Postfix. The existing plate keeps the slots until it's deconstructed;
    // when the new BuildingComplete eventually spawns, MarkArea will see
    // empty slots and claim them normally.
    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.MarkArea))]
    public static class BuildingDef_MarkArea_Patch
    {
        public static void Prefix(BuildingDef __instance, int cell, Orientation orientation, ObjectLayer layer, GameObject go, out GameObject[] __state)
        {
            __state = null;
            if (__instance.BuildLocationRule != BuildLocationRule.HighWattBridgeTile) return;
            if (layer != __instance.ReplacementLayer) return;

            var link = go.GetComponent<UtilityNetworkLink>();
            if (link == null) return;
            link.GetCells(cell, orientation, out int linked_cell1, out int linked_cell2);

            __state = new GameObject[]
            {
                Grid.Objects[linked_cell1, (int)ObjectLayer.WireConnectors],
                Grid.Objects[linked_cell2, (int)ObjectLayer.WireConnectors],
            };
        }

        public static void Postfix(BuildingDef __instance, int cell, Orientation orientation, ObjectLayer layer, GameObject go, GameObject[] __state)
        {
            if (__state == null) return;

            var link = go.GetComponent<UtilityNetworkLink>();
            if (link == null) return;
            link.GetCells(cell, orientation, out int linked_cell1, out int linked_cell2);

            Grid.Objects[linked_cell1, (int)ObjectLayer.WireConnectors] = __state[0];
            Grid.Objects[linked_cell2, (int)ObjectLayer.WireConnectors] = __state[1];

            if (__state[0] != null && __state[0] != go) __state[0].RemoveTag(GameTags.HasInvalidPorts);
            if (__state[1] != null && __state[1] != go) __state[1].RemoveTag(GameTags.HasInvalidPorts);
        }
    }
}
