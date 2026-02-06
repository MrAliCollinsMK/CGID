# Further Work

Given more time, I would improve the game in the following areas:

## Features
- Add segmented centipede behavior where each separated chain continues independently after hits.
- Add player lives, bonus enemies (e.g. spider/flea), and temporary power-ups.
- Add proper title/pause/game-over menus with keyboard and controller support.
- Add player name entry for high-score submissions.

## Technical improvements
- Replace runtime primitive-generated visuals with authored prefabs, animations, and VFX.
- Split gameplay into dedicated systems (movement, collision, scoring, UI) with unit/integration tests.
- Use ScriptableObjects for difficulty tuning and progression data.
- Improve persistence by storing timestamped high-scores and metadata in a versioned save format.

## Polish
- Add audio effects, music, and feedback cues.
- Add touch controls for mobile builds.
- Improve balancing and enemy pathing to more closely match arcade Centipede pacing.
