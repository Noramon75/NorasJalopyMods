# Radio

The car radio of game 1.0 and the mod that plays the player's own music on it. Game behavior derived from the code of game 1.0.

## Game behavior

- There is one radio and no station: `RadioFreqLogic` is the power knob (despite its name), `RadioVolLogic` the volume knob. The music plays on the `AudioSource` of the `RadioFreqLogic` object; a second source plays the static noise (`radioStatic`).
- `RadioFreqLogic.Start` starts the coroutine `ArrangeShuffle`: it copies the game's songs (`songListings`) into `songShuffle`, shuffles them (Fisher-Yates), and, unless `RouteGenerator.drivingTowardsHome`, inserts the jingle of the current country (`countrySpecificIndents[routeLevel]`) at the positions 0, 3, 6, 9, 12, and 15: jingle, song, song, jingle, and so on, six jingles per round. Then it plays the first entry.
- `RadioFreqLogic.Update` starts the next entry whenever the source does not play (`NextSong`), and reshuffles when the list is used up. The music plays from the scene's start, also while the radio is off; off only fades the volume.
- Switching on and off (`Trigger`, from a click on the knob or from `IgnitionLogic`) needs a battery with charge (or the engine running) and condition; it sets `CarLogic.radioOn` and tweens the knob. `RadioVolLogic.Update` fades the music source's volume per frame: to 0 while the radio is off, to 1 (loud) or 0.5 (quiet) while it is on. `mainMenu` sets the source's pitch to the time scale (time speed-up).
- The Extra buttons key for the radio is a prefix in `RadioFreqLogic.Update` that sends the knob `Trigger`.
- The knob glows while the cursor is on it: `RaycastEnter`/`RaycastExit` swap its material, and `Update` pulses the glow (`_RimPower`).
- Nothing about the radio is saved. The title screen has a radio of its own in the Laika there (`RadioFreqLogic` in that scene too).
- The music is serialized `AudioClip`s in the scene data; the game loads no music from disk. The car radio has 12 songs in the languages of the route's countries, all played everywhere; all six country jingles are the same clip, `RBI_DEBUGRadioIndent` (14 s), and the three `intermissionListings` are empty. As the music plays from the scene's start with the radio usually still off, that clip, first in the list, is rarely heard. Unity 4.5's Windows player loads WAV and OGG Vorbis at runtime through `WWW`, but not MP3: `GetAudioClip` returns null and the player logs "Streaming of 'mp3' on this platform is not supported".

## Radio plays your own music

Source: `src/Game/Radio/SfxRadioMusic.cs`, `src/Game/Radio/SfxRadioMusic.Rules.cs`, `src/Game/Radio/SfxRadioMusic.Info.cs`; MP3 decoding `src/Shared/Audio/Mp3Decoder.cs` and `Mp3Frames.cs`; track list `src/Shared/Audio/RadioList.cs`; app side `src/Core/Radio/`.

Sound > Radio, key `RadioMusic`: `game` (the game's music), `shuffle` (own music, shuffled), `list` (own music, in the list's order). The app shows it as a switch (game or own music) with a Shuffle switch below it (on: `shuffle`, off: `list`), usable while the first is on. Set in the app only; the in-game mod menus do not show it. Own music replaces the game's songs and its country jingle: the radio plays only the chosen files.

### Source and track list (app)

- The source is a playlist file or a folder, chosen in the app below the switch and kept in `app.ini` (`RadioSource`). The app reads it when it is chosen (playlist or folder button) or read again (magnifier button), in the background, and writes the track list `radio.m3u8` next to `mods.ini`: UTF-8, one absolute path per line (`RadioList`). The game reads only this file, so the source cannot change in the game.
- Playlists (`PlaylistReader`): M3U (UTF-8 when valid, else Latin-1), M3U8, PLS (`FileN=`, by N), XSPF (`<location>` of each `<track>`), WPL and ZPL (`<media src>`), ASX (`<ref href>`). Entries keep the list's order; relative paths resolve against the list's folder, `file:` URIs (drive and UNC, percent-encoded) become Windows paths, other URIs (`http`) are left out.
- A folder (`RadioSource`) gives every file below it, subfolders included, sorted by path; unreadable subfolders are skipped.
- Only MP3, WAV, and OGG files go into the list; other formats and playlist entries whose file is missing are left out, and the status line under the source counts them ("4902 tracks. Left out: 12 incompatible or no music files, 3 missing."); the app log names the extensions left out.
- The app asks Windows at its start whether it can decode MP3 (`Mp3Decoder.Available`: an ACM stream from MP3 to PCM, opened with the query flag). Without the codec the switch is blocked with the reason as its tooltip. Apply refuses Radio plays your own music without the codec, while the source is being read, or when the track list has no track.

### Playback (game)

- Started from `SceneStart`, for the car radio only; the title screen's radio keeps the game's music. With `RadioMusic` at `shuffle` or `list` and at least one playable entry in `radio.m3u8`, a component is added to the `RadioFreqLogic` object.
- The play order is built once per game session (`SfxRadioMusicRules.Order`): the files shuffled or in the list's order. A new scene goes on with the same order. In list order the file started last is saved in `radio-position.txt` next to `mods.ini`, and a new game start resumes after it (`Resume`). Shuffled starts a new random order when one is used up, never with the file that just played.
- The component loads the first entry while the game's song plays; once it is ready it disables `RadioFreqLogic` (whose `Update` would start the next game song whenever the source stops) and plays its clips on the same `AudioSource`, so the knobs, the battery, the fade, and the time speed-up act on them as on the game's songs. Clicks and the knob's material swap still reach the disabled component through `SendMessage`; the glow pulse and the Extra buttons key (which its `Update` handled) are handled by the mod.
- A track has ended when the source stopped at the end of its clip (a paused source keeps its time). The next entry is prepared while one plays. The entry prepared but not played when a scene ends is the first of the next scene.
- MP3 files are read and decoded on a worker thread by Windows' own MP3 codec through the Audio Compression Manager (`msacm32.dll`, codec `l3codecp.acm`) into 16-bit PCM, then copied into an `AudioClip` (`AudioClip.Create`, 3D like the radio's source) five seconds of audio per frame, so no frame stalls. WAV and OGG are loaded through `WWW` (`file://` URI). A finished own clip is destroyed.
- A file that cannot be read or decoded is skipped with a warning in the log. After 20 failures in a row (or as many as there are entries) the mod gives the radio back to the game: `RadioFreqLogic` is enabled again and plays the game's music, as it also does when no file loads at all (a network drive that is not connected).
- The log names the number of tracks and the order at the scene start (Info); with debug messages each track it starts.

## Uncle knows it all

Source: `src/Game/Radio/SfxRadioUncle.cs`, `src/Game/Radio/SfxRadioUncle.Info.cs`; tags `src/Shared/Audio/TrackTags.cs`.

Sound > Radio, switch `RadioUncle`, usable only with Radio plays your own music (`OnlyWith`): the app shows it below Shuffle and switches it off with Radio plays your own music. Also in the in-game mod menus; it acts at once.

- While a file is loaded the mod reads its artist and title: ID3v2 (2.2, 2.3, 2.4; text in Latin-1, UTF-16, or UTF-8; the first of several values) and ID3v1 in MP3 files, the Vorbis comments `ARTIST` and `TITLE` of an OGG file, `IART` and `INAM` of a WAV file's `LIST`/`INFO` chunk. The line is "<artist> - <title>", the title alone without an artist, else the file name without its extension.
- Once an own track has played five seconds (`AudioSource.time`), and only then, the uncle says the line if the radio is on (`CarLogic.radioOn`) and the player sits in the car's seat or drives; otherwise that track stays unnamed.
- During the story he speaks as when the radio is turned up (`UncleLogic.RadioTurnedLoud2`): `InterruptCheck` under a name of the mod's own decides whether he may (he sits in the car, `isSat`; not while `restrictTalk` or `uncleAtHome`; not while the same line still runs) and puts a running story conversation back at the start of his queue, `InterruptSpeech` types the line with his voice and animation, waits for the click, and resumes the queue. Like his other lines it holds the player's input (`DragRigidbody.inputRestrict`) until the click; Dialogs continue by themselves continues it, Dialogs hidden for the uncle hides it.
- After the story (`uncleGoneForever`) the uncle cannot speak; with Uncle rides along ([uncle.md](uncle.md)) the mod shows the same bubble itself in the steps of `InterruptSpeech`, without his voice and without the bubble's tail (which would point at the real uncle below the map), unless another speaker's bubble is open. Without Uncle rides along he stays silent.
