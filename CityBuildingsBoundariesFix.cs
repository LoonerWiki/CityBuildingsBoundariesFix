using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using UnityEngine;

[BepInPlugin(Id, Label, "1.0.1")]
public sealed class CityBuildingsBoundariesFix : BaseUnityPlugin
{
    const string Label = "City Buildings Boundaries Fix";
    // Plugin Manager uses the original ID to match updates across renames.
    const string Id = "local.balloonpump.citysky";
    const float SkySize = 2000f;
    static readonly ConditionalWeakTable<Transform, List<Bounds>> buildings =
        new ConditionalWeakTable<Transform, List<Bounds>>();
    static FieldInfo roomRoot;
    static Action<BasementRoom, Bounds> setBalloonBounds;

    static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(CityBuildingsBoundariesFix), name);

    void Awake()
    {
        var harmony = new Harmony(Id);
        try {
            var room = typeof(BasementRoom);
            roomRoot = AccessTools.Field(room, "room");
            setBalloonBounds = AccessTools.MethodDelegate<Action<BasementRoom, Bounds>>(
                AccessTools.PropertySetter(room, nameof(BasementRoom.BalloonBounds)));
            harmony.Patch(AccessTools.Method(room, "CityMesh"), postfix: Hook(nameof(RecordBuilding)));
            harmony.Patch(AccessTools.Method(typeof(BalloonBodyPhysics), "BuildCollisionGrid"),
                prefix: Hook(nameof(BuildStreetGrid)), finalizer: Hook(nameof(RestoreSky)));
            harmony.Patch(AccessTools.Method(room, "RefreshBalloonBounds"), postfix: Hook(nameof(OpenSky)));
        } catch (Exception e) {
            harmony.UnpatchSelf();
            Logger.LogError("Cannot install " + Label + " on this game version: " + e);
        }
    }

    // The game merges the buildings by material, then scales the whole city.
    // Save local boxes before merging, separately for each generated room.
    static void RecordBuilding(Transform ___room, string label, Mesh mesh)
    {
        if (label == "Building" || label == "Far building" || label == "End block")
            buildings.GetOrCreateValue(___room).Add(mesh.bounds);
    }

    static void OpenSky(BasementRoom __instance, Transform ___room)
    {
        if (__instance.CurrentRoom != BasementRoom.RoomKind.City || !___room ||
            !buildings.TryGetValue(___room, out _)) return;

        // Leave InteriorBounds and the Unity colliders alone: the player,
        // hose, pump and tied balloons still use the original street.
        var street = __instance.InteriorBounds;
        var center = street.center;
        var size = Vector3.Max(street.size, Vector3.one * SkySize);
        center.y = street.min.y + size.y * .5f;
        setBalloonBounds(__instance, new Bounds(center, size));
    }

    static Bounds WorldBlock(Transform root, Bounds local, Bounds street)
    {
        var min = root.TransformPoint(local.min);
        var max = root.TransformPoint(local.max);
        // Shop windows and trim project about 0.43 m beyond the masonry.
        // Keep the old contact line there, but follow the setbacks upstairs.
        if (min.x > street.max.x && min.x - street.max.x < 1f) min.x = street.max.x;
        if (max.x < street.min.x && street.min.x - max.x < 1f) max.x = street.min.x;
        if (min.z > street.max.z && min.z - street.max.z < 1f) min.z = street.max.z;
        if (max.z < street.min.z && street.min.z - max.z < 1f) max.z = street.min.z;
        var block = new Bounds();
        block.SetMinMax(min, max);
        return block;
    }

    static void AddBuildings(List<Bounds> obstacles, Transform root, List<Bounds> blocks, Bounds street)
    {
        // City builds each row in street order. A point squeezed into the
        // seam between two adjacent boxes can be pushed back and forth along
        // z. Cover the join with a box entirely inside their shared outline.
        Bounds previous = default;
        foreach (var local in blocks) {
            var block = WorldBlock(root, local, street);
            obstacles.Add(block);
            if (block.min.y > street.min.y + .01f) continue;
            if (Mathf.Abs(previous.max.z - block.min.z) < .01f &&
                Mathf.Approximately(previous.min.x, block.min.x) &&
                Mathf.Approximately(previous.max.x, block.max.x)) {
                var min = block.min;
                var max = block.max;
                min.z = previous.center.z;
                max.z = block.center.z;
                max.y = Mathf.Min(previous.max.y, max.y);
                var join = new Bounds();
                join.SetMinMax(min, max);
                obstacles.Add(join);
            }
            previous = block;
        }
    }

    static void BuildStreetGrid(BasementRoom ___roomGeometry, ref Bounds ___interior,
                                ref List<Bounds> boxes, out Bounds __state)
    {
        __state = ___interior;
        if (!___roomGeometry || ___roomGeometry.CurrentRoom != BasementRoom.RoomKind.City) return;

        // Grid construction and all three contact jobs clamp cell indices to
        // the edge, but test the full world-space box. Keep the dense grid
        // around the street props instead of allocating cells for empty sky.
        var street = ___roomGeometry.InteriorBounds;
        var top = street.min.y;
        foreach (var box in boxes) top = Mathf.Max(top, box.max.y);
        var max = street.max;
        max.y = Mathf.Min(max.y, top + 2f);
        ___interior.SetMinMax(street.min, max);

        var root = (Transform)roomRoot.GetValue(___roomGeometry);
        if (!root || !buildings.TryGetValue(root, out var blocks)) return;
        var obstacles = new List<Bounds>(boxes.Count + blocks.Count);
        obstacles.AddRange(boxes);
        AddBuildings(obstacles, root, blocks, street);
        boxes = obstacles;
    }

    static void RestoreSky(ref Bounds ___interior, Bounds __state) => ___interior = __state;
}
