# Think Fuel: audio licences

Every sound in Think Fuel is listed here, with where it came from and the licence it ships under (OrbitNorth sound standard). Add a row for any new sound before it goes in the game.

## Summary

All audio in the game is original work made for Think Fuel by OrbitNorth Software. Every file was synthesized from code by `Tools/Audio/Make-Sounds.ps1` (with `Tools/Audio/Sfx.cs`). No recordings, sample packs, loops or third-party sounds were used, so there is nothing to attribute and no licence limits commercial use, the App Store, trailers or ads.

| Files | Where they live | Source | Author | Licence |
| --- | --- | --- | --- | --- |
| All sound effects (16 files: menus `ui_tap`, `ui_back`, `ui_open`, `ui_error`, `ui_reward`, `ui_unlock`, `message_in`; actions `key_press`, `piece_place`, `card_move_1` to `_3`, `word_found`, `ship_sunk`; progress `puzzle_solve`, `level_up`) | `Assets/Resources/Audio/Sfx/*.wav` | Synthesized from code, `Tools/Audio/Sfx.cs` | OrbitNorth Software | Owned by OrbitNorth Software, all rights reserved |
| Music | none yet | | | |

## Rebuilding

From the repo root in PowerShell:

```
powershell -ExecutionPolicy Bypass -File Tools\Audio\Make-Sounds.ps1
```

Then rebuild the sound board (the kit stays in the shared folder; don't copy it into this repo):

```
powershell -ExecutionPolicy Bypass -File C:\Server\shared\audio\soundboard\Make-SoundBoard.ps1 -List Tools\Audio\sounds.json -Audio Assets\Resources\Audio -Out <board folder>
```

and republish it as the private artifact "Think Fuel sound samples".
