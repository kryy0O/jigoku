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

// The dark horror walls, applied at runtime (Level 1 tower walls + Level 2 maze).
// Changes only the materials while playing; the scene file keeps its originals.
public static class JigokuWalls
{
    static Material lava, maze;

    public static Material LavaRock()
    {
        if (lava == null)
            lava = Make("lavarock", "jigoku_lavarock_albedo", new Color(1.6f, 0.12f, 0.03f), 0.2f, 0.18f, 0.6f, Color.white);
        return lava;
    }

    public static Material MazeStone()
    {
        if (maze == null)
            maze = Make("mazestone", "jigoku_mazestone_albedo", new Color(0.12f, 0.3f, 0.55f), 0.33f, 0.12f, 0.7f, new Color(0.85f, 0.85f, 0.9f));
        return maze;
    }

    static Material Make(string name, string albedo, Color glow, float scale, float pulse, float pulseAmount, Color tint)
    {
        var sh = Shader.Find("JIGOKU/Triplanar Glow Rock");
        if (sh == null) return null;
        var m = new Material(sh) { name = "JIGOKU dark " + name };
        m.SetTexture("_MainTex", Resources.Load<Texture2D>("JIGOKU/FX/" + albedo));
        m.SetTexture("_VeinTex", Resources.Load<Texture2D>("JIGOKU/FX/jigoku_" + name + "_veins"));
        m.SetColor("_GlowColor", glow);
        m.SetColor("_Tint", tint);
        m.SetFloat("_Scale", scale);
        m.SetFloat("_PulseSpeed", pulse);
        m.SetFloat("_PulseAmount", pulseAmount);
        m.SetFloat("_Glossiness", 0.22f);
        return m;
    }

    public static void Apply()
    {
        Swap("Level 1", "Environment/TowerWalls", LavaRock(), false);
        Swap("Level 2", "Maze", MazeStone(), true);
    }

    static void Swap(string rootName, string path, Material mat, bool mostCommonOnly)
    {
        if (mat == null) return;
        var root = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .FirstOrDefault(t => t.parent == null && t.name == rootName);
        var t0 = root != null ? root.Find(path) : null;
        if (t0 == null) return;
        var rends = t0.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Length == 1).ToArray();
        Material common = null;
        if (mostCommonOnly)
            common = rends.Where(r => r.sharedMaterial != null && r.sharedMaterial != mat)
                          .GroupBy(r => r.sharedMaterial).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        foreach (var r in rends)
        {
            if (r.sharedMaterial == mat) continue;
            if (mostCommonOnly && r.sharedMaterial != common
                && (r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("JIGOKU_MazeStone"))) continue;
            r.sharedMaterial = mat;
        }
    }
}
