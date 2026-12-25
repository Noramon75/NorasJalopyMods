# Uncle

Mods of the uncle (`src/Game/Uncle`): Uncle rides along, Fix: Uncle back at home after the story, Fix: Uncle keeps looking at the player while driving, Fix: Uncle gets out at the shop, Fix: Uncle falls silent in Bulgaria and Turkey, Fix: Uncle waits in the lobby with the room open, Fix: Uncle stuck after a crash, Fix: Uncle's story skipped by leaving him, Restart story. Facts are derived from the code and the scene data of game 1.0.

## Uncle rides along

Source: `src/Game/Uncle/QolUncleRidesAlong.cs`, `src/Game/Uncle/QolUncleRidesAlong.Info.cs`.

QoL > Uncle, switch `UncleRidesAlong`. After the story the uncle sits in the passenger seat of the player's car again; his suitcase, which lies there after the story, is hidden. Game behavior it relies on and its implementation, derived from the code of game 1.0.

### Game behavior it relies on

- The story is over when `UncleLogic.uncleGoneForever` is set: in the night in Istanbul on the way out (`UncleLogic.SuitCaseOutOfBed`), saved as `uncleStoryCompleted` on the next wake-up and read back on every load (`mainMenu.LoadUncleDetails`). See [one-time-actions.md](../one-time-actions.md).
- After a load with the story over, `UncleLogic.UncleGoneForeverLogic` (3.5 s after the load) moves the uncle far below the map and his suitcase (`UncleLogic.suitcase`) to `CarLogic.suitcaseHolder` on the passenger seat. There the suitcase opens with the letter of the current `routeLevel` (`OpenBreifcaseLogic.CarTrigger`); clicking a letter fills its diary stamp and unlocks its Steam achievement (`mainMenu.UnlockLetter`, `stampSave0..5`).
- During the trip the uncle rides parented to `Frame/UncleCarTransform` and plays `Uncle_car_Stationary_idle` in the stopped car ([car.md](car.md#laika-driver)).

### Implementation

- `src/Game/Uncle/QolUncleRidesAlong.cs`, started from `SceneStart.Attach` (no patch site of its own), only in the game scene. A component on `FrameHolder` decides once: if `uncleGoneForever` is set within 20 s after the scene starts (so a finished story was loaded), the uncle rides along for this session; otherwise nothing changes, also not after the farewell later in the same session.
- The uncle shown is a copy of his model: his transforms (bones included) with his skinned and plain mesh renderers, without his billboard, navigation blocker, and suitcase, and without any script or collider. An Animator with his avatar and controller plays `Uncle_car_Stationary_idle` (root motion off). The real uncle is not touched, so his story, dialogue, and motel code cannot react; he does not talk and the story stays finished; only Uncle knows it all shows a bubble for him with the radio track ([radio.md](radio.md#uncle-knows-it-all)).
- The copy is a child of `FrameHolder` (positive scale; `Frame` is mirrored) at the position and rotation of `Frame/UncleCarTransform`, at the uncle's own size. The player can sit only in the driver's seat, so the passenger seat stays his.
- The suitcase's renderers and colliders are switched off (checked once a second), so it is neither seen nor clickable.
- Achievements: with diary stamps still missing, the letters of the countries can not be read after the story, so the letter achievements ("State Denial, August 1989" … "Goodbye") stay locked while the mod is on. The app shows an orange trophy ("May prevent").
- With debug messages on it logs, prefixed "uncle rides along:", the decision, the copy (transforms, renderers, seat), and the hidden suitcase.

## Fix: Uncle back at home after the story

Source: `src/Game/Uncle/FixUncleHome.cs`, `src/Game/Uncle/FixUncleHome.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleHomeFix`. Game behavior behind it, derived from the code of game 1.0:

- After a load with the story over, `UncleLogic.UncleGoneForeverLogic` parks the uncle at (-1000, -1000, 0), far below the map, but his flag `UncleLogic.uncleAtHome` stays set (the constructor sets it, nothing clears it after the story).
- When the player drives home, `SpawnContinue` spawns the start area and moves the object tagged `Uncle` to its `HomeLogic.uncleStartLoc` whenever `uncleAtHome` is set; at a sleep at home `HomeLogic.GateClose` moves him there without asking. Either puts the uncle back in front of the garage, where nothing of his story runs any more: he stands there without a word and cannot be talked to, until the next load parks him again.
- Clearing `uncleAtHome` instead is no fix: then the morning code (`BedLogic.UncleReadyForNextDay`) runs `UncleGoneForeverLogic` every day, which destroys two children of the passport each time.

Implementation: `FixUncleHome.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds a component to the `RouteGenerator` object. Twice a second, at route level 0 or 1 (where a start area exists; the story ends in Turkey, far from there), with the story over (`uncleGoneForever`) and the uncle above y -500, it moves him back to (-1000, -1000, 0), the game's own place for him, and logs it. His flags stay as they are.


## Fix: Uncle keeps looking at the player while driving

Source: `src/Game/Uncle/FixUncleHead.cs`, `src/Game/Uncle/FixUncleHead.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleHeadFix`. Game behavior behind it, derived from the code of game 1.0:

- The uncle's head follows the player's cursor through a `HeadLookController` (`Assembly-CSharp`) on his object: its `LateUpdate` bends the head and neck bones toward `target`, which `CursorHit` writes every frame, by `effect`; with `overrideAnimation` the bones start from their rest pose each frame.
- `UncleLogic.HeadLookOn` and `HeadLookOff` send `HeadLookControllerOn` and `HeadLookControllerOff`, which set `headLookOff`; `LateUpdate` returns at once while it is set. When he is seated, `UncleLogic.Update` sends the off message once and the on message never, so the bones keep the last bend toward the cursor unless the seated animation keys head and neck.

Implementation: `FixUncleHead.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds a component to the `RouteGenerator` object. When `UncleLogic.isSat` turns true it sets `headLookOff` false and `overrideAnimation` true and lowers `effect` from its value to 0 over one second, then sets `headLookOff` true. When he gets out (or the switch goes off) it restores `effect` and `overrideAnimation` and sets `headLookOff` to what the game's own state (`UncleLogic.headLookOn`) expects. `HeadLookController` is read by reflection, since `Assembly-CSharp` and `Assembly-UnityScript` both contain some of the same game types and the mod assembly can reference only one of them.

## Fix: Uncle stuck after a crash

Source: `src/Game/Uncle/FixUncleCrash.cs`, `src/Game/Uncle/FixUncleCrash.Rules.cs`, `src/Game/Uncle/FixUncleCrash.Patch.cs`, `src/Game/Uncle/FixUncleCrash.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleCrashFix`. Game behavior behind it, derived from the code of game 1.0:

- `CarControleScript.OnCollisionEnter` starts `UncleLogic.CarCollisionLight`, `CarCollisionMed`, or `CarCollisionHeavy` by name on every contact (car speed 10 to 30, 30 to 60, and 100 and up), whether the uncle talks or not. Each sets `interruptChecker`, starts `InterruptCheck` (which stops a running story item and queues it again), clears `speechStack`, and starts `InterruptSpeech`, which types the line and waits for a click.
- Nothing serialises the speech coroutines. Two collision lines a few frames apart, or a route line (`DialogueCheck` tests `dialogueConvoItem` only, not `interruptConvoItem`) that starts while a collision line waits for its click, run two speeches at once: each types into the same label, and they share `speechStack`, `textFinished`, `canSpeak`, and `DragRigidbody.inputRestrict`. The text is garbled and the click that should end it can be taken by the other speech.
- An interrupting line (crash, speeding, loud radio, open window, ...) sets `interruptChecker`, starts `InterruptCheck`, and looks 0.2 seconds later whether he can speak. `InterruptCheck` needs two to three frames, so below about 15 frames per second the line can look too early: it ends without a word, or the late check stops its `InterruptSpeech`. The check then sets `interruptConvoItem`, which only the end of `InterruptSpeech` clears, so it stays set.
- The speech state lives in memory only (`isTalking`, `canSpeak`, `dialogueConvoItem`, `interruptConvoItem`, `textQueue`, ...). Sleeping does not reset it (`BedLogic.UncleReadyForNextDay` resets only the route dialogue level and seats him); loading a save does.

With the fix:

- `FixUncleCrash.Collision` replaces the three `StartCoroutine` calls in `OnCollisionEnter`. A collision starts the uncle's reaction only while he is not talking and no collision line is pending (`interruptConvoItem` and `interruptChecker` empty), and not within one second of the last reaction (`FixUncleCrashRules.Reacts`). A dropped collision does nothing else; the game's other collision effects are unchanged.
- `FixUncleCrash.Route` is a prefix of `UncleLogic.DialogueCheck`. While `interruptConvoItem` is set it sets `canSpeak` false (the calling story coroutine then ends, as it does when the uncle is busy), puts the pending route line (`dialogueChecker`) at the front of `textQueue`, and refuses; `ResumeTalkingFromList` starts it when the collision line is over.
- `UncleCrashWatch` (a component on the RouteGenerator, started by `SceneStart`) gives up an interrupting line that never speaks: when `interruptConvoItem` or `interruptChecker` is set and no speech bubble shows (`Director.dialogueBubble` inactive) for 2 seconds and 10 frames (`FixUncleCrashRules.Stuck`), it stops `InterruptCheck` and `InterruptSpeech`, clears both strings, and starts `ResumeTalkingFromList`, so the queued lines go on, among them `CarStoppedAtMotel`, which makes him get out at the motel. The bubble object is active while any line is spoken, also with the dialogs hidden; a line that waits for its click keeps it.
- `FixUncleCrash.Reset` is a prefix of `BedLogic.UncleReadyForNextDay`, so it clears the state before the game seats him and starts the day's first speech: it stops the speech coroutines (`InterruptCheck`, `InterruptSpeech`, `DialogueCheck`, `DialogueSpeech`, `ResumeTalkingFromList`, `ClearDialogue`), clears the flags and strings listed above, `textQueue`, and `speechStack`, releases `inputRestrict`, stops the typing (`DialogueStuffs.StopTypeText`), clears the label, and hides the bubble (`Director.BubbleOff`).

## Fix: Uncle gets out at the shop

Source: `src/Game/Uncle/FixUncleShopStop.cs`, `src/Game/Uncle/FixUncleShopStop.Rules.cs`, `src/Game/Uncle/FixUncleShopStop.Patch.cs`.

Game behavior behind the mod Fix: Uncle gets out at the shop (`UncleShopStopFix`), from the code of game 1.0.

- Every stop of the car (handbrake, ignition off, a click on the steering wheel, the end of pushing) calls `UncleLogic.HandBrakeCarStopped`. Within `motelDistanceCheck` (80 units) of the motel it starts `CarStoppedAtMotel`, and the uncle gets out and walks to the lobby. In most towns that reaches into a shop's yard.
- Outside the motel's parking trigger (`MotelLogic.carParked`) he first asks to park at the motel (`NotParkedAtMotel`). `hasToldPlayerToParkAtMotel` remembers that until the game is restarted, so afterwards every stop in reach makes him get out.
- The path nodes stand at the motel only. From a shop he walks straight to the nearest one (`AIFollow`), into the shop's gate or fence, and tries for ever. He misses the motel of that town; in Istanbul that is the end of his story.
- With the fix he gets out only while the car is on the motel's plot or the street in front of it (`FixUncleShopStopRules.AtMotel`, measured from the parking trigger), and asks once per town. When he does not get on for 6 s on his way, `UncleWalkWatch` puts him on the next node of his path.
- A stop at a shop no longer counts as an arrival at the motel for Fix: Uncle's story skipped by leaving him, because `CarStoppedAtMotel` does not run.

## Fix: Uncle falls silent in Bulgaria and Turkey

Source: `src/Game/Uncle/FixUncleSilent.cs`, `src/Game/Uncle/FixUncleSilent.Patch.cs`, `src/Game/Uncle/FixUncleSilent.Info.cs`.

Game behavior behind the mod Fix: Uncle falls silent in Bulgaria and Turkey (`UncleSilentFix`), from the code of game 1.0.

- A route line takes its turn with `UncleLogic.DialogueCheck`: when no line has it (`dialogueConvoItem` empty), the line in `dialogueChecker` gets it and `canSpeak` is set; otherwise `canSpeak` is cleared and the line ends. The end of `DialogueSpeech` gives the turn back.
- `UncleLogic.dialogueSelected` (0 to 2, random at every scene start) picks the variant of the second route line. In `BULDialogueA1` and `TURKDialogueA1` the variant 0 starts `DialogueCheck` twice. The second check finds the turn taken by the line itself and refuses, so the line ends without speaking and keeps the turn.
- From then on every route and motel line is refused, among them `CarStoppedAtMotel`, which starts `UncleToMotelLobby`: he stays in the car at the motel. An interrupting line (a crash, speeding) clears the turn but then starts the stuck line again. In Istanbul his story cannot end that way.
- With the fix the second check is left out (`FixUncleSilent.SecondCheck`): the line keeps the turn it has, speaks, and gives it back.

## Fix: Uncle waits in the lobby with the room open

Source: `src/Game/Uncle/FixUncleRoomDoor.cs`, `src/Game/Uncle/FixUncleRoomDoor.Patch.cs`, `src/Game/Uncle/FixUncleRoomDoor.Info.cs`.

Game behavior behind the mod Fix: Uncle waits in the lobby with the room open (`UncleRoomDoorFix`), from the code of game 1.0.

- Opening the door of the rented room (`EnvironmentDoors.Trigger`) sets the uncle's `AIFollow.target` to the room's node (`MotelLogic.roomNodes[roomNumber]`). Nothing else sends him there.
- When he gets out of the car, `UncleLogic.UncleToMotelLobby` sets the target to `MotelLogic.lobbyNode` and does not look at the door. With the room rented and its door opened while he still sits in the car, he waits in the lobby until the door is closed and opened again; a night without him on the bed does not count for his story.
- With the fix the target is the room's node when the door of the rented room is open at that moment (`FixUncleRoomDoor.Target`).

## Fix: Uncle's story skipped by leaving him

Source: `src/Game/Uncle/FixUncleStory.cs`, `src/Game/Uncle/FixUncleStory.Rules.cs`, `src/Game/Uncle/FixUncleStory.Patch.cs`, `src/Game/Uncle/FixUncleStory.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleStoryFix`; like every bundled fix it is required in Hard mode. Game behavior behind it, derived from the code of game 1.0:

- The uncle is one object of the scene, not part of a town. Nothing about where he is goes into the save: the only story entries are `routeLevel`, `uncleStoryCompleted`, and `uncleTutorialCompleted` ([one-time-actions.md](../one-time-actions.md#how-the-game-keeps-the-story)).
- After every load `UncleLogic.uncleAtHome` is true (he waits for the join question, `Scene1_Logic.UncleJoinJourney`), and `BedLogic.WakeUpFromLoad` puts him next to the car in whatever town the save is in.
- Leaving a town without him is not noticed: no line, no locked gate. A player who drives on alone, sleeps in the next town, and loads the morning save has him back there; the towns between lose their story (motel talk, the letter, its diary stamp).
- In a session without a load the morning (`BedLogic.UncleReadyForNextDay`) seats him in the car wherever he stood, unless `uncleAtHome` is set.
- The story ends only with the uncle on the motel bed in Istanbul (`UncleLogic.SuitCaseOutOfBed` at `routeLevel` 5 on the way out).

With the fix:

- The town where the uncle was last at the motel with the player (0 home, 1 Dresden … 6 Istanbul) is kept in the save entry `norasUncleTown`, one file in the game's save folder like the game's own entries. In memory it changes when the car stops at a motel with him in his seat (prefix of `UncleLogic.CarStoppedAtMotel`) and on every morning after a night with him: he travels (`uncleAtHome` false) and lies on the bed, sits in the car, or is in reach of the motel (prefix of `BedLogic.UncleReadyForNextDay`). A night alone changes nothing.
- The entry is written only with the game's own save (postfix of `mainMenu.SaveData`, also "save and return home"), so loading without saving puts back the town together with the rest of the save. A load reads it (postfix of `Scene1_Logic.Start`).
- With the fix off a save deletes the entry, so a town from before cannot hide him once the fix is on again.
- A missing entry changes nothing: the uncle is where the game puts him, and the first save writes the save's town (`routeLevel` at the load), or the town of a night or motel arrival with him since.
- Outside that town the uncle is parked below the map (y -1000, as the game parks him) with `uncleAtHome` set, so he neither boards nor speaks: after a load (postfixes of `Scene1_Logic.Start` and `MotelLogic.WakeUpInTown`, which follows `WakeUpFromLoad`), on arriving home (postfix of `HomeLogic.GateClose`), and on a morning after a night without him in another town (the skip prefix replaces the seating). Home counts as a town: an uncle left in Sturovo is not at home either.
- Returning home (prefix of `mainMenu.SaveAndReturnHome`: the pause menu, the travel book's restart, and Hard+'s total loss) takes him along only when he travels with the player: his town is Berlin again, so the trip starts over with him. While he waits to be asked along he stays in his town, also when the player is there.
- When the car parks at the motel of his town before 10:00 (postfix of `MotelLogic.CarEnter`, `FixUncleStoryRules.LatestHour`) he stands where a load puts him (`BedLogic.uncleLoadTransform` of the motel's first room), with the introduction and join question of a loaded game (`Scene1_Logic.standardUncleIntroductionFinished` cleared); the player can always drive back there. Later in the day he does not come out; after a night at that motel he stands there in the morning (`BedLogic.UncleReadyForNextDay`). Once he is out he stays, whatever the hour. While Time of day fixed holds the clock, the fixed hour counts.
- In Istanbul without him the player has arrived and nothing more: the story ends only with him on the bed, so no letter, stamp, or achievement is reachable without him, and no achievement code is touched.
- A new game deletes the entry and forgets the town (postfix of `MainMenuClickers.EraseSaveData`, also with the fix off, so a stale town cannot hide him later), and so do Hard mode's reset ([world.md](world.md#hard-mode)) and [Restart story](#restart-story); the app's Port to city ([one-time-actions.md](../one-time-actions.md)) keeps it. After the story (`uncleGoneForever`) the fix does nothing.
- The prefix on `BedLogic.UncleReadyForNextDay` is patched before the one of Fix: Uncle stuck after a crash, so that fix's reset runs first.

## Restart story

Source: `src/Game/Uncle/AutoStoryRestart.cs`, `src/Game/Uncle/AutoStoryRestart.Rules.cs`; the page in the pause menu is `src/Game/Menu/AutoStoryRestartMenu.cs` ([menu.md](menu.md#restart-story)). No switch.

Once the uncle's story is finished it can be started again from the pause menu, anywhere and on every difficulty. On Hard and Hard+ the points of the finished stories buy what the player takes along and permanent upgrades; on Normal the player keeps everything, and the page only names these bonuses. A message ("The uncle's story is over. You can restart it from the pause menu.") appears once after the wake-up in Istanbul and once after every load of a save with the finished story, when the player has been free for 5 seconds.

### What a restart does

| | Normal | Hard | Hard+ |
|---|---|---|---|
| Place | Berlin, the uncle waits at home | the same | the same |
| Money | kept | reset to 100, more with the start money upgrade | reset to 50, more with the upgrade |
| Car | kept | engine parts, tyres, and extras gone, except what is taken along; replacement door, paint, and sticker stay | as Hard |
| Dirt on the car | washed off | the same | the same |
| Boot, roof rack, baskets, home storage | kept | emptied; the bought shelves stay | as Hard |
| For sale | nothing | engine parts, extras, permanent upgrades | as Hard |

- The way home is the game's own "Return home" (`mainMenu.SaveAndReturnHome`: `SaveData(3)`, `routeLevel` 0, `hubSpawn.txt` deleted), so the days of [Fix: Returning home takes no time](economy.md) count. The game's `Application.LoadLevel` in it acts at the end of the frame; before that, `AutoStoryRestart.Execute` rewrites the entries of the save just written (`AutoStoryRestartRules.Changes`): `uncleStoryCompleted`, `norasUncleTown`, and the dirt levels deleted (the game loads a missing one as clean), and on Hard and Hard+ the money and the entries of the car that Laika fan's sale resets too, except door, paint, and sticker. The inventory file is emptied as by Hard mode's reset.
- Laika fan is gone until the story is finished again, and his sales are forgotten (`EcoLaikaFan.ClearSales`), so the catalogue's prices are the normal ones. Laika shop in Berlin closes again when it is set to open after the story.
- Diary stamps, odometer, statistics, and the counts of the [story vignettes](decorations.md#story-vignettes) stay.

### Points

- Only Hard and Hard+ have points. The number of the restart is the count of finished stories on the difficulty played (`norasStoryH`, `norasStoryHPlus`). Restart n brings n / 3 points, rounded up: 1 for the restarts 1 to 3, 2 for 4 to 6, and so on. Points left over are lost; the page asks once more while they would still buy something.
- `norasRestartH` and `norasRestartHPlus` hold the count whose points are spent. A story marked as finished in the save editor adds nothing to the count, so a restart then brings no points.
- An engine part or an extra taken along costs 1 point and keeps its condition, a fuel tank, water tank, or battery also its content. Tyres cannot be taken along.

| Permanent upgrade | From restart | Points | Condition |
|---|---|---|---|
| Medium road tyres in Berlin | 4 | 2 | |
| Tool rack level 1 | 5 | 2 | |
| Hard road tyres in Berlin | 7 | 3 | medium tyres bought at an earlier restart |
| Start money x2 (Hard 200, Hard+ 100) | 4 | 2 | |
| Start money x3 (300, 150) | 7 | 3 | x2 bought at an earlier restart |
| Start money x4 (400, 200) | 10 | 4 | x3 bought at an earlier restart |
| Start money x5 (500, 250) | 13 | 5 | x4 bought at an earlier restart |
| Digital dash | 10 | 4 | |
| Roof rack | 10 | 4 | |
| Tool rack level 2 | 10 | 4 | level 1 bought at an earlier restart |
| Tool rack level 3 | 20 | 7 | level 2 bought at an earlier restart |

### Permanent upgrades

- They belong to the difficulty they were bought on (`norasUpgradesH`, `norasUpgradesHPlus`: tyres 0 to 2, plus 10 for the dash, plus 100 per tool rack level, plus 1000 for the roof rack, plus 10000 per step of the start money). Nothing deletes these entries, neither a new game nor Hard mode's reset.
- `StoryUpgradeFitter` puts them on at every start of the game scene, after the game has fitted the saved extras: the dash and the roof rack when there is none, the tool rack when its level is below the bought one. So they are there after a restart, a new game, and Hard mode's reset.
- The start money (`AutoStoryRestart.StartMoney`) is what a restart, Hard mode's reset, and a new game write. An upgrade bought at a restart counts at once.
- The four starter tyres in the garage ([home.md](home.md#the-home-cabinets)) are road tyres with the soft compound (`EngineComponent.compoundType` 1). The medium (2) and hard (3) road tyres of `CarPerformance.tyreCatalogue` (places 4 and 7) differ from them only in the grip values, the item number, the selling price, and the mesh of the compound's mark. The fitter copies these except the price onto the four tyres, once per start area. They no longer count as original parts for the achievement Purist (`puristCheck`), and Purist also rules out every extra (`BedLogic.Trigger`).
