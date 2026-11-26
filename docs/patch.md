# How the patch works

## Target

- Game: Jalopy, Steam App 446020, game version 1.0.
- File: `Jalopy_Data/Managed/Assembly-UnityScript.dll`, 2,094,080 bytes. Not `Assembly-CSharp.dll`.
- SHA-256 original: `806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f`
- SHA-256 patched: `97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2`

The hashes are the safety boundary: the patcher accepts only these two states. The offsets are valid only for this exact file and must never be applied to another game version.

## Byte edits

The patcher changes 80 single bytes in the compiled CIL code, without recompiling and without changing the file length. The offsets in `src/main/NoWear.ps1` are absolute, zero-based file offsets, not RVAs and not method-relative IL offsets. Each entry is a triple of offset, original byte, and replacement byte (decimal).

- 79 times `0x59` (`sub`) becomes `0x26` (`pop`).
- Once `0x58` (`add`) becomes `0x26` (`pop`), at offset 1687094 (`currentFuelAmount`).

A typical update is `ldfld <field>; <load amount>; sub; stfld <field>`. `sub` consumes both values and pushes the result; `pop` discards the amount and leaves the loaded field value on the stack, so the field is written back unchanged. Nothing is refilled or repaired; low values stay low.

| Field (comment in the script) | Edits | Meaning |
|---|---:|---|
| `condition` | 55 | part condition and wear |
| `charge` | 10 | charge values, mainly the battery |
| `currentFuelAmount` | 5 | fuel in the tank |
| `fuelMix` | 4 | fuel-oil mix |
| `fuelTillOilDown` | 4 | counter for mix degradation |
| `currentWaterCharges` | 2 | water supply |

The field comments come from the original analysis, which attributed the sites to tyres, engine, air filter, carburettor, leaks, potholes, and collisions among others. A per-method disassembly listing was not kept. Before extending or changing the edit list, disassemble the affected methods (ILSpy or dnSpyEx) and check field references, operand order, and control flow; suppressing the single `add` in particular may affect another update path.

## Switching

1. The patcher refuses to run while the `Jalopy` process is running.
2. It hashes the selected DLL: original means "switch on", patched means "switch off", anything else is rejected without change.
3. On first activation it copies the original to `<DLL>.nowear-original`; an existing backup must have the original hash.
4. It checks the expected byte at every offset and swaps old and new bytes in memory (reversed when switching off).
5. It writes a temporary file next to the DLL, checks its hash, replaces the DLL with `File.Replace` using a temporary swap backup, checks the hash again, and deletes the swap backup only on success.

## Verification status (2026-11-26)

- Binary: applied to the original DLL in memory, all 80 original bytes matched and the patched hash was reached; reverting all edits reproduced the original hash.
- In game (patcher 1.1, user report): a drive to Dresden and beyond without the fuel level dropping, parts stayed at full condition.
- Not checked in game: water, fuel-oil mix, battery, every damage path, switching off on Windows, and the achievements "There, and back again." and "It's a Classic".
