# Clawbonk

A whack-a-critter toy that runs on batteries. Six toys, thirty rounds, and something too big for its hole at the end of each toy.

[**Download for Windows**](https://github.com/cxnieto/Clawbonk/releases/latest): unzip it and open the game, there is nothing to install.

![Space](Docs/space.jpg)

The idea comes from a VR whack-a-mole I made with three classmates. The lives and the score board with names are from that one. The code and the art here are new.

## What is in it

- Six toys: beach, farm, space, pirates, dinosaurs and ghosts. Each one plays by its own rule: moles tunnel, aliens come in pairs, ghosts hide when the mallet is close
- 24 critters and 6 big ones, from King Pinch to The Great Boo
- Endless, a toy of the day, and Rhythm, where the critters come up on the beat of the song
- 8 mallets, 5 power-ups, and a shelf with 30 prizes to fill with tickets
- 30 trophies, English and Spanish, mouse, keyboard and gamepad

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Rounds](Docs/toys.jpg) |
| ![The Great Boo](Docs/ghosts.jpg) | ![Rexy](Docs/dinosaurs.jpg) |

## How to play

Bonk whatever comes up, except the one that looks angry. Golden ones give two more seconds, the ones with a shell or a helmet take two hits. Every five in a row raises the multiplier, up to x4. Hitting the wrong one drains a battery, and the toy only has three.

| | Mouse and keyboard | Gamepad |
|---|---|---|
| Aim | Mouse | Left stick |
| Bonk | Left click or Space | A or right trigger |
| Bonk a hole directly | Q W E / A S D / Z X C | |
| Pause | Esc | Start |

In Rhythm the hit counts when you send the mallet, not when it lands, so just press on the beat.

## How it is made

Unity 6000.3.15f1 (URP). Open `Assets/Clawbonk/Scenes/Game.unity` and press Play.

Every toy is a scene with its board and props, loaded next to `Game`. Names, colors, songs and star goals are ScriptableObjects in `Data/`. The rules are plain C# in `Scripts/Core`, and the tests use a player with slow or fast hands to check that every round can be won.
