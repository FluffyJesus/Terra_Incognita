using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace TerraIncognita
{
    /// <summary>
    /// The game's IslandDistanceTracker walks its island list one island per frame (a foreach with a yield inside)
    /// and only then writes GameState.distanceToLand — the "calm zone": OceanUpdaterCrest damps storm waves near land
    /// by it. Our islands register into that list when they are built (IslandHorizon.Start), all in one frame; if that
    /// frame fell inside the walk, the foreach threw "collection was modified", the coroutine died with `updating` left
    /// true, and distanceToLand stayed at the load's 999999 for the rest of the session: full storm waves over every
    /// pier. Replaced by the same measurement over a copy of the list, all in one frame (80 distances: nothing), skipping
    /// destroyed islands.
    /// </summary>
    [HarmonyPatch(typeof(IslandDistanceTracker), "UpdateDistance")]
    internal static class DistanceTrackerFix
    {
        private static bool Prefix(IslandDistanceTracker __instance, ref IEnumerator __result)
        {
            __result = Measure(__instance);
            return false;
        }

        private static IEnumerator Measure(IslandDistanceTracker tracker)
        {
            yield return null;
            float closest = 100000000f;
            try
            {
                var me = Refs.observerMirror ? Refs.observerMirror.transform.position : (Vector3?)null;
                if (me.HasValue)
                    foreach (var island in tracker.islands.ToArray())
                    {
                        if (!island) continue;
                        float d = Vector3.Distance(island.GetPosition(), me.Value);
                        if (d < closest) closest = d;
                    }
                if (me.HasValue) GameState.distanceToLand = closest;
            }
            finally { Traverse.Create(tracker).Field("updating").SetValue(false); }
        }
    }
}
