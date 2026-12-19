# JIGOKU: Sound, Effects & Leaderboard (v2)

Unity 2023.2.22f1 · scene **Assets/lvl123.unity**

## Install / update  ·  ထည့်သွင်းနည်း
1. **Stop Play mode** (▶ grey). · Play ကို အရင်ရပ်ပါ။
2. Assets → Import Package → Custom Package → **JIGOKU_SoundFX_v2.unitypackage** → Import.
   It updates v1 in place (same file IDs). · v1 ပေါ်ကို တိုက်ရိုက် update လုပ်ပါတယ်။
3. **Tools → JIGOKU → Setup Sound and Effects** (safe to run again · ထပ်ခါ run လို့ရ)
4. **Ctrl/Cmd+S** → Play.

## What v2 adds  ·  v2 မှာ ထပ်ပါလာတာ
| | |
|---|---|
| Zombies | moans, growls, **scream when they spot you**, bite, death gurgle, dragging footsteps, **glowing red eyes**, chase 25% faster, notice you from further; red screen edge + heartbeat when close |
| Player | **bone crack** after a drop of 4.5 m+, hurt sounds when hit |
| Level 3 | cart rolling + dock clunk, heavier gate/door sounds + dust |
| Level 2 | doors: heavy stone grind with chains |
| UI | hover + click on every button, typing sound, level-time ding, new-record fanfare |
| Timer | stopwatch per level on the HUD (+ your best), pop-up when a level is cleared |
| Leaderboard | name on the title screen, top 10 for Level 1 / 2 / 3 / Full run, **online** (Firebase) or this PC |
| Visuals | Level 1 walls: volcanic rock with glowing pulsing lava veins · Level 2 maze: dark stone with faint glowing cracks · embers / dust / ash in the air · bloom glow, colour grade per level, vignette, film grain |

## Online leaderboard (Firebase, free, 5 min)  ·  Online leaderboard
1. console.firebase.google.com → **Add project** → name `jigoku` → (Analytics off) → Create.
2. Left menu **Build → Realtime Database → Create Database** → location **Singapore** → **Start in locked mode** → Enable.
3. **Rules** tab → replace everything with the rules below → **Publish**.
4. **Data** tab → copy the URL at the top (`https://jigoku-xxxx-default-rtdb.asia-southeast1.firebasedatabase.app`).
5. Unity: Tools → JIGOKU → Select SoundManager → **Leaderboard → Database Url** → paste → Ctrl+S.
   Leave empty = scores saved on this PC only. · ဗလာထားရင် ဒီ PC ပေါ်မှာပဲ သိမ်းပါမယ်။

```json
{
  "rules": {
    "jigoku": {
      "scores": {
        "$board": {
          ".read": true,
          ".indexOn": ["time"],
          "$id": {
            ".write": "!data.exists()",
            ".validate": "newData.hasChildren(['name', 'time']) && newData.child('name').isString() && newData.child('name').val().length <= 16 && newData.child('time').isNumber() && newData.child('time').val() > 3 && newData.child('time').val() < 3600"
          }
        }
      }
    }
  }
}
```
Anyone can add a score but nobody can edit or delete one (you can delete in the Firebase **Data** tab).

## New zombie model (Mixamo)  ·  Zombie model အသစ်
1. mixamo.com → sign in (free Adobe account).
2. **Characters** → search `zombie` → pick one → **Download**: Format **FBX for Unity**, Pose **T-pose**.
3. With that character selected, **Animations** → download each, **FBX for Unity**, **Without Skin**:
   `Zombie Idle`, `Zombie Walk` (tick **In Place**), `Zombie Running` (tick **In Place**), `Zombie Attack`, `Zombie Dying`.
   File names must contain idle / walk / run / attack / death (or dying).
4. Unity: Tools → JIGOKU → **Build Zombie From Mixamo** (first time it makes `Assets/JIGOKU_Zombie`) → put the files in → run it again.
5. It builds the animator, a new zombie prefab, and adds it to the spawner. Ctrl+S → Play.
   If the zombie looks white: select its FBX → Inspector → **Materials → Extract Textures**.

## Tweak  ·  ချိန်ညှိရန်
- Zombie scariness / volumes: SoundManager → **ZombieDirector**
- Fog: SoundManager → LevelAtmosphere · Air particles: AtmosphereFX → Density
- Bloom / colour / vignette: Main Camera → **ScreenFX** (per level)
- Wall glow: `JIGOKU_Audio/FX/JIGOKU_LavaRock.mat` and `JIGOKU_MazeStone.mat` (Glow colour, Tiling, Pulse)
- Undo the wall look: Ctrl/Cmd+Z right after Setup, or drag the old material (Level1/Materials/Mat_Rock) back.

All sounds and textures were generated from scratch: free to use, no credits needed.
