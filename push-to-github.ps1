# Think Fuel: send this project to your private GitHub repository (same approach as Static Frontier's).
# Double-click PUSH-TO-GITHUB.cmd, or run from PowerShell in C:\dev\ThinkFuel:
#   powershell -ExecutionPolicy Bypass -File .\push-to-github.ps1
# First create an EMPTY private repository on github.com named ThinkFuel (no README, no .gitignore, no license).
# Safe to run again later to push new changes.
$ErrorActionPreference = 'Continue'
Set-Location $PSScriptRoot
function Fail($m) { Write-Host $m -ForegroundColor Red; Read-Host 'Press Enter to close'; exit 1 }

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Fail 'git is not installed on this PC.' }

# Use the upload-to-TestFlight workflow (the one Static Frontier uses) instead of the earlier all-in-GitHub build.
New-Item -ItemType Directory -Force '.github\workflows' | Out-Null
Copy-Item 'setup\upload-to-testflight.yml' '.github\workflows\upload-to-testflight.yml' -Force
if (Test-Path '.github\workflows\testflight.yml') { Remove-Item '.github\workflows\testflight.yml' -Force }

if (-not (Test-Path '.git')) { git init | Out-Null; Write-Host 'Started a new git repository here.' }
git branch -M main 2>$null

# Never send the server key (it's in .gitignore; this double-checks).
if (git ls-files 'Assets/Resources/server_key.txt') { git rm --cached 'Assets/Resources/server_key.txt' | Out-Null }

git add -A
if (git ls-files --cached 'Assets/Resources/server_key.txt') { Fail 'The server key was about to be committed. Stopped; nothing was pushed.' }
$dirty = git status --porcelain
if ($dirty) {
  $msg = Read-Host "Commit message (Enter for 'Think Fuel update')"
  if ([string]::IsNullOrWhiteSpace($msg)) { $msg = 'Think Fuel update' }
  git commit -m $msg | Out-Null
  if ($LASTEXITCODE -ne 0) { Fail 'The commit failed. If git asks who you are, run the two "git config --global" lines it shows, then try again.' }
}

$remotes = git remote
if (-not ($remotes -contains 'origin')) {
  $user = Read-Host 'Your GitHub username (or organization)'
  if ([string]::IsNullOrWhiteSpace($user)) { Fail 'No username given; nothing pushed.' }
  git remote add origin "https://github.com/$user/ThinkFuel.git"
}
$url = git remote get-url origin
Write-Host "Pushing to $url ... a GitHub sign-in window may open the first time." -ForegroundColor Cyan
git push -u origin main
if ($LASTEXITCODE -ne 0) { Fail 'The push failed. Copy the red text above into the chat.' }
Write-Host 'Done. Opening the repository page.' -ForegroundColor Green
Start-Process ($url -replace '\.git$','')
Read-Host 'Press Enter to close'
