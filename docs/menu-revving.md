# Revving in the main menu

Graphics & Sound > Sounds, switch `MenuRevving`. Five seconds after the title screen opens, the Laika's engine starts; then every 3 to 6 seconds it revs in one of four rhythms: "brum", "brum brum", "brum brum bruuum", and "bruuuuuuuuum" (each "u" about a second). A rhythm starts only after the previous one has ended, and never twice in a row. Game behavior it relies on and its implementation, derived from the code of game 1.0.

## Game behavior it relies on

- The game has no gearbox and no idle state of its own: in driving mode each driven wheel gets a constant torque ([driving.md](driving.md)). The rising and falling engine note while driving is only sound: `CarControleScript.EngineSound` sets the engine `AudioSource`'s pitch from the speed, with fake gear steps (`gearRatio`).
- Starting the engine (`CarLogic.EngineTurnedOn`) plays `CarLogic.engineStartAudio` once on the engine object's `AudioSource` and, 0.94 s later, loops the installed engine's `EngineComponent.engineAudio` at its `engineAudioPitch` (divided for damage and fuel mix).
- `MainMenuBook.Start` runs when the title screen opens.

## Implementation

- `src/Game/MenuRevving.cs`, started from `MenuStart.Attach` (the prefix in `MainMenuBook.Start`). A component on the `MainMenuBook` object waits 5 seconds, then finds the menu car (`CarLogic`) and its clips: the start clip and the installed engine's loop and pitch where the car has them, else the game's clips by name among the loaded ones (`Engine_Start`, `EngineStart_01`, `ignitionStart`; `Engine`, `lowIdle`, `medIdle`).
- It plays them on an `AudioSource` of its own on the car's engine object, with the 3D settings of the car's engine sound: the start clip, after 0.94 s the loop at the idle pitch and 0.8 volume. A rev raises the pitch to 1.6 times idle (1.9 for longer revs) and the volume to 1 within 0.15 s, holds for the rest of its length, and falls back within 0.35 s; the revs of a rhythm are 0.2 s apart.
- Sound only: the car's physics, controls, and engine state are not touched, so the car cannot move. The component ends with the title screen.
- With debug messages on it logs, prefixed "Menu revving:", which car and clips it uses, or that no engine sound was found.
