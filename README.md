# Clawbonk

A battery-powered crab whacking toy, in Unity. Crabs pop out of nine holes and you have 60 seconds to bonk as many as you can with a squeaky hammer.

![Crab and hermit crab](Docs/bonk.jpg)

- Crab: 10 points
- Gold crab: 30 points and two extra seconds
- Hermit crab: the first bonk knocks its shell off, the second one scores 25
- Jellyfish: don't touch it. Each one you hit drains a battery, and the toy only has three

Every five bonks in a row raises the multiplier, up to x4. Missing, or letting a crab get away, resets it. The seven best scores go on the label with your initials.

The idea comes from a VR whack-a-mole I made with three classmates. The lives and the score board with names are from that one. The code and the art here are new.

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Gold crab](Docs/gold.jpg) |
| ![Do not hit the jellyfish](Docs/jelly.jpg) | ![Signing the label](Docs/sign.jpg) |

## Controls

| | Mouse and keyboard | Gamepad |
|---|---|---|
| Aim | Mouse | Left stick |
| Bonk | Left click or Space | A or right trigger |
| Bonk a hole directly | Q W E / A S D / Z X C | |
| Pause | Esc | Start |

## Run it

Unity 6000.3.15f1, URP. Open `Assets/Clawbonk/Scenes/Toybox.unity` and press Play.

`Clawbonk > Build Scene` puts the scene together again from the models and `Clawbonk > Build Windows` makes the build. Scoring, pacing and the score table live in `Scripts/Core` and have tests.
