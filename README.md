# NEON VEIL

**A three-chapter 2D sci-fi horror action platformer developed in Unity for CSC231 Project 2.**

**Developer:** Marc Farah  
**Engine:** Unity 6.6 (6000.6.1f1)  
**Language:** C#  
**Input:** Keyboard and mouse (Unity Input System)

## Story

In 2196, the city of Veyra-9 is quarantined following an alien outbreak. You play as Subject 09, a former security operative rebuilt with damaged armor, a cybernetic arm, and a blue optical implant. Armed with an energy blade, he must fight through the abandoned city, cross its damaged transit network, and reach the source of the outbreak.

What begins as an attempt to escape the quarantine becomes a mission to seal the outbreak core and survive the final evacuation.

## Campaign

| Chapter | Objective | Main mechanics |
| --- | --- | --- |
| 1 — The Dead District | Reach the extraction tower. | Platforming, sword combat and Phase Strike |
| 2 — Skyline Transit | Cross the transit network and defeat the Railwarden. | Moving platforms, Energy Parry and projectile reflection |
| 3 — The Outbreak Core | Seal the core, survive the evacuation and defeat the Veilheart Sovereign. | Resonance Break, timed escape and a two-phase final boss |

### Chapter 1: The Dead District

The opening chapter introduces movement and combat across five connected areas: Awakening, Abandoned Metro, Industrial Sector, Quarantine Zone and Extraction Tower. Sentinels, Mimics, security lasers and platforming obstacles stand between the player and extraction. A training bot introduces combat before the main encounters.

### Chapter 2: Skyline Transit

The second chapter introduces moving transit platforms, Rail Guards, Interceptors and projectile-based encounters. Energy Parry allows Subject 09 to reflect enemy projectiles. Reflect the Railwarden's pulse to expose its core, follow up with sword strikes and avoid its rail sweeps.

### Chapter 3: The Outbreak Core

Resonance Break is a charged energy burst used to destroy alien seals and expose armored enemies. After clearing the required enemies and locks, seal the core and race toward the final arena before the evacuation timer expires.

The Veilheart Sovereign combines the campaign's mechanics into a two-phase encounter: reflect its projectile, release Resonance Break near its cracked shield, and strike the exposed core. The evacuation gate opens after the boss is defeated and its collapse sequence finishes.

## Controls

| Action | Default control |
| --- | --- |
| Move | A / D or Left / Right Arrow |
| Jump | Space (hold for a higher jump) |
| Sword attack | Left mouse button |
| Phase Strike | Left Shift |
| Shield | Q |
| Energy Parry | Right mouse button (introduced in Chapter 2) |
| Resonance Break | Hold E to charge, then release (Chapter 3) |
| Interact with core console | Press E near the console (Chapter 3) |
| Pause / resume | Escape |

## Gameplay features

- **Energy blade combat:** melee attacks, air attacks, hit feedback and enemy-specific defenses.
- **Phase Strike:** forward energy-blade lunge with a cooldown.
- **Shield and Energy Parry:** temporary protection and timed projectile reflection.
- **Resonance Break:** charged area attack that interacts with alien locks, armored enemies and the final boss.
- **Exploration:** optional Energy Cells and route bonuses, including health repairs, Phase Strike cooldown resets and temporary speed boosts.
- **Campaign progression:** New Game, Continue, chapter selection, sequential chapter unlocks and checkpoint recovery.
- **Replayability:** completion times, best ranks (S/A/B/C) and collectible archives. Ranks reward survival, collection and speed without blocking chapter progression.
- **Interface:** compact HUD, health and ability indicators, enemy feedback, objective prompts, pause/settings menus and chapter completion screens.
- **Settings:** independent music and sound-effect volume, music mute, reduced-motion and larger-interface options, and configurable secondary keyboard bindings.
- **Presentation:** chapter-specific environment art, layered parallax backgrounds, character and enemy animations, ambient movement, combat effects and adaptive audio.

## Opening and playing the project

1. Install **Unity 6000.6.1f1** through Unity Hub.
2. Clone this repository:
   ```bash
   git clone https://github.com/marc264farah/csc231-project2-marc-farah2.git
   ```
3. Add the cloned project folder to Unity Hub and open it with the matching editor version.
4. Allow Unity to import assets and restore packages.
5. Open `Assets/Scenes/NeonVeilChapter1.unity` and press **Play** to start from the campaign's title screen.

### Building the game

Open **File > Build Profiles** in Unity, select the desired platform, install its build support if necessary, and build into a separate output folder.

The repository includes a Web desktop release build profile. The enabled campaign scenes, in build order, are:

1. `Assets/Scenes/NeonVeilChapter1.unity`
2. `Assets/Scenes/NeonVeilChapter2_Playable.unity`
3. `Assets/Scenes/NeonVeilChapter3.unity`

`NeonVeilChapter2.unity` is not enabled in the current build configuration. Use the playable version listed above. The older Chapter 1 Windows ZIP is no longer present in the current repository.

## Project structure

| Path | Contents |
| --- | --- |
| `Assets/Scenes/` | Campaign scenes |
| `Assets/scripts/` | Player movement, combat, enemies and chapter gameplay |
| `Assets/scripts/Campaign/` | Campaign flow, progression, checkpoints, menus and settings |
| `Assets/scripts/CampaignRework/` | Combat feedback, defense, pickups, HUD and Resonance systems |
| `Assets/scripts/Chapter1/` | District presentation, atmosphere and audio |
| `Assets/scripts/Chapter2/` | Transit platforms, parry, projectiles and Railwarden |
| `Assets/scripts/Chapter3/` | Core objectives, evacuation and Veilheart boss |
| `Assets/Editor/` | Custom Unity editor tools for scene setup and iteration |
| `Assets/Audio/` | Music and sound effects |
| `Assets/Settings/` | Input actions, campaign definition and build profiles |
| `ProjectSettings/` | Unity project configuration |

## Development and playtesting

The project began as a single playable chapter and expanded into a three-chapter campaign. Later development focused on new combat mechanics, boss encounters, progression, visual consistency, audio, camera behavior and HUD improvements.

Earlier Chapter 1 playtesting and fixes are documented in [PLAYTEST_NOTES.md](PLAYTEST_NOTES.md). Those notes describe an earlier version rather than a complete playtest of the current three-chapter campaign.

## Tools and credits

Developed by **Marc Farah** for CSC231 Project 2. I chose the story, level direction and final changes. I used OpenAI Codex for assistance with C# scripts and Unity setup, and OpenAI image generation for original character, enemy, environment and effect art.

### Music and sound sources

- **Ruskerdax** — [Bleak Terminal](https://opengameart.org/content/bleak-terminal) and [Pondering the Cosmos](https://opengameart.org/content/pondering-the-cosmos); gameplay music.
- **TinyWorlds** — [Space Graveyard](https://opengameart.org/content/space-graveyard-ambient-track); Chapter 3 music.
- **SRG774** — [Dark Sci-Fi Audio Pack](https://opengameart.org/content/dark-sci-fi-audio-pack); extraction cue.
- **Spring Spring** — [Various Sound Effects](https://opengameart.org/content/various-sound-effects-0); jump, pickup and hurt source sounds.
- **Thimras** — [Metal footsteps on concrete](https://opengameart.org/content/metal-footsteps-on-concrete); landing sound.
- **Kenney** — [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds); thruster, impact, laser, force-field and Resonance charge source effects.
- **IENBA** — [Footsteps on Metal](https://freesound.org/people/IENBA/sounds/698697/); edited armored footsteps.
- **StarNinjas** — [20 Sword Sound Effects (Attacks and Clashes)](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes); parry draw and impact.
- **Joth** — [Ambience Pack 1 – Sci Fi Horror](https://opengameart.org/content/ambience-pack-1-sci-fi-horror); unused music draft previously credited in the project.

The third-party audio sources above are credited as CC0/public-domain assets in the project's existing documentation. Additional synthesized audio includes the combat percussion layer and final victory cue. Jump, death, footsteps, parry and Resonance effects include edited or combined sounds.

See [music credits](Assets/Audio/CampaignRework/MusicCredits.txt) and [sound credits](Assets/Audio/CampaignRework/SoundCredits.txt) for additional source and editing details.
