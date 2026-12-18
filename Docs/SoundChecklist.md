# Sound checklist

Everything added on 2026-12-16. Claude picked these by name and couldn't listen to any of them, so each one needs a listen.

Tick each box once it sounds right. To swap a sound, drop a different `.ogg` into the same folder with the same file name. The full Kenney packs are in `Assets/Audio/` to choose from. Credits are in `Assets/Audio/CREDITS.txt`.

**Mute:** press **M** at any time, or use the **Sound: ON (M)** button in the bottom-right of the title screen. The setting is remembered.

## Music (`Assets/Resources/Audio/Music/`)

| ✓ | File | Plays | Source (all CC0) |
|---|---|---|---|
| [ ] | `party_theme.ogg` | Title, How to Play, party intro. Cuts out with a record scratch when the friend collapses. | "Party and Gameover loop" (happy theme) by gilzoide |
| [ ] | `rounds_theme.ogg` | During the microgames, quieter so effects stand out | "Shine Blitz" by zesona |
| [ ] | `game_over_theme.ogg` | Fades in on the Results screen and plays through Resources | "Party and Gameover loop" (sad theme) by gilzoide |

Things to listen for:
- Each loop's seam: does the end join back to the start without a click or a gap?
- Is the music too loud or quiet next to the effects? Volumes are at the top of `Core/Sound.cs`: music 0.45, rounds 0.28, effects 0.8.

## Game flow (`Assets/Resources/Audio/Sfx/`)

| ✓ | File | When | Kenney original |
|---|---|---|---|
| [ ] | `button_click.ogg` | Any button click | Interface Sounds `click_002` |
| [ ] | `record_scratch.ogg` | Party intro, the moment the friend collapses | Interface Sounds `scratch_003` |
| [ ] | `command.ogg` | Command word flashes (SPOT IT!, SPRAY IT!…) | Interface Sounds `maximize_006` |
| [ ] | `faster.ogg` | With the FASTER! sticker every 6 rounds | Music Jingles `jingles_NES09` (8-bit) |
| [ ] | `timer_tick.ogg` | Each of the last 3 seconds, a little higher each tick | Interface Sounds `tick_002` |
| [ ] | `saved.ogg` | SAVED! | Music Jingles `jingles_STEEL00` (steel drum) |
| [ ] | `streak.ogg` | SAVED! with a x2/x3 streak (in place of `saved`) | Music Jingles `jingles_STEEL04` |
| [ ] | `badge.ogg` | Just after SAVED! when a new badge is earned | Music Jingles `jingles_NES03` (8-bit) |
| [ ] | `wrong_move.ogg` | FAIL from a wrong move | Interface Sounds `error_004` |
| [ ] | `time_up.ogg` | FAIL because time ran out | Interface Sounds `bong_001` |
| [ ] | `fail.ogg` | Short jingle after either fail sound. On the last life the music also fades out. | Music Jingles `jingles_PIZZI04` (pizzicato) |
| [ ] | `card_open.ogg` | Lesson card appears | Interface Sounds `open_002` |
| [ ] | `card_close.ogg` | Space/click to skip the lesson card | Interface Sounds `close_002` |

## Dragging (all drag games)

| ✓ | File | When | Kenney original |
|---|---|---|---|
| [ ] | `pick_up.ogg` | Grab an item (spray, pill, strip, cup) | Interface Sounds `pluck_001` |
| [ ] | `put_down.ogg` | Let go of an item | Interface Sounds `drop_002` |

## Microgames

| ✓ | Game | Sound | When | Source |
|---|---|---|---|---|
| [ ] | Spot the Signs | `hm.ogg` | Hovering a sleeping monster (the "Hm?" bubble); pitch varies a little | Interface Sounds `question_001` |
| [ ] | Narcan Rush | spray hiss | Spray on the nose (plunger press, then hiss) | made in code |
| [ ] | Narcan Rush | `spray_clatter.ogg` | Dropped spray hits the floor (and its smaller bounce) | Interface Sounds `drop_003` |
| [ ] | Call for Help | keypad tones | Each key press, real phone-keypad tones (9 and 1 sound different) | made in code |
| [ ] | Call for Help | phone ring | When the screen switches to "Calling 911..." | made in code (US ringback tone) |
| [ ] | Mystery Pill | `pill_plop.ogg` | Pill dropped into the water | Interface Sounds `glass_002` |
| [ ] | Mystery Pill | `strip_dip.ogg` | Strip dipped into the water | Interface Sounds `glass_005` |
| [ ] | Don't Mix | `placed_right.ogg` | Pills or drink set on their mat | Interface Sounds `confirmation_001` |
| [ ] | Don't Mix | `pill_plop.ogg` | Pills end up in the drink (fail) | Interface Sounds `glass_002` |
| [ ] | Roll 'Em Over | `arrow_step.ogg` | Each correct arrow press, rising in pitch | Interface Sounds `switch_002` |
| [ ] | Roll 'Em Over | `step_done.ogg` | Checklist step finished (not the last one, which gets SAVED!) | Interface Sounds `confirmation_002` |

## Not checked yet

- Not played in Unity at all. The code compiles, but timing and volume balance are untested.
- Not tested in a WebGL build. Browsers start audio only after the first click or key press, so the title music may stay silent until then. That's normal. The sounds made in code have also not been checked in a browser build.
- The "made in code" sounds are plain synth tones. If any sounds cheap, a recorded one can replace it.
