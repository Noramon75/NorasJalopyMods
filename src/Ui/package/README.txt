Noras Jalopy Mods
=================

A mod collection for Jalopy, game version 1.0 (original_jalopy on Steam, 1.09 on GOG).
Check the internet for how to switch the version on Steam or GOG.

Requirements: Windows 10 or 11 with the .NET 10 Desktop Runtime (x64), from
https://dotnet.microsoft.com/download/dotnet/10.0 ("Run desktop apps"). Without it,
Windows offers the download when NorasJalopyMods.exe starts.

Use at your own risk. The mods change the game's code; back up your saves
(AppData\LocalLow\MinskWorks\Jalopy in your user folder) before you use them.
The software comes without any warranty (see LICENSE.txt).

Use
---

1. Unpack this folder anywhere and start NorasJalopyMods.exe. If you have a version before
   2.5, delete its folder completely first and do not unpack over it: the folder structure
   has changed. Your settings are kept, they are in %APPDATA%\NorasJalopyMods.
2. Choose the folder of Jalopy (the one with Jalopy.exe). Installations in your Steam
   libraries are offered. Only game version 1.0 is supported.
3. Select mods in the tabs on the left (Big Mods, Stability & Fix, QoL, Economy, Cheat, Graphics, Sound) and click
   Apply. The fixes of the game's bugs are switched together with "S.C.R.E.W. Bugs"; the bug
   symbol next to it lists them. Mods that cannot be combined are greyed out; the tooltip says why.
4. Click Start game. Changes made in the app take effect at the next game start.

At start the app asks GitHub (api.github.com) in the background for the latest release
of this project. When it is newer than your version, the row App Version of the tab App
shows a link to it. The request carries no personal data; when it fails, nothing is shown.

In the game, "Nora's Mods" (in the pause menu below Options, and in the title screen's
options below Credits) switches the mods while you play, with the same rules as the app.
Most changes act at once; some act at the next load or for places the game creates
later, as the menu says. The menu is there while the mods are installed.

"Debug messages & logs" (tab Debug) shows a short line on the screen whenever a mod acts, for
testing, and adds these lines and everything the game logs to the log file. Every game
start writes such a file to the folder logs of the settings folder, also without the
switch. The icon button next to it deletes these files.

Mods marked with a warning sign can cause bugs or break a game; save before using them.
Mods marked with crossed swords cannot be on together with another mod; the sign's
tooltip names it and the reason.

While mods are installed, a Mini Laika hangs from the rear-view mirror.
While any mod is on, a "Powered By Nora's Mods" oval sits on the boot lid;
it says "Cheater Edition" while a cheat is on, or "Hard Mode" / "Hard+ Mode" while
Hard mode is on and no cheat is.

Files
-----

- The app changes Jalopy_Data\Managed\Assembly-UnityScript.dll once and puts
  NorasJalopyMods.Game.dll next to it. It also replaces Jalopy_Data\Mono\mono.dll with a
  rebuild of the game's Mono runtime that fixes the game's random crashes. Both files come
  from the folder v1.0 of this package; keep it next to NorasJalopyMods.exe. Which mods act
  is read at game start from %APPDATA%\NorasJalopyMods\mods.ini; the in-game menu writes it too.
- The original game files are backed up in %APPDATA%\NorasJalopyMods\backups.
- "Reset" switches all mods off at once; the game stays prepared for them.
- "Restore original" (tab App, the arrow button next to the backup) puts the original game files back and
  removes the mods from the game. Applying with no mod selected does the same.
- Your save games are in AppData\LocalLow\MinskWorks\Jalopy (folder button on the tab Game).
- The page Save Editor shows the values of your save and changes
  the ones it knows. Wrong values can break the save, and changed values can unlock achievements
  you have not earned. The whole save is backed up first, in %APPDATA%\NorasJalopyMods\save-backups;
  Restore in the editor puts a backup back.

Uninstall: click Restore original, then delete this folder and %APPDATA%\NorasJalopyMods.
