# Jalopy No Wear

A patcher for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0, that switches off consumption and wear: fuel, water, fuel-oil mix, battery charge, and part condition stay at their current level. One switch turns everything on or off; there is no mod loader and no in-game menu.

The patcher toggles 80 single-byte edits in `Jalopy_Data/Managed/Assembly-UnityScript.dll`. It recognizes the DLL by its SHA-256 hash, refuses any other version, and restores the original byte for byte when switched off. How the patch works and what is verified: [docs/patch.md](docs/patch.md).

## Requirements

- Windows with Windows PowerShell 5.1
- Jalopy 1.0 with the unmodified `Assembly-UnityScript.dll` (or the one patched by this tool)

## Usage

The files in `src/main/` are what a user gets: `NoWear.bat`, `NoWear.ps1`, and the German user readme `LIESMICH.txt`.

1. Quit Jalopy and back up the save game.
2. Run `NoWear.bat`.
3. Select `Assembly-UnityScript.dll` in `Jalopy_Data\Managed` (the dialog opens there for a default Steam installation).
4. Confirm the shown state change. Run it again to switch the mod off.

On first activation the original DLL is copied to `Assembly-UnityScript.dll.nowear-original` next to it; this backup stays.

Empty tanks and broken parts are not refilled or repaired; the patch only stops values from decreasing.

## Project layout

| Path | Contents |
|---|---|
| `src/main/` | the patcher as shipped |
| `docs/` | how the patch works and its verification status |

## License

No license file; all rights reserved by the author. Jalopy and its files belong to their rights holders and are not part of this repository.
