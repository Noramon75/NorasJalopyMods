# Alarm clock and back seat

Game behavior behind the mods Silent alarm clock and Remove the back seat bundle, derived from the code and the scene data of game 1.0 (2026-11-27); not yet checked in game.

- Alarm clock: `AlarmClock.Start` starts the alarm (`AlarmGo`) on the clock at home unless the saved `alarmSilent` is set; it rings for 7 seconds or until the button is pressed, which saves `alarmSilent`. Silent alarm clock skips `AlarmGo`; nothing is saved, the button stays in its position.
- Back seat: the covered bundle is the object `backseatJunk` in the game scene, a mesh below the car's frame without collider or script; nothing in the code refers to it. Remove the back seat bundle deactivates it once per car (prefix in `CarLogic.Update`).
