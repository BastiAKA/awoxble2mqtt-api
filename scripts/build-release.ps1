# Builds the release packages for BOTH tracks (see Directory.Build.props):
#
#   net10.0  LTS — production track, runs on the Pi until .NET 10 end of support (November 2028)
#   net11.0  STS — the same code on the current runtime
#
# For each track it runs the tests, publishes the API and the MQTT bridge as portable,
# framework-dependent builds (architecture-independent IL — runs on the Pi's arm64 runtime as well as
# on x64 Linux/Windows) and zips them:
#
#   publish/release/<tfm>/api, publish/release/<tfm>/bridge
#   publish/release/awoxble2mqtt-api-<version>-<tfm>.zip
#
#   .\scripts\build-release.ps1                          # both tracks, version = short commit hash
#   .\scripts\build-release.ps1 -Version 1.4.0
#   .\scripts\build-release.ps1 -Frameworks net10.0      # one track only
#
# Local secrets (appsettings.Development.json, *.Local.json) are stripped from the output, and the
# script fails if any of them is still found — the zips are meant to be shareable.

param(
    [string[]]$Frameworks = @("net10.0", "net11.0"),
    [string]$Version,
    [switch]$SkipTests
)
$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent
$root = "$repo/publish/release"

if (-not $Version) {
    $Version = (git -C $repo rev-parse --short HEAD).Trim()
    if (git -C $repo status --porcelain) { $Version += "-dirty" }
}

$apps = [ordered]@{
    api    = "src/AwoxController.Api/AwoxController.Api.csproj"
    bridge = "src/AwoxController.MqttBridge/AwoxController.MqttBridge.csproj"
}
$secretPatterns = @("appsettings.Development.json", "appsettings.*.Local.json")

foreach ($tfm in $Frameworks) {
    Write-Host "=== $tfm ===" -ForegroundColor Cyan

    if (-not $SkipTests) {
        & dotnet test "$repo/tests/AwoxController.Ble.Tests" -c Release -f $tfm --nologo
        if ($LASTEXITCODE) { throw "tests failed for $tfm" }
    }

    $tfmDir = "$root/$tfm"
    Remove-Item $tfmDir -Recurse -Force -ErrorAction SilentlyContinue

    foreach ($name in $apps.Keys) {
        $out = "$tfmDir/$name"
        & dotnet publish "$repo/$($apps[$name])" -c Release -f $tfm -o $out -p:UseAppHost=false --nologo
        if ($LASTEXITCODE) { throw "publish $name ($tfm) failed" }

        foreach ($p in $secretPatterns) { Get-ChildItem $out -Filter $p -Recurse | Remove-Item -Force }
        $left = foreach ($p in $secretPatterns) { Get-ChildItem $out -Filter $p -Recurse }
        if ($left) { throw "secret config still in $out : $($left.Name -join ', ')" }
    }

    $zip = "$root/awoxble2mqtt-api-$Version-$tfm.zip"
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
    Compress-Archive -Path "$tfmDir/*" -DestinationPath $zip
    Write-Host "-> $zip" -ForegroundColor Green
}
