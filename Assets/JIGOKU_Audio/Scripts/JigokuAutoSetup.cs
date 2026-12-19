using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs by itself every time a scene with the GameManager starts (no menu needed):
//  - makes sure there is a SoundManager with every JIGOKU component on it
//  - fills any EMPTY sound slot from Resources/JIGOKU (never replaces a sound someone chose)
//  - adds the player sounds, camera effects, emotes and the dark horror walls
// So after a git pull everything works straight away, even if nobody ran Tools > JIGOKU > Setup.
public static class JigokuAutoSetup
{
    const string Res = "JIGOKU/";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Run();
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Run();

    public static AudioClip Sfx(string n) => Resources.Load<AudioClip>(Res + "SFX/" + n);
    static AudioClip Amb(string n) => Resources.Load<AudioClip>(Res + "Ambience/" + n);
    static AudioClip Mus(string n) => Resources.Load<AudioClip>(Res + "Music/" + n);
    static void F(ref AudioClip slot, AudioClip c) { if (slot == null) slot = c; }
    static void F(ref AudioClip[] slot, params AudioClip[] c)
    {
        if (slot == null || slot.Length == 0 || slot.All(x => x == null)) slot = c.Where(x => x != null).ToArray();
    }
    static T Ensure<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void Run()
    {
        var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm == null) return;

        var sm = Object.FindFirstObjectByType<SoundManager>(FindObjectsInactive.Include);
        if (sm == null) sm = new GameObject("SoundManager").AddComponent<SoundManager>();
        FillSoundManager(sm);

        var go = sm.gameObject;
        Ensure<LevelAtmosphere>(go);
        FillZombies(Ensure<ZombieDirector>(go));
        Ensure<RunTimer>(go);
        Ensure<Leaderboard>(go);
        Ensure<LeaderboardUI>(go);
        Ensure<AtmosphereFX>(go);
        Ensure<JigokuLateApply>(go);
        FillEmotes(Ensure<EmoteSystem>(go));

        var pm = Object.FindFirstObjectByType<PlayerMove>(FindObjectsInactive.Include);
        if (pm != null) FillPlayer(Ensure<PlayerSFX>(pm.gameObject));

        var cam = Camera.main;
        if (cam != null) Ensure<ScreenFX>(cam.gameObject);

        JigokuWalls.Apply();
        JigokuDecor.Place();          // traps & dolls (skipped if they were placed into the scene by hand)
    }

    static void FillSoundManager(SoundManager s)
    {
        F(ref s.titleMusic, Mus("music_title")); F(ref s.level1Music, Mus("music_level1"));
        F(ref s.level2Music, Mus("music_level2")); F(ref s.level3Music, Mus("music_level3"));
        F(ref s.gameOverMusic, Mus("music_gameover")); F(ref s.winMusic, Mus("music_win"));
        F(ref s.loseLife, Sfx("lose_life")); F(ref s.levelCleared, Sfx("level_cleared"));
        F(ref s.gameOver, Sfx("game_over")); F(ref s.win, Sfx("win")); F(ref s.timerTick, Sfx("timer_tick"));
        F(ref s.buttonClick, Sfx("ui_click")); F(ref s.uiHover, Sfx("ui_hover")); F(ref s.uiType, Sfx("ui_type"));
        F(ref s.splitDing, Sfx("split_ding")); F(ref s.newRecord, Sfx("new_record"));
        F(ref s.keyPickup, Sfx("key_pickup")); F(ref s.doorLocked, Sfx("door_locked"));
        F(ref s.doorUnlock, Sfx("door_stone_heavy"));
        F(ref s.escaped, Sfx("escaped")); F(ref s.timeUp, Sfx("time_up"));
        F(ref s.quizCorrect, Sfx("quiz_correct")); F(ref s.quizWrong, Sfx("quiz_wrong"));
        F(ref s.checkpoint, Sfx("checkpoint")); F(ref s.hintKeyPickup, Sfx("key_pickup")); F(ref s.hintLocked, Sfx("door_locked"));
        F(ref s.heartbeat, Sfx("heartbeat"));
        F(ref s.cartRoll, Amb("cart_roll_loop")); F(ref s.cartDock, Sfx("cart_dock"));
        F(ref s.doorMetalGate, Sfx("door_metal_gate")); F(ref s.doorWoodHeavy, Sfx("door_wood_heavy"));
        // v2 bug-proofing: the old light unlock sound is replaced by the heavy stone door
        if (s.doorUnlock != null && s.doorUnlock.name == "door_unlock") s.doorUnlock = Sfx("door_stone_heavy");
    }

    static void FillZombies(ZombieDirector z)
    {
        F(ref z.groans, Sfx("zombie_groan_1"), Sfx("zombie_groan_2"), Sfx("zombie_groan_3"), Sfx("zombie_groan_4"));
        F(ref z.growls, Sfx("zombie_growl_1"), Sfx("zombie_growl_2"));
        F(ref z.steps, Sfx("zombie_step_1"), Sfx("zombie_step_2"), Sfx("zombie_step_3"));
        F(ref z.scream, Sfx("zombie_scream")); F(ref z.bite, Sfx("zombie_bite"));
        F(ref z.death, Sfx("zombie_death")); F(ref z.heartbeat, Sfx("heartbeat"));
    }

    static void FillPlayer(PlayerSFX p)
    {
        F(ref p.footsteps, Sfx("footstep_1"), Sfx("footstep_2"), Sfx("footstep_3"), Sfx("footstep_4"));
        F(ref p.jump, Sfx("jump")); F(ref p.land, Sfx("land"));
        F(ref p.hazardDeath, Sfx("lava_death")); F(ref p.fellOffWorld, Sfx("fall_whoosh"));
        F(ref p.boneCrack, Sfx("bone_crack"));
        F(ref p.hurt, Sfx("player_hurt_1"), Sfx("player_hurt_2"));
    }

    static void FillEmotes(EmoteSystem e)
    {
        F(ref e.sixSevenSound, Sfx("emote_67")); F(ref e.danceMusic, Sfx("emote_dance"));
        F(ref e.happySound, Sfx("emote_happy")); F(ref e.crySound, Sfx("emote_cry"));
    }
}

// The horror walls, applied at runtime: glowing lava rock on Level 1, dark dungeon stone in the Level 2 maze.
// Changes only the materials while playing; the scene file keeps its originals.
// Never fails silently: if the custom shader or PNGs can't load, it uses Unity's Standard shader and
// textures generated in code, and it prints one "[JIGOKU] walls: ..." line in the Console.
public static class JigokuWalls
{
    static Material lava, maze;
    static string report = "";

    public static Material LavaRock()
    {
        if (lava == null)
            lava = Make("lavarock", new Color(2.6f, 0.45f, 0.06f), 0.22f, 0.3f, 0.45f, Color.white,
                        JigokuProcTex.LavaRockAlbedo, JigokuProcTex.LavaRockVeins);
        return lava;
    }

    public static Material MazeStone()
    {
        if (maze == null)
            maze = Make("mazestone", new Color(0.15f, 0.35f, 0.6f), 0.33f, 0.12f, 0.7f, new Color(0.9f, 0.9f, 0.95f),
                        JigokuProcTex.MazeStoneAlbedo, JigokuProcTex.MazeStoneVeins);
        return maze;
    }

    static Material Make(string name, Color glow, float scale, float pulse, float pulseAmount, Color tint,
                         System.Func<Texture2D> backupAlbedo, System.Func<Texture2D> backupVeins)
    {
        var albedo = Resources.Load<Texture2D>("JIGOKU/FX/jigoku_" + name + "_albedo");
        var veins = Resources.Load<Texture2D>("JIGOKU/FX/jigoku_" + name + "_veins");
        bool pngOk = albedo != null && veins != null;
        if (albedo == null) albedo = backupAlbedo();
        if (veins == null) veins = backupVeins();

        var sh = Shader.Find("JIGOKU/Triplanar Glow Rock");
        Material m;
        if (sh != null && sh.isSupported)
        {
            m = new Material(sh);
            m.SetTexture("_MainTex", albedo);
            m.SetTexture("_VeinTex", veins);
            m.SetColor("_GlowColor", glow);
            m.SetColor("_Tint", tint);
            m.SetFloat("_Scale", scale);
            m.SetFloat("_PulseSpeed", pulse);
            m.SetFloat("_PulseAmount", pulseAmount);
            m.SetFloat("_Glossiness", 0.22f);
        }
        else
        {
            // backup: Unity's Standard shader (always there), glow through the emission map
            m = new Material(Shader.Find("Standard"));
            m.mainTexture = albedo;
            m.mainTextureScale = Vector2.one * 3f;
            m.color = tint;
            m.SetTexture("_EmissionMap", veins);
            m.SetTextureScale("_EmissionMap", Vector2.one * 3f);
            m.SetColor("_EmissionColor", glow);
            m.EnableKeyword("_EMISSION");
            m.SetFloat("_Glossiness", 0.2f);
        }
        m.name = "JIGOKU " + name;
        report += name + ": shader " + (sh != null && sh.isSupported ? "custom" : "Standard (backup)") +
                  ", textures " + (pngOk ? "PNG" : "generated (backup)") + ". ";
        return m;
    }

    public static void Apply()
    {
        report = "";
        lava = null; maze = null;
        int a = Swap("Level 1", "Environment/TowerWalls", LavaRock(), false);
        int b = Swap("Level 2", "Maze", MazeStone(), true);
        Debug.Log("[JIGOKU] walls: Level 1 " + a + " walls, Level 2 maze " + b + " walls. " + report);
    }

    static int Swap(string rootName, string path, Material mat, bool mostCommonOnly)
    {
        if (mat == null) return 0;
        Transform t0 = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.parent == null && t.name == rootName) { t0 = t.Find(path); if (t0 != null) break; }
        if (t0 == null) { report += "(" + rootName + "/" + path + " not found) "; return 0; }
        var rends = t0.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
        Material common = null;
        if (mostCommonOnly)
            common = rends.Where(r => r.sharedMaterial != null)
                          .GroupBy(r => r.sharedMaterial).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        int n = 0;
        foreach (var r in rends)
        {
            if (mostCommonOnly && r.sharedMaterial != common) continue;
            var arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
            n++;
        }
        return n;
    }
}
