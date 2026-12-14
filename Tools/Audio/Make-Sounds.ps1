# Rebuilds every Think Fuel sound effect from code (OrbitNorth sound standard).
# Usage (from the repo root):  powershell -ExecutionPolicy Bypass -File Tools\Audio\Make-Sounds.ps1 [-Out <folder>]
# Writes WAV files (44.1 kHz, 16-bit, mono) into Assets\Resources\Audio\Sfx. Then rebuild the sound board:
#   powershell -ExecutionPolicy Bypass -File C:\Server\shared\audio\soundboard\Make-SoundBoard.ps1 -List Tools\Audio\sounds.json -Audio Assets\Resources\Audio -Out <board folder>
param([string]$Out = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Resolve-Path (Join-Path $here "..\..")
if ($Out -eq "") { $Out = Join-Path $repo "Assets\Resources\Audio" }
Add-Type -TypeDefinition (Get-Content -Raw (Join-Path $here "Sfx.cs")) -Language CSharp
$sw = [Diagnostics.Stopwatch]::StartNew()
$made = [ThinkFuelAudio.Sfx]::BuildAll((Join-Path $Out "Sfx"))
"SFX: $($made.Count) files in $([int]$sw.Elapsed.TotalSeconds)s"
