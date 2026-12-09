# Save format

How Jalopy 1.0 stores its save, derived from the game's code (`Assembly-UnityScript.dll`, the Easy Save 2 library `ES2.dll`) and its save files. The app reads and writes it in `src/Core/Save` (`Es2File`, `Es2Record`, `Es2Hash`).

## Folder and files

- The save is the folder `%USERPROFILE%\AppData\LocalLow\MinskWorks\Jalopy` (Unity's `persistentDataPath`). There is one save; settings such as resolution and volume live in the same folder.
- The game calls Easy Save 2 with keys of the form `file` or `file?tag=name`. A key without `?tag=` is a file of its own (no extension, for example `moneyAmount`) holding one record with an empty tag. Four files hold several tagged records: `hubSpawn.txt`, `inventorySave.txt`, `keyboardInputs.txt`, and `trabbiPaint.txt`.
- A missing file or tag means "not saved": the game checks with `ES2.Exists` and uses its default (for example 100 money when `moneyAmount` is missing). A new game deletes many files instead of writing defaults.
- The files are plain: no encryption, no compression, no header, no checksum.

## Records

A file is a sequence of records up to its end; a 0x00 byte where a record should start also ends it. Little endian throughout.

| Part | Bytes |
|---|---|
| marker | `0x7E` |
| tag | .NET `BinaryWriter` string: 7-bit encoded byte length, UTF-8 (`0x00` for the empty tag) |
| length | int32: the number of bytes after this field, up to and including the terminator |
| collection key | only for collections: `0x51` array, `0x52` dictionary, `0x53` list, `0x54` hash set, `0x55` queue, `0x56` stack |
| type key | `0xFF` (type given by hash) |
| type hash | int32 hash of the value's .NET type name; a dictionary adds the key type's hash |
| payload | the value |
| terminator | `0x7B` |

- Type hash: `ES2Type.GetHash(Type.ToString())`, a Paul Hsieh style hash (`Es2Hash`). The game's saves hold `System.Boolean`, `System.Int32`, `System.Single`, `System.String`, and `UnityEngine.Color`, single or as `List<T>`.
- Payload: Boolean one byte (0 or 1); Int32 and Single four bytes; String as the tag; Color four Singles (r, g, b, a). A list is `0x00`, an int32 count, then the items.
- Reading skips a record by its length field, so the length must be exact. When a record's type hash is not the one the game expects at that key, Easy Save logs an error and the game reads wrong data; a record therefore always keeps its type.
- Saving one tag of a multi-record file rewrites the whole file with that tag at the end, so the order of tags inside a file changes over time; the game finds tags by name.

## How the app treats a save

- The game keeps its save only in this folder (Jalopy has no Steam Cloud), so nothing replaces an edited save from outside.
- A file is read whole or not at all: anything that is not a plain record sequence is refused.
- A record is kept with its original bytes and written back from them while it is unchanged, also when its type is unknown, so a file round-trips byte for byte.
- A changed record keeps its tag and type; reading a value as another type is refused.
- The folder is loaded whole (`SaveGame`); a file that is not readable is listed and never changed. Keys are the game's own (`moneyAmount`, `trabbiPaint.txt?tag=customPaintRoof`); a missing record stays missing until something is set.
- Writing (`SaveWriter`) is refused while Jalopy runs and when a file to be written changed since it was loaded. It first copies the whole folder to `%APPDATA%\NorasJalopyMods\save-backups\<date_time>` with a `manifest.txt` of the files' SHA-256 (`SaveBackup`), then writes each changed file through a temporary file and a replace and reads it back; on a failure the files already written are put back from that copy. A file left without records is deleted, as the game's `ES2.Delete` does.
- Backups: the last 20 full copies are kept, plus the first one ever made (`first`), which is never deleted. A restore checks the manifest, backs up the current state, and puts the folder back to the copy. Reset story and Port to city write through the same path. Folders without a manifest (single entries kept by older versions of the app) are neither listed nor pruned.
- Known values (`SaveSchema`): every value the game 1.0 code saves, with its group, type, and range, and whether the app may change it: through `SaveEdit`, or through `CarEdit` with the game's catalogue for the values whose valid range comes from it (part, tyre, and sticker IDs, extras, capacities). Read only are, among others, the tutorial flag, the economy state, the inventory items (they go only with the roof rack), and the key bindings. Keys the schema does not know are read only. Values that feed achievements carry a note (odometer, cleanings, the original-part flags).
- Load checks (`SaveSchema.Check`): values stored with another type than the game reads, values outside their range, and values missing beside the ones that need them (a fitted water tank without its charges, an extra without its weight, a sticker without its colour, a paint without its shine, inventory lists of different lengths); the game reads those without checking and stops loading.
