@echo off
rem Restores the original Metro Exodus EE files and removes the tint fix.
cd /d "%~dp0.."
if not exist "_tint_fix\backup\content.vfx.original" (echo Backup not found - nothing changed. & pause & exit /b 1)
copy /y "_tint_fix\backup\content.vfx.original" "content.vfx" >nul || (echo Restore failed. & pause & exit /b 1)
if exist "content_99.vfs0" del "content_99.vfs0"
echo Original files restored. The tint fix is removed.
pause
