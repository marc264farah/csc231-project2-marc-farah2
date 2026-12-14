# NEON VEIL - Playtest Notes

**Developer:** Marc Farah  
**External tester:** Gaelle Arnaout (Chapter 1)  
**Last documentation update:** December 13, 2026

## 1. Initial playtest - The Dead District

My friend Gaelle Arnaout played an earlier version of Chapter 1 and completed the level in **2 minutes and 45 seconds** without reporting any problems. I also tested earlier versions in the Unity Editor while developing the game.

The following issues were identified and addressed during development:

| Issue | Change made |
| --- | --- |
| Sentinels and Mimics sometimes attacked in the wrong direction. | Revised enemy facing behavior. |
| Some gaps looked like solid platforms. | Improved platform artwork to clarify the playable route. |
| The Purge warning remained visible. | Fixed the warning reset. |
| Muting music also muted sound effects. | Separated music mute from sound effects. |

Following these changes, Unity compiled without errors in the version tested, a lethal hit triggered the death sound and Game Over screen, and the extracted Windows build launched successfully.

Gaelle's run is the recorded external full playthrough of Chapter 1. It took place before the game expanded into a three-chapter campaign.

## 2. Campaign development and revisions

After the initial playtest, I expanded NEON VEIL into three chapters: The Dead District, Skyline Transit and The Outbreak Core. The following changes are documented in the repository's development history.

| Date | Area | Revision |
| --- | --- | --- |
| Nov. 30 - Dec. 1 | Campaign / Chapter 2 | Established the second level and refined existing gameplay features. |
| Dec. 2 | Chapter 3 | Added core power-routing mechanics, artwork, evacuation sequence and ending. |
| Dec. 3 - 5 | General gameplay | Continued level refinements and bug fixes. |
| Dec. 6 | Chapter 2 / Audio | Added enemies, adjusted Rail Guard movement speed and corrected sound effects. |
| Dec. 10 | Chapter 3 | Corrected walking animation and opacity issues. |
| Dec. 11 | Chapter 3 | Added the final boss and corrected enemy visual glitches. |
| Dec. 12 | Gameplay / Interface | Refined gameplay, optimized the HUD and continued polishing. |
| Dec. 13 | Chapter 1 | Corrected a camera issue and continued final polish. |

These entries record implemented changes; they are not independent confirmation that every issue has been resolved in a full campaign playthrough.

## 3. Current campaign test checklist

The following scenarios cover the main mechanics and progression systems in the current version. They are intended for regression testing after the recent changes.

| Area | Test scenario | Expected result |
| --- | --- | --- |
| Chapter 1: The Dead District | Test movement, jumping, sword attacks, Phase Strike and the extraction route. | Controls respond correctly, enemies can be defeated and extraction unlocks when objectives are met. |
| Chapter 1: Camera | Move across platforms and through transitions between areas. | The camera follows the player without losing the playable route. |
| Chapter 2: Skyline Transit | Traverse moving platforms and fight Rail Guards and Interceptors. | Platforms and enemies behave consistently throughout the level. |
| Chapter 2: Energy Parry | Reflect enemy projectiles and the Railwarden's pulse. | Successful reflections expose the boss for follow-up attacks. |
| Chapter 3: The Outbreak Core | Charge and release Resonance Break near alien locks and armored enemies. | Locks break and vulnerable armor is exposed as intended. |
| Chapter 3: Evacuation | Seal the core and reach the final arena within the countdown. | The timer and objectives update correctly; failure allows a checkpoint retry. |
| Chapter 3: Veilheart Sovereign | Reflect its projectile, use Resonance Break and attack the exposed core through both phases. | The boss transitions between phases and the evacuation gate opens after its defeat sequence. |
| Campaign progression | Complete chapters, return to the title screen and select Continue. | Progress is saved and subsequent chapters unlock in order. |
| Checkpoints | Die, retry and resume from a checkpoint. | The player and required level state are restored appropriately. |
| Collectibles and rankings | Collect Energy Cells and finish a chapter. | Collection totals, completion times and ranks are recorded correctly. |
| Interface and audio | Pause, resume, adjust music/effects independently and test accessibility options. | Menus, HUD, settings and audio respond as intended. |
| Release build | Build and launch the current campaign outside the Unity Editor. | All three enabled scenes load and the campaign can be completed. |

## 4. Playtest status

- **Confirmed external result:** Chapter 1 completed in 2:45 with no issues reported by Gaelle.
- **Confirmed earlier developer checks:** Unity compilation, death/Game Over behavior and Windows build launch.
- **Current development status:** Three campaign chapters are implemented, with recent gameplay, camera, HUD, audio and visual revisions recorded in GitHub.
- **Not yet documented:** A timed external playthrough of Chapters 2 and 3, or a complete regression test of the latest three-chapter release.

## 5. Conclusion

The initial playtest helped identify issues with combat readability, platform presentation, warnings and audio controls. The campaign has since grown to include new mechanics, boss encounters, persistent progression and additional presentation improvements. A complete playthrough of the current build is the next step for confirming that all three chapters work together consistently.

For gameplay details and instructions, see [README.md](README.md).
