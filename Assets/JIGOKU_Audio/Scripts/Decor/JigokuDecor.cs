using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Finds good spots and places the traps and dolls:
//   Level 2 maze: lava jumps across straight corridors, spike walls and flame jets on corridor walls,
//                 dolls in dead ends. Stays 6 m away from the stairs, quiz doors, key, key door, goal, checkpoints.
//   Level 1: a doll next to each checkpoint platform.
// Used automatically at Play (same spots every time), or once from Tools > JIGOKU > Place Traps & Dolls
// to put them into the scene so you can move / delete them by hand.
public static class JigokuDecor
{
    public const string RootName = "JIGOKU Traps & Dolls";

    public static GameObject Place(int lavaJumps = 3, int spikeWalls = 4, int flameJets = 3, int mazeDolls = 3)
    {
        var existing = GameObject.Find(RootName);
        if (existing != null) return existing;
        Physics.SyncTransforms();

        var root = new GameObject(RootName);
        PlaceMaze(root.transform, lavaJumps, spikeWalls, flameJets, mazeDolls);
        PlaceLevel1Dolls(root.transform);
        return root;
    }

    static Transform FindPath(string rootName, string path)
    {
        var r = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                      .FirstOrDefault(t => t.parent == null && t.name == rootName);
        return r == null ? null : (string.IsNullOrEmpty(path) ? r : r.Find(path));
    }

    const int Mask = ~0;
    static float Dist(Vector3 p, Vector3 d, float max = 14f)
        => Physics.Raycast(p, d, out RaycastHit h, max, Mask, QueryTriggerInteraction.Ignore) ? h.distance : max;

    static void PlaceMaze(Transform parent, int lavaN, int spikeN, int flameN, int dollN)
    {
        var maze = FindPath("Level 2", "Maze");
        if (maze == null) return;
        var rends = maze.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
        float floorY = b.min.y;

        // places we must keep clear
        var avoid = new List<Vector3>();
        var level2 = FindPath("Level 2", null);
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n == "MathDoor" || n == "KeyDoor" || n == "KeyItem" || n == "LevelGoal") avoid.Add(mb.transform.position);
        }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.CompareTag("Checkpoint") || (level2 != null && t.parent == level2 && (t.name.StartsWith("Stairs") || t.name.StartsWith("Goal"))))
                avoid.Add(t.position);

        var rnd = new System.Random(6767);
        var points = new List<Vector3>();
        for (float x = b.min.x + 1f; x < b.max.x - 1f; x += 1f)
            for (float z = b.min.z + 1f; z < b.max.z - 1f; z += 1f)
                points.Add(new Vector3(x, floorY + 1f, z));
        points = points.OrderBy(_ => rnd.Next()).ToList();

        var used = new List<Vector3>();
        System.Func<Vector3, float, bool> Clear = (q, r) => avoid.All(a => Flat(a - q) > 6f) && used.All(u => Flat(u - q) > r);
        int lava = 0, spikes = 0, flames = 0, dolls = 0;

        foreach (var p in points)
        {
            if (Physics.CheckSphere(p, 0.45f, Mask, QueryTriggerInteraction.Ignore)) continue;              // inside a wall
            if (!Physics.Raycast(p, Vector3.down, 1.6f, Mask, QueryTriggerInteraction.Ignore)) continue;    // no floor
            float n = Dist(p, Vector3.forward), s = Dist(p, Vector3.back), e = Dist(p, Vector3.right), w = Dist(p, Vector3.left);

            // dead end -> doll facing the way out
            int closed = (n < 1.6f ? 1 : 0) + (s < 1.6f ? 1 : 0) + (e < 1.6f ? 1 : 0) + (w < 1.6f ? 1 : 0);
            if (closed == 3 && dolls < dollN && Clear(p, 7f))
            {
                Vector3 open = n >= 1.6f ? Vector3.forward : s >= 1.6f ? Vector3.back : e >= 1.6f ? Vector3.right : Vector3.left;
                var d = Make(parent, dolls % 3 == 1 ? "Toy Dino" : "Cymbal Monkey", Ground(p), open);
                var doll = d.AddComponent<SoundDoll>();
                doll.kind = dolls % 3 == 1 ? SoundDoll.Kind.ToyDino : SoundDoll.Kind.CymbalMonkey;
                d.transform.localScale = Vector3.one * 1.3f;
                used.Add(p); dolls++;
                continue;
            }

            // straight corridor along X or Z
            bool alongX = n + s >= 1.8f && n + s <= 4.6f && e >= 3f && w >= 3f;
            bool alongZ = e + w >= 1.8f && e + w <= 4.6f && n >= 3f && s >= 3f;
            if (!alongX && !alongZ) continue;
            Vector3 along = alongX ? Vector3.right : Vector3.forward;
            Vector3 side = alongX ? Vector3.forward : Vector3.right;
            float sideA = alongX ? n : e, sideB = alongX ? s : w, ahead = alongX ? Mathf.Min(e, w) : Mathf.Min(n, s);
            float width = sideA + sideB;
            Vector3 center = p + side * (sideA - sideB) * 0.5f;

            if (lava < lavaN && ahead >= 4.4f && Clear(center, 9f))
            {
                var go = Make(parent, "Lava Jump", Ground(center), along);
                var t = go.AddComponent<LavaJumpTrap>();
                t.width = width - 0.05f; t.length = 5.5f;
                used.Add(center); lava++;
            }
            else if (spikes < spikeN && Clear(center, 8f))
            {
                bool useA = rnd.Next(2) == 0;
                Vector3 wallPt = center + side * (useA ? width / 2 - 0.04f : -width / 2 + 0.04f);
                var go = Make(parent, "Spike Wall", Ground(wallPt), useA ? -side : side);
                var t = go.AddComponent<SpikeWallTrap>();
                t.size = new Vector2(1.8f, 1.7f); t.reach = Mathf.Min(1.2f, width * 0.55f); t.offset = spikes * 0.9f;
                used.Add(center); spikes++;
            }
            else if (flames < flameN && width >= 2f && Clear(center, 8f))
            {
                bool useA = rnd.Next(2) == 0;
                Vector3 wallPt = center + side * (useA ? width / 2 - 0.04f : -width / 2 + 0.04f);
                var go = Make(parent, "Flame Jet", Ground(wallPt), useA ? -side : side);
                var t = go.AddComponent<FlameJetTrap>();
                t.length = width - 0.2f; t.offset = flames * 1.3f;
                used.Add(center); flames++;
            }
            if (lava >= lavaN && spikes >= spikeN && flames >= flameN && dolls >= dollN) break;
        }
    }

    static void PlaceLevel1Dolls(Transform parent)
    {
        var l1 = FindPath("Level 1", null);
        if (l1 == null) return;
        int i = 0;
        foreach (var t in l1.GetComponentsInChildren<Transform>(true).Where(t => t.CompareTag("Checkpoint")))
        {
            foreach (float sx in new[] { 1.8f, -1.8f })
            {
                Vector3 probe = t.position + t.right * sx + Vector3.up * 3f;
                if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 8f, Mask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.CompareTag("FallZone")) continue;
                var go = Make(parent, i % 2 == 0 ? "Cymbal Monkey" : "Toy Dino", hit.point, -t.right * Mathf.Sign(sx));
                var d = go.AddComponent<SoundDoll>();
                d.kind = i % 2 == 0 ? SoundDoll.Kind.CymbalMonkey : SoundDoll.Kind.ToyDino;
                d.wakeDistance = 6f;
                i++;
                break;
            }
        }
    }

    static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

    static Vector3 Ground(Vector3 p)
        => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 4f, Mask, QueryTriggerInteraction.Ignore) ? h.point : p - Vector3.up;

    static GameObject Make(Transform parent, string name, Vector3 pos, Vector3 forward)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        return go;
    }
}
