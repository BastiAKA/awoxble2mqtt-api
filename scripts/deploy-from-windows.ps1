# Build the AwoxController API (and optionally the MQTT bridge) on THIS Windows box and deploy the
# portable framework-dependent DLLs to the Pi — nothing is compiled on the Pi (a Pi-side Release build
# alongside Home Assistant exhausts its RAM). .NET assemblies are architecture-independent IL, so the
# linux net10.0 output runs as-is on the Pi's existing runtime.
#
# The Pi runs the net10.0 (LTS) track — the systemd units point at bin/Release/net10.0. The net11.0
# release is built by scripts/build-release.ps1; deploying it needs the .NET 11 runtime on the Pi and
# the unit paths switched to net11.0.
#
#   .\scripts\deploy-from-windows.ps1            # API only
#   .\scripts\deploy-from-windows.ps1 -Bridge    # API + MQTT bridge
#
# Restart is a kill -9 of the service's main process → its systemd on-failure autostart loads the new
# binary (a clean SIGTERM would exit 0 and NOT restart — see the pi-deploy notes).

param(
    [switch]$Bridge,
    [string]$PiHost = "basti@192.168.1.54",
    [string]$Key = "$HOME/.ssh/awox_pi"
)
$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent

function Deploy($proj, $tfmArgs, $remoteDir, $unit) {
    $out = "$repo/publish/$unit"
    Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
    & dotnet publish "$repo/src/$proj" -c Release @tfmArgs -o $out --nologo
    if ($LASTEXITCODE) { throw "publish $proj failed" }
    & scp -i $Key -r "$out/*" "${PiHost}:~/NetAwoxLightApi/src/$($proj -replace '/.*','')/bin/Release/net10.0/"
    if ($LASTEXITCODE) { throw "scp $unit failed" }
    & ssh -i $Key $PiHost "kill -9 `$(systemctl show -p MainPID --value $unit)"
    Write-Host "$unit deployed + restarted."
}

Deploy "AwoxController.Api/AwoxController.Api.csproj" @("-f","net10.0") "AwoxController.Api" "awox-api"
if ($Bridge) {
    Deploy "AwoxController.MqttBridge/AwoxController.MqttBridge.csproj" @("-f","net10.0") "AwoxController.MqttBridge" "awox-mqtt-bridge"
}
