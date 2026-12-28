#!/bin/bash
# Use a disposable copy of the Mono player and a private, muted profile.
set -eu
cd "$(dirname "$0")/../.."
root=$PWD
tmp=$(mktemp -d "${TMPDIR:-/tmp/opencode}/city-buildings-boundaries-fix.XXXXXXXX")
trap 'rm -rf -- "$tmp"' EXIT
plugins=$tmp/BepInEx/plugins
mkdir -p "$plugins" "$tmp/BepInEx/config"
cp -a --reflink=auto BalloonPumpSimulator.x86_64 UnityPlayer.so libdecor*.so* \
    BalloonPumpSimulator_Data libdoorstop.so "Play Modded.sh" "$tmp/"
cp -a BepInEx/core "$tmp/BepInEx/"
cp BepInEx/config/BepInEx.cfg "$tmp/BepInEx/config/"
if [[ ${1:-} == --installed || ${1:-} == --combined ]]; then
    cp BepInEx/plugins/*.dll "$plugins/"
    cp BepInEx/config/local.*.cfg "$tmp/BepInEx/config/"
    cp -a --reflink=auto CustomCharacters "$tmp/"
fi
if [[ ${1:-} != --installed ]]; then
    CityBuildingsBoundariesFix/build.sh "$plugins"
fi
refs=(-r:BepInEx/core/BepInEx.dll -r:BepInEx/core/0Harmony.dll)
for dll in mscorlib System System.Core netstandard Assembly-CSharp UnityEngine \
           UnityEngine.CoreModule UnityEngine.PhysicsModule; do
    refs+=("-r:BalloonPumpSimulator_Data/Managed/$dll.dll")
done
mcs -noconfig -nostdlib -langversion:7.2 -target:library "${refs[@]}" \
    -out:"$plugins/CheckCityBuildingsBoundariesFix.dll" CityBuildingsBoundariesFix/tests/CheckCityBuildingsBoundariesFix.cs
cd "$tmp"
ulimit -c 0
if ! timeout 120 bash "$root/CharacterTools/tests/quiet-game.sh" "./Play Modded.sh" -batchmode \
    -noaudio -screen-fullscreen 0 -screen-width 800 -screen-height 600 -logFile "$tmp/player.log" \
    >console.log 2>&1 || ! grep -q '^PASS' result.txt ||
    [[ $(grep -Fc 'Loading [City Buildings Boundaries Fix ' BepInEx/LogOutput.log) != 1 ]] ||
    grep -qE '^(\[Error|.*Exception:)' BepInEx/LogOutput.log; then
    tail -n 20 player.log BepInEx/LogOutput.log result.txt
    exit 1
fi
grep -E 'City Buildings Boundaries Fix|Carousel:' BepInEx/LogOutput.log
cat result.txt
