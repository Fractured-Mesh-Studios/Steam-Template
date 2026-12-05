<#
Runs the tests, makes the Windows build and, if a Steam user is given, uploads it.
Close the project in Unity before using it.

  .Deploydeploy.ps1
  .Deploydeploy.ps1 -SteamUser myuser -AppId 1234560 -DepotId 1234561

steamcmd asks for the password on screen; this script does not store it.
The uploaded build is not published: choose the branch in the Steamworks page.
#>
param(
    [string]$SteamUser,
    [string]$AppId,
    [string]$DepotId,
    [string]$SteamCmd = "steamcmd",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$project = Split-Path $PSScriptRoot -Parent
$builds = Join-Path $project "Builds"
$version = (Get-Content "$project\ProjectSettings\ProjectVersion.txt" -TotalCount 1).Split(" ")[1]
$unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe"

if (-not (Test-Path $unity)) { throw "Unity $version was not found at $unity" }
if ($SteamUser -and -not ($AppId -and $DepotId)) { throw "Uploading needs -AppId and -DepotId" }
New-Item -ItemType Directory -Force $builds | Out-Null

function Invoke-Unity([string]$step, [string]$arguments) {
    Write-Host "$step..."
    $log = "$builds\$step.log"
    $process = Start-Process $unity "-batchmode -projectPath `"$project`" -logFile `"$log`" $arguments" -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "$step failed, see $log" }
}

if (-not $SkipTests) {
    Invoke-Unity "Tests" "-runTests -testPlatform EditMode -testResults `"$builds\TestResults.xml`""
}

$output = "$builds\Windows"
if (Test-Path $output) { Remove-Item -Recurse -Force $output }
Invoke-Unity "Build" "-quit -executeMethod MultiplayerMenu.BuildRelease"
Write-Host "Build ready: $output"

if ($SteamUser) {
    $vdf = "$builds\app_build.vdf"
    @"
"AppBuild"
{
    "AppID" "$AppId"
    "Desc" "$(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    "ContentRoot" "$output"
    "BuildOutput" "$builds\SteamOutput"
    "Depots"
    {
        "$DepotId"
        {
            "FileMapping" { "LocalPath" "*" "DepotPath" "." "Recursive" "1" }
            "FileExclusion" "*DoNotShip*"
            "FileExclusion" "steam_appid.txt"
        }
    }
}
"@ | Out-File $vdf -Encoding ascii
    & $SteamCmd +login $SteamUser +run_app_build $vdf +quit
    if ($LASTEXITCODE -ne 0) { throw "Steam upload failed" }
}
