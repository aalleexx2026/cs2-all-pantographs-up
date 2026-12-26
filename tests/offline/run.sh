#!/usr/bin/env bash
# Runs the mod together with the game's own train code, without the game. Needs the .NET 8 SDK.
#   bash tests/offline/run.sh "/path/to/Cities Skylines II/Cities2_Data/Managed"
# The game's files are only read: everything is changed and run on copies in tests/offline/run, which must never be committed.
set -euo pipefail
managed="${1:-${CSII_MANAGEDPATH:-}}"
[ -f "$managed/Game.dll" ] || { echo "Give the game's Cities2_Data/Managed folder as the first argument." >&2; exit 2; }
cd "$(dirname "$0")"
run="$PWD/run"

for project in stubs patcher runner test; do
	dotnet build "$project" -c Release -v q -nologo -clp:ErrorsOnly -p:ManagedPath="$managed"
done

rm -rf "$run"
mkdir "$run"
for file in "$managed"/*.dll; do
	case "$(basename "$file")" in System*|mscorlib*|netstandard*|Microsoft*|Mono*) ;; *) cp "$file" "$run/" ;; esac
done
cp stubs/bin/Release/netstandard2.1/EngineStubs.dll test/bin/Release/PantographTest.dll "$run/"
dotnet patcher/bin/Release/net8.0/Patcher.dll "$run" UnityEngine.CoreModule.dll \
	'Game.dll!Game.Simulation.TransportTrainAISystem,Game.Prefabs.PrefabSystem,Game.Prefabs.VehicleInitializeSystem'
dotnet runner/bin/Release/net8.0/Runner.dll "$run"
