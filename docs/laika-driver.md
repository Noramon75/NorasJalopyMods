# Laika driver

Quality of Life > Car, three-way switch `LaikaDriver`: off (`game`), third person (`thirdperson`), in the car (`seated`). The game's own driver figure (helmet, Laika overall) sits in the driver's seat of the player's car: hands in his lap, and on the steering wheel while the player drives. Game behavior it relies on and its implementation, derived from the code and scene data of game 1.0 and checked in game.

## Game behavior it relies on

- The car (`FrameHolder`, parent of `TweenHolder/Frame`) carries an inactive figure `Laika_Driver` in the game scene (and in the main menu's cars): an Animator with the controller `MaleNPC`, which has only standing idles, a script `NPCAI`, scale 0.5, placed below and beside the car. The game never shows it.
- Its skeleton is the uncle's, bone for bone with the same local positions; only the root bone is called `JawBone_001` instead of `JawBone`. The traffic drivers (`NPCDriver_01`, controllers `LadaDriver`/`YugoDriver`) have the same skeleton at half size with the root `JawBone_005`.
- The animation clips are Generic: they bind to bones by path from the Animator's object, so a clip of the uncle drives the figure once its root bone has the uncle's name.
- The uncle rides in the passenger seat parented to `Frame/UncleCarTransform` (local position and rotation zero) and plays `Uncle_car_Stationary_idle` in the stopped car; the clip itself moves his body about 1.21 `FrameHolder` units sideways onto `R_Seat`. `L_Seat` is the driver's seat, 0.742 units left of `R_Seat`; the steering wheel `CarLogic.steeringWheel` is in front of it.
- The steering wheel mesh is a flat ring around its origin (outer radius 1.11 mesh units, most rim vertices at 1.07), turned about its forward axis.
- Unity 4.5 has `Animator.Play`, `Animator.Rebind`, and a settable `runtimeAnimatorController`; it has no IK for Generic avatars.

## Implementation

- `src/Game/LaikaDriver.cs`, started from `SceneStart.Attach` (no patch site of its own), only in the game scene. A component on `FrameHolder` finds the figure and the uncle's controller (retried once a second for up to 30 seconds), switches the figure's script off, renames its root bone to `JawBone`, gives it the uncle's controller in the state `Uncle_car_Stationary_idle`, and activates it with root motion off.
- Placement: the uncle's placement moved by the distance from `R_Seat` to `L_Seat`, then sideways so that the pelvis is above `L_Seat` (the uncle's pose leaves it about 0.12 units towards the middle). The figure stays a child of `FrameHolder`, which has a positive scale (`Frame` is mirrored).
- After the Animator each frame (`LateUpdate`):
  - Legs: where a thigh or shin would cross the steering wheel's disc, the thigh is turned down about the car's right axis (at most 30°) until the leg passes below the rim with a margin. This holds in both poses, so the legs do not change when the player starts driving.
  - While driving: the left arm is bent onto the rim by a two-bone solve (upper arm, forearm, wrist) at ten o'clock, elbow down and out, with the wrist 0.6 hand lengths short of the rim so that the hand lies on it; its hand keeps the seated pose's orientation. The right arm, down to the finger and thumb bones (the thumb hangs from the forearm in this skeleton), becomes the mirror image of the left one across the car's middle plane; how each right bone's axes relate to the mirrored left bone's is taken once from the body mesh's symmetric bind pose. The right arm is then solved again to put its wrist at the mirror image of the left wrist across the wheel's middle plane, since the shoulders are not symmetric to the wheel, and the hand, fingers, and thumb get back their mirrored orientation.
  - The traffic drivers' wheel pose fits the same skeleton at half size, but it raises the knees and arms towards the first-person camera and is made for the Lada's wheel, so it is not used.
- Visibility: shown while the player sits in a seat of this car or drives it, one second after sitting down (the game's getting-in movement), hidden at once when the player gets up; with "third person" only while the third-person view is on as well (`ThirdPerson.Active`, mod Third-person view). Hidden means the figure's renderers are off; its Animator runs on (culling mode AlwaysAnimate), so it is in pose when it appears.
- With debug messages on it logs, prefixed "Laika driver:", the positions of pelvis, head, hands, knees, seat, wheel, and grip points in `FrameHolder` space after each pose change, the leg turns, and every shown/hidden change.
