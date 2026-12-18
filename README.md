# Monster Rescue

A fast 2D microgame party about overdose response, made for players aged 15–25.

The monsters are at a party when one of them collapses. You have a few seconds per round to do the right thing: spot the signs, give Narcan, call for help and keep them safe. Every round ends with a short lesson card, so each attempt teaches something real.

Built in Unity for the browser (WebGL). Play with a mouse and keyboard.

## The six microgames

| Microgame | What you learn |
|---|---|
| Spot the Signs | What an overdose looks like |
| Narcan Rush | How to give naloxone (Narcan) nasal spray |
| Call for Help | Call 911 and say what's happening |
| Roll 'Em Over | The recovery position |
| Mystery Pill | Test strips and why unknown pills are risky |
| Don't Mix | Which substances are dangerous together |

A run strings the microgames together with points, a combo multiplier, lives and badges. The end screen points to real help: 911, Narcan, and the SAMHSA National Helpline.

## Running it

1. Open the project in **Unity 6000.6.0f1** (Unity Hub → Add → this folder).
2. Open `Assets/game.unity` and press Play.

## Building for the web

In Unity, use the menu **Monster Rescue → Build WebGL for itch**. It builds into `Builds/WebGL` and zips it to `Builds/MonsterRescue-WebGL.zip`, ready to upload to itch.io. The `Builds/` folder isn't committed.

## Project layout

```
Assets/
  game.unity          The only scene
  Scripts/Core/       Shared pieces: UI kit, monster art, sound, lesson cards
  Scripts/Game/       Game loop, screens, scoring, microgame list
  Scripts/Microgames/ One folder per microgame
  Editor/             WebGL build menu and art tools
  Art/                Monster drawings and backgrounds
  Resources/          Fonts, music and sound effects loaded at run time
Docs/                 Build plan, gameplay loop, slide deck, sound checklist
ArtBackup/            Original art files
```

## Credits

- Game design and art: Nadia
- Sound effects and jingles: [Kenney](https://kenney.nl) (CC0)
- Music: "Party and Gameover loop" by gilzoide and "Shine Blitz" by zesona, from [OpenGameArt.org](https://opengameart.org) (CC0)
- Fonts: Titan One and Nunito, SIL Open Font License 1.1

Full details are in `Assets/Audio/CREDITS.txt` and `Assets/Resources/Fonts/FONTS-LICENSE.txt`.

## A note on the content

Monster Rescue is an educational game, not medical advice. In a real emergency, call 911. For free, confidential help with substance use, call the SAMHSA National Helpline at 1-800-662-4357.
