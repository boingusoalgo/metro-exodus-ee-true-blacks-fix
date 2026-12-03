# Metro Exodus Enhanced Edition — True Blacks Fix

Removes the faint grey-blue haze that Metro Exodus Enhanced Edition lays over the whole
image, so blacks are actually black again — across the entire campaign and both DLCs.

Nexus Mods page: *(coming soon)*  ·  License: MIT

## What causes the tint

Every weather preset in the game has a post-processing colour offset, `pp_clr_add`,
that adds a colour (usually a pale cyan-blue) over the whole frame at roughly 5–40 %
strength. It lifts black to a blue-grey. All 338 presets are compiled into one file,
`content\weather_handles_storage.bin`; 221 of them use the haze.

This fix sets the haze **strength** (the `pp_clr_add` alpha channel) to 0 in every
preset except the photo-mode filters. Nothing else is changed — in testing, only the
4,454 bytes of those float values differ from the original file.

Measured in the Exodus SDK editor (Volga, night): darkest pixels went from about
RGB 21,40,51 to RGB 0,0,4.

## How it works

No game files are distributed. `TintFix.cs` runs on your PC and:

1. reads the game's archive index `content.vfx` and checks it can be rebuilt byte-for-byte;
2. extracts and decompresses (LZ4) `weather_handles_storage.bin` from your own install;
3. walks the 4A config format and zeroes each `pp_clr_add` alpha key;
4. backs up `content.vfx`, writes the patched data to a new `content_99.vfs0`, and
   writes a `content.vfx` whose weather entry points at it (the standard
   `content_99.vfs0` patching method); then verifies the result.

If anything isn't recognised it stops **before** writing anything.

The `.bat` files only launch `TintFix.ps1`, which compiles `TintFix.cs` with Windows
PowerShell's built-in `Add-Type`. There is nothing to build by hand and no binaries in
this repo. The tool makes no network connections and only touches files in the game folder.

## Install

1. Close the game.
2. Copy the `_tint_fix` folder into your Metro Exodus Enhanced Edition folder
   (the one with `MetroExodus.exe` and `content.vfx`).
3. Run `_tint_fix\APPLY_tint_fix.bat` and wait for the green **Done**.

After a game update or "Verify integrity of game files", run `APPLY_tint_fix.bat`
again — it is safe to run any time.
Uninstall: run `UNINSTALL_tint_fix.bat` (or verify game files in Steam).

Tested on the Steam version of the Enhanced Edition. The original 2019 edition is not
supported (the tool refuses rather than changing anything).

## Credits

- 4A Games & Deep Silver — Metro Exodus and the Exodus SDK, used to find and confirm the cause
- Cobalt (cobaltmods) — Metro Exodus Mod Tools; Enhanced Edition archive-format documentation and the repacking approach used here
- iOrange, Arkady Baganin, Vladimir Goncharenko & Alexander Shubin — MetroPacker, origin of the `content_99.vfs0` patching method
- iOrange — MetroEX, the original reverse engineering of Metro Exodus' archive format
- Yann Collet — the LZ4 compression format

Metro Exodus is a trademark of 4A Games / Deep Silver. This is an unofficial fan-made
fix, not affiliated with or endorsed by them. Use at your own risk; keep the backup.
