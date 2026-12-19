using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using Jigoku.Level3;

// Tools > JIGOKU > Setup Sound and Effects
// Wires every sound and effect into the open scene (lvl123). Safe to run again: it never adds duplicates
// and never overwrites a sound a teammate already assigned. Everything can be undone with Ctrl/Cmd+Z.
public static class JigokuSetup
{
    const string Root = "Assets/JIGOKU_Audio";
    const string Music = Root + "/Audio/Music/";
    const string Amb = Root + "/Audio/Ambience/";
    const string Sfx = Root + "/Audio/SFX/";
    const string FxDir = Root + "/FX/";

    static StringBuilder log;
    static int changes;

    [MenuItem("Tools/JIGOKU/Setup Sound and Effects")]
    public static void Run()
    {
        var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm == null)
        {
            EditorUtility.DisplayDialog("JIGOKU Setup",
                "No GameManager in the open scene.\n\nOpen Assets/lvl123.unity first, then run this again.", "OK");
            return;
        }

        log = new StringBuilder(); changes = 0;
        Undo.SetCurrentGroupName("JIGOKU Sound & Effects Setup");
        int group = Undo.GetCurrentGroup();

        FixImportSettings();
        var mats = MakeMaterials();
        var sm = SetupSoundManager(mats);
        SetupPlayer();
        SetupAmbience(mats);
        SetupLevel2(mats);
        SetupLevel3(sm, mats);
        SetupCheckpoints(mats);
        SetupV2(sm, mats);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);

        Debug.Log("[JIGOKU Setup]\n" + log);
        EditorUtility.DisplayDialog("JIGOKU Setup done",
            changes + " things set up.\n\nFull list in the Console.\nNow SAVE the scene (Ctrl/Cmd+S) and press Play.", "Nice");
    }

    [MenuItem("Tools/JIGOKU/Select SoundManager (volumes and clips)")]
    static void SelectManager()
    {
        var sm = Object.FindFirstObjectByType<SoundManager>(FindObjectsInactive.Include);
        if (sm != null) { Selection.activeObject = sm.gameObject; EditorGUIUtility.PingObject(sm.gameObject); }
        else EditorUtility.DisplayDialog("JIGOKU", "No SoundManager yet. Run Setup first.", "OK");
    }

    // ---------------------------------------------------------------- helpers
    static void Note(string s) { log.AppendLine("• " + s); changes++; }

    static AudioClip Clip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (c == null) log.AppendLine("  (missing clip: " + path + ")");
        return c;
    }

    // Finds a clip by file name anywhere under a folder (for the Level 3 team's own sounds)
    static AudioClip FindClip(string fileName, string folder = "Assets/Level3")
    {
        foreach (var f in new[] { folder, "Assets" })
        {
            if (!AssetDatabase.IsValidFolder(f)) continue;
            foreach (var g in AssetDatabase.FindAssets(fileName + " t:AudioClip", new[] { f }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == fileName)
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            }
        }
        return null;
    }

    static void SetClip(ref AudioClip field, string path) { if (field == null) field = Clip(path); }

    static void Begin(Object o) => Undo.RecordObject(o, "JIGOKU Setup");
    static void End(Object o)
    {
        EditorUtility.SetDirty(o);
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    static T Ensure<T>(GameObject go, out bool added) where T : Component
    {
        var c = go.GetComponent<T>();
        added = c == null;
        if (added) c = Undo.AddComponent<T>(go);
        return c;
    }

    static IEnumerable<T> All<T>() where T : Object =>
        Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
              .Where(o => !EditorUtility.IsPersistent(o));

    static IEnumerable<GameObject> AllGameObjects() => All<Transform>().Select(t => t.gameObject);

    static AudioSource Make3DSource(GameObject go, float maxDist = 20f)
    {
        var src = Undo.AddComponent<AudioSource>(go);
        src.playOnAwake = false;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f;
        src.maxDistance = maxDist;
        src.dopplerLevel = 0f;
        End(src);
        return src;
    }

    static void AddListenerOnce(UnityEvent ev, Object owner, Object target, UnityAction call, string method)
    {
        if (ev == null) return;
        for (int i = 0; i < ev.GetPersistentEventCount(); i++)
            if (ev.GetPersistentTarget(i) == target && ev.GetPersistentMethodName(i) == method) return;
        Begin(owner);
        UnityEventTools.AddPersistentListener(ev, call);
        End(owner);
        Note(owner.name + ": event → SoundManager." + method);
    }

    // ---------------------------------------------------------------- 1. import settings
    static void FixImportSettings()
    {
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) continue;
            var s = ai.defaultSampleSettings;
            bool music = path.Contains("/Music/"), amb = path.Contains("/Ambience/");
            var wantLoad = music ? AudioClipLoadType.Streaming : amb ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            var wantFmt = (music || amb) ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            if (s.loadType == wantLoad && s.compressionFormat == wantFmt) continue;
            s.loadType = wantLoad;
            s.compressionFormat = wantFmt;
            s.quality = 0.6f;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = music;
            ai.SaveAndReimport();
            n++;
        }
        if (n > 0) Note("Audio import settings fixed on " + n + " files (music streams, SFX load instantly)");
    }

    // ---------------------------------------------------------------- 2. particle materials
    struct Mats { public Material add, alpha; }

    static Mats MakeMaterials()
    {
        var texPath = FxDir + "fx_softdot.png";
        var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (ti != null && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
        {
            ti.alphaIsTransparency = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        return new Mats
        {
            add = MakeMat(FxDir + "FX_Additive.mat", "Legacy Shaders/Particles/Additive", tex),
            alpha = MakeMat(FxDir + "FX_AlphaBlended.mat", "Legacy Shaders/Particles/Alpha Blended", tex)
        };
    }

    static Material MakeMat(string path, string shader, Texture2D tex)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var sh = Shader.Find(shader);
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        m = new Material(sh) { mainTexture = tex };
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        AssetDatabase.CreateAsset(m, path);
        Note("Created particle material " + System.IO.Path.GetFileName(path));
        return m;
    }

    // ---------------------------------------------------------------- 3. SoundManager
    static SoundManager SetupSoundManager(Mats mats)
    {
        var sm = Object.FindFirstObjectByType<SoundManager>(FindObjectsInactive.Include);
        if (sm == null)
        {
            var go = new GameObject("SoundManager");
            Undo.RegisterCreatedObjectUndo(go, "SoundManager");
            sm = go.AddComponent<SoundManager>();
            Note("Created SoundManager object");
        }
        Begin(sm);
        SetClip(ref sm.titleMusic, Music + "music_title.ogg");
        SetClip(ref sm.level1Music, Music + "music_level1.ogg");
        SetClip(ref sm.level2Music, Music + "music_level2.ogg");
        SetClip(ref sm.level3Music, Music + "music_level3.ogg");
        SetClip(ref sm.gameOverMusic, Music + "music_gameover.ogg");
        SetClip(ref sm.winMusic, Music + "music_win.ogg");
        SetClip(ref sm.loseLife, Sfx + "lose_life.wav");
        SetClip(ref sm.levelCleared, Sfx + "level_cleared.wav");
        SetClip(ref sm.gameOver, Sfx + "game_over.wav");
        SetClip(ref sm.win, Sfx + "win.wav");
        SetClip(ref sm.timerTick, Sfx + "timer_tick.wav");
        SetClip(ref sm.buttonClick, Sfx + "ui_click.wav");
        SetClip(ref sm.keyPickup, Sfx + "key_pickup.wav");
        SetClip(ref sm.doorLocked, Sfx + "door_locked.wav");
        SetClip(ref sm.doorUnlock, Sfx + "door_unlock.wav");
        SetClip(ref sm.escaped, Sfx + "escaped.wav");
        SetClip(ref sm.timeUp, Sfx + "time_up.wav");
        SetClip(ref sm.quizCorrect, Sfx + "quiz_correct.wav");
        SetClip(ref sm.quizWrong, Sfx + "quiz_wrong.wav");
        SetClip(ref sm.checkpoint, Sfx + "checkpoint.wav");
        SetClip(ref sm.hintKeyPickup, Sfx + "key_pickup.wav");
        SetClip(ref sm.hintLocked, Sfx + "door_locked.wav");
        SetClip(ref sm.heartbeat, Sfx + "heartbeat.wav");
        if (sm.alarm == null) sm.alarm = FindClip("Alarm");
        if (sm.fxAdditiveMaterial == null) sm.fxAdditiveMaterial = mats.add;
        if (sm.fxAlphaMaterial == null) sm.fxAlphaMaterial = mats.alpha;
        End(sm);
        Note("SoundManager: music for every level + all game sounds assigned");

        Ensure<LevelAtmosphere>(sm.gameObject, out bool added);
        if (added) Note("LevelAtmosphere added (fog per level)");
        return sm;
    }

    // ---------------------------------------------------------------- 4. Player
    static void SetupPlayer()
    {
        var pm = Object.FindFirstObjectByType<PlayerMove>(FindObjectsInactive.Include);
        if (pm == null) { log.AppendLine("  (no PlayerMove found: skipped player sounds)"); return; }
        var ps = Ensure<PlayerSFX>(pm.gameObject, out bool added);
        Begin(ps);
        if (ps.footsteps == null || ps.footsteps.Length == 0 || ps.footsteps.All(c => c == null))
            ps.footsteps = Enumerable.Range(1, 4).Select(i => Clip(Sfx + "footstep_" + i + ".wav")).ToArray();
        if (ps.jump == null) ps.jump = Clip(Sfx + "jump.wav");
        if (ps.land == null) ps.land = Clip(Sfx + "land.wav");
        if (ps.hazardDeath == null) ps.hazardDeath = Clip(Sfx + "lava_death.wav");
        if (ps.fellOffWorld == null) ps.fellOffWorld = Clip(Sfx + "fall_whoosh.wav");
        End(ps);
        Note("Player: footsteps, jump, land, lava death, fall" + (added ? " (PlayerSFX added)" : ""));
    }

    // ---------------------------------------------------------------- 5. ambience + fire
    static void Loop(GameObject go, string clip, float vol, float dist, float full, bool area = false)
    {
        var a = Ensure<AmbientLoop3D>(go, out bool added);
        if (!added && a.clip != null) return;
        Begin(a);
        a.clip = Clip(Amb + clip); a.volume = vol; a.hearFromDistance = dist; a.fullVolumeWithin = full; a.areaMode = area;
        End(a);
        Note(go.name + ": looping sound " + clip);
    }

    static void Fire(GameObject go, Mats mats, float size)
    {
        var f = Ensure<FireFX>(go, out bool added);
        if (!added) return;
        Begin(f); f.additiveMaterial = mats.add; f.alphaMaterial = mats.alpha; f.size = size; End(f);
        Note(go.name + ": fire effect");
    }

    static void SetupAmbience(Mats mats)
    {
        foreach (var go in AllGameObjects())
        {
            string n = go.name;
            if (n == "Lava") Loop(go, "amb_lava.ogg", 0.6f, 18f, 3f, true);
            else if (n == "Maze") Loop(go, "amb_maze_wind.ogg", 0.4f, 12f, 2f, true);
            else if (n.StartsWith("Level 3 - Ashford Town")) Loop(go, "amb_town.ogg", 0.4f, 15f, 3f, true);
            else if (n.StartsWith("Torch") && (go.transform.parent == null || !go.transform.parent.name.StartsWith("Torch")))
            {
                Loop(go, "amb_fire.ogg", 0.35f, 7f, 1.5f);
                Fire(go, mats, 1f);
            }
        }
        foreach (var mf in All<MachineFire>())
            Loop(mf.gameObject, "amb_fire.ogg", 0.5f, 12f, 2f);
    }

    // ---------------------------------------------------------------- 6. Level 2
    static void SetupLevel2(Mats mats)
    {
        foreach (var key in All<KeyItem>())
        {
            var s = Ensure<SparkleFX>(key.gameObject, out bool added);
            if (added) { Begin(s); s.additiveMaterial = mats.add; End(s); Note(key.name + ": sparkle effect"); }
        }
    }

    // ---------------------------------------------------------------- 7. Level 3
    static void SetupLevel3(SoundManager sm, Mats mats)
    {
        var shutter = FindClip("Shutter");
        var sw = FindClip("Switch");
        var alarm = FindClip("Alarm");
        var windowHit = FindClip("WindowHit");
        var creak = Clip(Sfx + "door_creak.wav");
        var locked = Clip(Sfx + "door_locked.wav");

        foreach (var es in All<EscapeSequence>())
        {
            Begin(es);
            if (es.alarm == null && alarm != null)
            {
                var src = Make3DSource(es.gameObject, 500f);
                src.spatialBlend = 0f; src.loop = true; src.clip = alarm; src.volume = 0.6f;
                es.alarm = src;
                Note(es.name + ": alarm sound (Alarm.wav)");
            }
            End(es);
            AddListenerOnce(es.onEscapeStarted, es, sm, sm.PlayEscapeStartFlash, nameof(SoundManager.PlayEscapeStartFlash));
            AddListenerOnce(es.onEscaped, es, sm, sm.PlayEscaped, nameof(SoundManager.PlayEscaped));
            AddListenerOnce(es.onTimeUp, es, sm, sm.PlayTimeUp, nameof(SoundManager.PlayTimeUp));
        }

        int doors = 0;
        foreach (var d in All<Door>())
        {
            Begin(d);
            bool changed = false;
            if (d.audioSource == null) { d.audioSource = Make3DSource(d.gameObject, 25f); changed = true; }
            bool slide = d.motion == Door.MotionType.Slide;
            if (d.openClip == null) { d.openClip = slide ? shutter : creak; changed = true; }
            if (d.closeClip == null) { d.closeClip = slide ? shutter : creak; changed = true; }
            if (d.lockedClip == null) { d.lockedClip = locked; changed = true; }
            End(d);
            if (changed) doors++;
        }
        if (doors > 0) Note(doors + " Level 3 doors/gates: open, close and locked sounds");

        int levers = 0;
        foreach (var l in All<Lever>())
        {
            Begin(l);
            bool changed = false;
            if (l.audioSource == null) { l.audioSource = Make3DSource(l.gameObject, 20f); changed = true; }
            if (l.pullClip == null && sw != null) { l.pullClip = sw; changed = true; }
            End(l);
            if (changed) levers++;
        }
        if (levers > 0) Note(levers + " levers: pull sound (Switch.wav)");

        foreach (var sc in All<Level3Scare>())
        {
            if (sc.impact != null || windowHit == null) continue;
            Begin(sc);
            var src = Make3DSource(sc.gameObject, 30f); src.clip = windowHit;
            sc.impact = src;
            End(sc);
            Note(sc.name + ": jump-scare impact (WindowHit.wav)");
        }

        int keys = 0;
        foreach (var k in All<KeyPickup>())
        {
            var s = Ensure<SparkleFX>(k.gameObject, out bool added);
            if (added) { Begin(s); s.additiveMaterial = mats.add; End(s); keys++; }
        }
        if (keys > 0) Note(keys + " Level 3 keys: sparkle effect");
    }

    // ---------------------------------------------------------------- 9. version 2: zombies, timer, leaderboard, visuals
    const string Shd = Root + "/Shaders/";

    static void SetupV2(SoundManager sm, Mats mats)
    {
        // new sounds on SoundManager
        Begin(sm);
        SetClip(ref sm.uiHover, Sfx + "ui_hover.wav");
        SetClip(ref sm.uiType, Sfx + "ui_type.wav");
        SetClip(ref sm.splitDing, Sfx + "split_ding.wav");
        SetClip(ref sm.newRecord, Sfx + "new_record.wav");
        SetClip(ref sm.cartRoll, Amb + "cart_roll_loop.ogg");
        SetClip(ref sm.cartDock, Sfx + "cart_dock.wav");
        SetClip(ref sm.doorMetalGate, Sfx + "door_metal_gate.wav");
        SetClip(ref sm.doorWoodHeavy, Sfx + "door_wood_heavy.wav");
        var oldUnlock = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "door_unlock.wav");
        if (sm.doorUnlock == null || sm.doorUnlock == oldUnlock) sm.doorUnlock = Clip(Sfx + "door_stone_heavy.wav");
        End(sm);
        Note("SoundManager: UI hover/typing, level-time ding, new-record, cart, heavier doors");

        // player: bone crack + hurt
        var pm = Object.FindFirstObjectByType<PlayerMove>(FindObjectsInactive.Include);
        if (pm != null)
        {
            var ps = Ensure<PlayerSFX>(pm.gameObject, out _);
            Begin(ps);
            if (ps.boneCrack == null) ps.boneCrack = Clip(Sfx + "bone_crack.wav");
            if (ps.hurt == null || ps.hurt.Length == 0 || ps.hurt.All(c => c == null))
                ps.hurt = new[] { Clip(Sfx + "player_hurt_1.wav"), Clip(Sfx + "player_hurt_2.wav") };
            End(ps);
            Note("Player: bone crack after big drops, hurt sounds when zombies hit");
        }

        // zombies
        var zd = Ensure<ZombieDirector>(sm.gameObject, out bool zAdded);
        Begin(zd);
        if (zd.groans == null || zd.groans.Length == 0) zd.groans = Enumerable.Range(1, 4).Select(i => Clip(Sfx + "zombie_groan_" + i + ".wav")).ToArray();
        if (zd.growls == null || zd.growls.Length == 0) zd.growls = new[] { Clip(Sfx + "zombie_growl_1.wav"), Clip(Sfx + "zombie_growl_2.wav") };
        if (zd.steps == null || zd.steps.Length == 0) zd.steps = Enumerable.Range(1, 3).Select(i => Clip(Sfx + "zombie_step_" + i + ".wav")).ToArray();
        if (zd.scream == null) zd.scream = Clip(Sfx + "zombie_scream.wav");
        if (zd.bite == null) zd.bite = Clip(Sfx + "zombie_bite.wav");
        if (zd.death == null) zd.death = Clip(Sfx + "zombie_death.wav");
        if (zd.heartbeat == null) zd.heartbeat = Clip(Sfx + "heartbeat.wav");
        End(zd);
        Note("Zombies: moans, growls, scream on sight, bite, death, footsteps, glowing eyes, faster chase" + (zAdded ? " (ZombieDirector added)" : ""));

        // timer + leaderboard
        Ensure<RunTimer>(sm.gameObject, out bool a1);
        Ensure<Leaderboard>(sm.gameObject, out bool a2);
        Ensure<LeaderboardUI>(sm.gameObject, out bool a3);
        if (a1 || a2 || a3) Note("Per-level stopwatch, name entry and leaderboard added (set the online database URL on SoundManager → Leaderboard)");

        // atmosphere particles
        var at = Ensure<AtmosphereFX>(sm.gameObject, out bool a4);
        if (a4) { Begin(at); at.additiveMaterial = mats.add; at.alphaMaterial = mats.alpha; End(at); Note("Floating embers / dust / ash per level"); }

        // camera effects
        var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
        if (cam != null)
        {
            var fx = Ensure<ScreenFX>(cam.gameObject, out bool a5);
            Begin(fx);
            if (fx.shader == null) fx.shader = AssetDatabase.LoadAssetAtPath<Shader>(Shd + "JigokuScreenFX.shader");
            End(fx);
            if (a5) Note(cam.name + ": bloom glow, colour grade per level, vignette, film grain, danger edge");
        }

        // walls
        var rock = WallMaterial("JIGOKU_LavaRock.mat", "jigoku_lavarock", new Color(4.5f, 1.1f, 0.18f), 0.22f, 0.35f, 0.45f);
        var stone = WallMaterial("JIGOKU_MazeStone.mat", "jigoku_mazestone", new Color(0.35f, 1.1f, 2.2f), 0.35f, 0.18f, 0.6f);
        int w1 = SwapUnder("Level 1/Environment/TowerWalls", rock, false);
        int w2 = SwapUnder("Level 2/Maze", stone, true);
        if (w1 > 0) Note(w1 + " Level 1 walls: volcanic rock with glowing lava veins");
        if (w2 > 0) Note(w2 + " Level 2 maze walls: dark stone with faint glowing cracks");
    }

    static Material WallMaterial(string file, string tex, Color glow, float scale, float pulseSpeed, float pulseAmount)
    {
        string path = FxDir + file;
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var sh = AssetDatabase.LoadAssetAtPath<Shader>(Shd + "JigokuGlowRock.shader");
        if (sh == null) sh = Shader.Find("JIGOKU/Triplanar Glow Rock");
        if (sh == null) { log.AppendLine("  (glow rock shader missing)"); return null; }
        m = new Material(sh);
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(FxDir + tex + "_albedo.png"));
        m.SetTexture("_VeinTex", AssetDatabase.LoadAssetAtPath<Texture2D>(FxDir + tex + "_veins.png"));
        m.SetColor("_GlowColor", glow);
        m.SetFloat("_Scale", scale);
        m.SetFloat("_PulseSpeed", pulseSpeed);
        m.SetFloat("_PulseAmount", pulseAmount);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(m, path);
        Note("Created wall material " + file);
        return m;
    }

    // Replaces the material on the renderers under a hierarchy path.
    // mostCommonOnly: only swap the material most of them share (keeps decorations as they are).
    static int SwapUnder(string hierarchyPath, Material mat, bool mostCommonOnly)
    {
        if (mat == null) return 0;
        string[] parts = hierarchyPath.Split('/');
        var root = AllGameObjects().FirstOrDefault(g => g.name == parts[0] && g.transform.parent == null);
        Transform t = root != null ? root.transform : null;
        for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);
        if (t == null) { log.AppendLine("  (not found: " + hierarchyPath + ")"); return 0; }

        var rends = t.GetComponentsInChildren<MeshRenderer>(true);
        Material common = null;
        if (mostCommonOnly)
            common = rends.Where(r => r.sharedMaterial != null && r.sharedMaterial != mat)
                          .GroupBy(r => r.sharedMaterial).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        int n = 0;
        foreach (var r in rends)
        {
            if (r.sharedMaterial == mat || r.sharedMaterials.Length != 1) continue;
            if (mostCommonOnly && r.sharedMaterial != common) continue;
            Begin(r);
            r.sharedMaterial = mat;
            End(r);
            n++;
        }
        return n;
    }

    [MenuItem("Tools/JIGOKU/Undo wall materials (restore originals)")]
    static void RestoreWalls()
    {
        EditorUtility.DisplayDialog("JIGOKU", "Use Edit → Undo (Ctrl/Cmd+Z) right after Setup, or drag the old material back.\n\nOriginal materials: Level1/Materials/Mat_Rock (Level 1 walls) and the maze wall material in Level2.", "OK");
    }

    // ---------------------------------------------------------------- 8. checkpoints
    static void SetupCheckpoints(Mats mats)
    {
        var targets = new HashSet<GameObject>();
        foreach (var go in AllGameObjects())
            if (go.CompareTag("Checkpoint")) targets.Add(go);
        foreach (var c in All<Checkpoint>()) targets.Add(c.gameObject);

        int n = 0;
        foreach (var go in targets)
        {
            var g = Ensure<GlowRingFX>(go, out bool added);
            if (added) { Begin(g); g.additiveMaterial = mats.add; End(g); n++; }
        }
        if (n > 0) Note(n + " checkpoints: golden glow effect");
    }
}
