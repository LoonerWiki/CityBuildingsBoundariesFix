using System;
using System.Collections;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using Room = BasementRoom.RoomKind;

[BepInPlugin("local.balloonpump.checkcitybuildingsboundariesfix", "Check City Buildings Boundaries Fix", "1.0.1")]
public sealed class CheckCityBuildingsBoundariesFix : BaseUnityPlugin
{
    BalloonSimulator sim;
    BalloonBodyPhysics body;
    PhysicsHose hose;
    BasementRoom room;

    static T Get<T>(object obj, string name) => (T)AccessTools.Field(obj.GetType(), name).GetValue(obj);
    void Call(string name, params object[] args) => AccessTools.Method(typeof(BalloonSimulator), name).Invoke(sim, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var test = Run();
        while (true) {
            try { if (!test.MoveNext()) break; }
            catch (Exception e) {
                File.WriteAllText("result.txt", "FAIL: " + e + "\n");
                Application.Quit(1);
                yield break;
            }
            yield return test.Current;
        }
        File.WriteAllText("result.txt", "PASS: City street, stepped roofs, recovery, descent, grid size and room changes.\n");
        Application.Quit();
    }

    void Select(Room kind)
    {
        Call("SelectRoom", kind);
        Call("ResetGame");
    }

    void CheckRoom()
    {
        var street = room.InteriorBounds;
        var grid = Get<Vector3Int>(body, "cellCounts");
        Check(Mathf.Abs(street.size.x - 34f) < .01f && room.WalkBounds == street &&
              body.HoseRoomBounds == street, "City player or hose boundaries changed");
        Check(body.RoomBounds.size == Vector3.one * 2000 && body.RoomBounds.min.y == street.min.y &&
              Get<Bounds>(body, "interior") == body.RoomBounds, "Incorrect City balloon bounds or floor");
        Check(grid.x == 17 && grid.y == 30 && grid.z == 408, "Unexpected collision grid: " + grid);
        Check(Get<Vector3>(body, "obstacleOrigin") == street.min, "Street collision grid shifted");
        Check(room.CollisionBounds.Count == 154, "City props changed");
    }

    // Translate the entire connected rig, preserving the current dents and
    // velocities. Only the game solver can change its shape between samples.
    void Lift(float meters)
    {
        var delta = Vector3.up * meters;
        foreach (var field in new[] { "positions", "previous", "lastFramePositions" }) {
            var vertices = Get<Vector3[]>(body, field);
            for (int i = 0; i < vertices.Length; ++i) vertices[i] += delta;
        }
        body.Body.position += delta;
        Get<Rigidbody>(hose, "pump").position += delta;
        hose.ResetHose();
        Physics.SyncTransforms();
    }

    Vector3 Measure(string label)
    {
        Check(body.isActiveAndEnabled && body.IsEnchanted && hose.Connected, "Lost the active balloon");
        var vertices = body.GetComponent<MeshFilter>().sharedMesh.vertices;
        var world = body.transform.localToWorldMatrix;
        var bounds = new Bounds(world.MultiplyPoint3x4(vertices[0]), Vector3.zero);
        foreach (var p in vertices) bounds.Encapsulate(world.MultiplyPoint3x4(p));
        Logger.LogInfo($"{label}: center {bounds.center:F2}, visible dimensions {bounds.size:F2} m");
        return bounds.size;
    }

    IEnumerator Run()
    {
        var loading = AccessTools.PropertyGetter(typeof(BalloonSimulator), "IsLoading");
        while (!(sim = FindAnyObjectByType<BalloonSimulator>()) || (bool)loading.Invoke(sim, null))
            yield return null;
        Time.captureDeltaTime = .1f;
        room = Get<BasementRoom>(sim, "basement");
        body = Get<BalloonBodyPhysics>(sim, "balloonPhysics");
        hose = Get<PhysicsHose>(sim, "hosePhysics");
        Check(room.BalloonBounds == room.InteriorBounds, "Starting room changed");
        Select(Room.City);
        yield return new WaitForSeconds(.5f);
        CheckRoom();

        // Deliver 100 full volumes in one call, accounting for the pump's
        // initial ramp. Expansion itself still runs at the game's normal speed.
        var d = body.Definition;
        Check(d.name.StartsWith("Round"), "Expected Round");
        body.Enchant();
        float full = d.maximumVolume, rate = d.maximumPumpVolumePerStroke;
        float start = Get<float>(body, "requestedVolume"), growth = d.volumeGrowthPerStroke;
        float ramp = Mathf.Log(rate / (start * growth + d.minimumPumpVolume)) / growth;
        float atRate = (rate - d.minimumPumpVolume) / growth;
        Call("InjectAir", ramp + (100f * full - atRate) / rate, false);
        yield return new WaitForSeconds(20f);
        Check(Mathf.Abs(Get<float>(body, "requestedVolume") / full - 100f) < .01f, "Wrong fill");
        var street = Measure("Street");
        Check(Mathf.Abs(street.x - 34) < 1 && street.y > 48, "Balloon passed through storefronts");
        Lift(45);
        yield return new WaitForSeconds(.7f);
        float mid = Measure("Above the first setback").x;
        Check(mid > 36 && mid < 48, "Expected clearance on just one side");
        Lift(360);
        yield return new WaitForSeconds(.5f);
        var sky = Measure("Above the roofs");
        Check((sky - Vector3.one * 49.89f).magnitude < 1f, "Balloon stayed squashed");
        Lift(-405);
        yield return new WaitForSeconds(1.2f);
        Check(Mathf.Abs(Measure("Back on the street").x - 34) < 1, "Lost contact on descent");

        Call("ResetGame");
        Select(Room.OpenSpace);
        yield return new WaitForSeconds(.5f);
        Check(body.RoomBounds == room.InteriorBounds && room.BalloonBounds.size == Vector3.one * 1000 &&
              Get<Vector3Int>(body, "cellCounts") == Vector3Int.one, "City leaked into Open Space");
        Select(Room.City);
        yield return new WaitForSeconds(.5f);
        CheckRoom();
    }
}
