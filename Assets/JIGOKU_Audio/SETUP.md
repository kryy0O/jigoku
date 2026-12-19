# JIGOKU: Sound, Effects, Emotes, Traps (v3)

Unity 2023.2.22f1 · scene **Assets/lvl123.unity**

## Nothing to set up · ဘာမှ setup လုပ်စရာမလို
Since v3 everything sets itself up when you press **Play** (`JigokuAutoSetup`):
all sounds, music, zombies, timer, leaderboard, emotes, dark walls, traps and dolls.
Pull → open lvl123 → Play.
v3 ကစပြီး **Play** နှိပ်တာနဲ့ အားလုံး အလိုအလျောက် ချိတ်ပါတယ်။ Pull → lvl123 ဖွင့် → Play။

(Tools → JIGOKU → Setup Sound and Effects still works: it also wires the Level 3 team sounds
Alarm / Switch / Shutter / WindowHit into their objects. Run it once and save if you want those.)

## Controls · ခလုတ်များ
| Key | |
|---|---|
| **Q** or the round button (bottom-right) | open the emote wheel · emote wheel ဖွင့် |
| **1 / 2 / 3 / 4** | 67 · Dance · Happy · Cry |
| move / jump | stops the emote |

## What's in the game · ဂိမ်းထဲမှာ ပါတာ
- **Dark horror walls**: Level 1 charred rock with slow-breathing crimson lava cracks; Level 2 near-black stone with faint cold cracks. Darker colour grade, heavier vignette and fog.
- **Sounds**: footsteps, jump, land, **bone crack** (drops of 2.8 m+), lava, hurt, zombies (moan, growl, scream, bite, death, steps), **cart rolling** + dock, **heavy doors** (stone / metal gate / wood) + dust, UI hover/click, music per level.
- **Emotes** (Stumble-Guys style wheel): your character really moves, a sticker pops above the head, with sound. Stickers are original art.
- **Toy dolls**: Cymbal Monkey (clang-clang + giggle) and Toy Dino (roar + stomp) wake up when you're near. Placed next to Level 1 checkpoints and in maze dead ends.
- **Maze traps (Level 2)**: lava jumps with stepping stones, spike walls (click + red glow → spikes), flame jets (hiss → fire). Touching them = like lava (lose a heart, respawn). Kept 6 m away from the stairs, quiz doors, key, key door and goal.
- **Maze toy room (Level 2)**: wandering toy pets (dogs that follow you and bark, cats that meow, hissing snakes, a hopping bunny, cheeping chicks), teddy bears whose heads turn to watch you (music box), squeaky rubber ducks, toy blocks, balls you can kick, extra cymbal monkeys and dinos, and flickering candles for dim horror light.
- Timer per level, name entry, leaderboard (online with Firebase, see below).

## Moving traps & dolls by hand · ကိုယ်တိုင်ရွှေ့ချင်ရင်
By default they're placed automatically at Play (same spots every time).
- **Tools → JIGOKU → Traps & Dolls → Place in scene (auto)** → they appear in the Hierarchy under
  "JIGOKU Traps & Dolls" → move / rotate / delete → **Ctrl+S**. (Then Play uses yours.)
- **Add one →** Cymbal Monkey / Toy Dino / Lava Jump / Spike Wall / Flame Jet: adds where the Scene view is looking
  (for Spike Wall and Flame Jet, look at a wall).
- **Turn OFF auto-placing at Play**: no traps or dolls at all.
- Tweak on each object: speed (Period), reach, length, wake distance, volume.

## Online leaderboard (Firebase, free, 5 min)
1. console.firebase.google.com → **Add project** → `jigoku` → Create.
2. **Build → Realtime Database → Create Database** → Singapore → **locked mode**.
3. **Rules** tab → paste the rules below → **Publish**. **Data** tab → copy the URL.
4. Unity: select **SoundManager** → **Leaderboard → Database Url** → paste → Ctrl+S.
   (Empty = this PC only.)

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

## New zombie model (Mixamo)
mixamo.com → Characters → `zombie` → Download **FBX for Unity**, T-pose. Then its animations **Without Skin**:
Zombie Idle, Zombie Walk (In Place), Zombie Running (In Place), Zombie Attack, Zombie Dying.
Put them in `Assets/JIGOKU_Zombie` → **Tools → JIGOKU → Build Zombie From Mixamo** → Ctrl+S.

## Tweak · ချိန်ညှိရန်
- Volumes / clips: **SoundManager** (Tools → JIGOKU → Select SoundManager)
- Zombies: SoundManager → **ZombieDirector** · Fog: **LevelAtmosphere** · Air particles: **AtmosphereFX**
- Screen look: Main Camera → **ScreenFX** (Lava / Maze / Town look)
- Wall look: `Scripts/JigokuAutoSetup.cs` → `JigokuWalls` (glow colour, tiling, pulse)

All sounds, textures and stickers were made from scratch: free to use, no credits needed.
