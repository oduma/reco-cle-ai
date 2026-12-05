# build-concal-windows.ps1
# Builds ConCal as a self-contained Windows x64 deployment.
# .NET is NOT required on the target machine.
#
# Output goes to windows\dist\ConCal\ (or -OutputDir) - copy that folder anywhere on a
# Windows x64 machine and run ConCal.exe. Existing user files in the output folder
# (appsettings.Local.json, music_connections.db*) are preserved across re-runs.
#
# Usage:
#   .\windows\build-concal-windows.ps1                       # test + publish to windows\dist\ConCal
#   .\windows\build-concal-windows.ps1 -SkipTests            # publish only
#   .\windows\build-concal-windows.ps1 -OutputDir C:\ConCal  # custom destination
#
# Compatible with PowerShell 7+ and Windows PowerShell 5.1.

param(
    [switch]$SkipTests,
    [string]$OutputDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Fail([string]$Message) {
    [Console]::Error.WriteLine("ERROR: $Message")
    exit 1
}

$repoRoot      = Split-Path -Path $PSScriptRoot -Parent
$concalProject = Join-Path $repoRoot "src\ConCal\ConCal.csproj"
$testProject   = Join-Path $repoRoot "tests\ConCal.Tests\ConCal.Tests.csproj"

Write-Host "`n=== Step 1: Pre-flight checks ===" -ForegroundColor Cyan

if ($PSBoundParameters.ContainsKey('OutputDir')) {
    if ([string]::IsNullOrWhiteSpace($OutputDir)) {
        Fail "-OutputDir was supplied but is empty or whitespace. Pass a valid directory path or omit -OutputDir to use windows\dist\ConCal."
    }
    # Relative paths resolve against the caller's current location (not the script folder).
    $distOut = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
}
else {
    $distOut = Join-Path $PSScriptRoot "dist\ConCal"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Fail "'dotnet' was not found on PATH. Install the .NET 10 SDK (https://dotnet.microsoft.com/download) and re-run this script."
}

if (-not (Test-Path -LiteralPath $concalProject -PathType Leaf)) {
    Fail "ConCal project not found at '$concalProject'. Run this script from a complete repository checkout."
}

if (-not $SkipTests) {
    if (-not (Test-Path -LiteralPath $testProject -PathType Leaf)) {
        Fail "ConCal test project not found at '$testProject'. Restore the repository or re-run with -SkipTests."
    }
}

Write-Host "Repository root : $repoRoot"
Write-Host "Output folder   : $distOut"

if ($SkipTests) {
    Write-Host "`n=== Step 2: Tests skipped (-SkipTests) ===" -ForegroundColor Yellow
}
else {
    Write-Host "`n=== Step 2: Run ConCal tests (Release) ===" -ForegroundColor Cyan
    dotnet test "$testProject" --configuration Release
    if ($LASTEXITCODE -ne 0) { Fail "ConCal tests failed (exit code $LASTEXITCODE). Nothing was published." }
}

Write-Host "`n=== Step 3: Publish ConCal - self-contained, win-x64 ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Path $distOut -Force | Out-Null
dotnet publish "$concalProject" `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output "$distOut"
if ($LASTEXITCODE -ne 0) { Fail "ConCal publish failed (exit code $LASTEXITCODE)." }

Write-Host "`n=== Step 4: Verify published artifacts ===" -ForegroundColor Cyan
$missing = @()
foreach ($artifact in @("ConCal.exe", "appsettings.json")) {
    if (-not (Test-Path -LiteralPath (Join-Path $distOut $artifact) -PathType Leaf)) { $missing += $artifact }
}
$sqliteRoot   = Join-Path $distOut "e_sqlite3.dll"
$sqliteNative = Join-Path $distOut "runtimes\win-x64\native\e_sqlite3.dll"
if (-not ((Test-Path -LiteralPath $sqliteRoot -PathType Leaf) -or (Test-Path -LiteralPath $sqliteNative -PathType Leaf))) {
    $missing += "e_sqlite3.dll"
}
if ($missing.Count -gt 0) {
    Fail ("Publish output in '$distOut' is missing required artifact(s): " + ($missing -join ", "))
}
Write-Host "ConCal.exe, appsettings.json and e_sqlite3.dll present."

Write-Host "`n=== Done ===" -ForegroundColor Green
Write-Host "ConCal Windows build output: $distOut"
Write-Host "Next steps:"
Write-Host "  1. Copy the entire output folder (windows\dist\ConCal\) to the target Windows x64 machine."
Write-Host "  2. Optionally place an appsettings.Local.json next to ConCal.exe to override settings."
Write-Host "  3. Set the GEMINI_API_KEY environment variable."
Write-Host "  4. Run .\ConCal.exe (it takes no arguments)."
exit 0
