METRO EXODUS ENHANCED EDITION - TRUE BLACKS FIX
================================================

SOURCE CODE (MIT license): https://github.com/boingusoalgo/metro-exodus-ee-true-blacks-fix

WHAT IT DOES
The game's weather presets add a faint grey-blue "haze" colour over the whole
image, so black is never truly black. This fix sets the strength of that haze
to 0 in every level of the campaign and both DLCs (photo-mode filters are left
alone). Nothing else about the lighting or colours is changed.

No game files are included in this download. The fix reads the weather data from
your own installed copy, patches it, and writes two files:
  content.vfx       (the game's file index - your original is backed up first)
  content_99.vfs0   (new, ~15 MB, holds the patched weather data)

INSTALL
1. Close the game.
2. Copy this whole "_tint_fix" folder into your Metro Exodus Enhanced Edition
   install folder - the one that contains MetroExodus.exe and content.vfx.
   Steam: right-click the game > Manage > Browse local files.
3. Open the _tint_fix folder and double-click APPLY_tint_fix.bat.
4. Wait for the green "Done", then press a key to close the window.

AFTER A GAME UPDATE OR "VERIFY INTEGRITY OF GAME FILES"
Those can restore the original content.vfx and turn the fix off. Just run
APPLY_tint_fix.bat again. It is safe to run any time: if the fix is already
applied it says so and changes nothing.

UNINSTALL
Run UNINSTALL_tint_fix.bat. It restores your original content.vfx from
_tint_fix\backup and deletes content_99.vfs0.
(Or use Steam's "Verify integrity of game files".)

NOTES
- Remove or disable ReShade / colour-correction presets while you judge the
  result, or they will be layered on top of it.
- If something is not recognised (for example a future update changes the file
  format), the tool stops with a red ERROR before writing anything. The message
  is also saved in _tint_fix\tintfix_log.txt.
- Built and tested on the Steam version of the Enhanced Edition. Other stores'
  copies of the Enhanced Edition should work the same way; the original 2019
  edition is not supported (the tool will refuse rather than change anything).
- Windows may show a SmartScreen/"unknown publisher" prompt for the .bat files.
  They only run TintFix.ps1, which compiles TintFix.cs - both are plain text you
  can read in Notepad.
- Unofficial fan fix, not affiliated with 4A Games or Deep Silver. Use at your
  own risk; keep the backup folder.
