# Clawbonk

Arcade game in Unity. Crabs pop out of nine holes on the beach and you have 60 seconds to bonk as many as you can with a wooden mallet.

- Crab: +10
- Gold crab: +30 and two extra seconds
- Hermit crab: hides in its shell after the first bonk, takes two to score +25
- Jellyfish: leave it alone, bonking one costs 15 points and your combo

Every five bonks in a row raises the multiplier, up to x4. Missing or letting a crab get away resets it. The holes come faster and stay up for less time as the round goes on.

## Controls

- Mouse to aim, left click or Space to bonk
- Gamepad: left stick to aim, A or right trigger to bonk
- Keyboard: Q W E / A S D / Z X C bonk the nine holes directly
- Esc or Start: pause

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Clawbonk/Scenes/Beach.unity` and press Play.
`Clawbonk > Build Scene` rebuilds the beach and `Clawbonk > Build Windows` makes a build. The tests cover scoring, combo and pacing.
