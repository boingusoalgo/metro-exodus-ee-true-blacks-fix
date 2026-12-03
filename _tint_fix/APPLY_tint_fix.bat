@echo off
rem Re-applies the Metro Exodus EE true-blacks tint fix (safe to run any time).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0TintFix.ps1" apply
echo.
pause
