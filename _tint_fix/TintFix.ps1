param([string]$Mode = "apply")
$ErrorActionPreference = "Stop"
$tool = $PSScriptRoot
$game = Split-Path -Parent $tool
Start-Transcript -Path (Join-Path $tool "tintfix_log.txt") -Force | Out-Null
try {
  if (Get-Process -Name MetroExodus -ErrorAction SilentlyContinue) { throw "Metro Exodus is running. Close the game first." }
  if (-not (Test-Path (Join-Path $game "content.vfx"))) { throw "content.vfx not found next to the _tint_fix folder." }
  Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $tool "TintFix.cs"))) -Language CSharp
  [void][TintFix]::Run($game, $tool, $Mode)
  Write-Host ""
  Write-Host "Done." -ForegroundColor Green
} catch {
  Write-Host ""
  Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
  Write-Host "No game files were changed unless a step above says otherwise."
} finally { Stop-Transcript | Out-Null }
