#!/usr/bin/env bash
# Headless check of the training ground's screen layout (Assets/Scripts/UI/TrainingLayout.cs).
# Needs python3 with fontTools on the host (pip install fonttools) and docker (the GameCI Unity image, as
# tools/compile_check.sh). Usage: tools/ui_audit/run.sh [aspects, default 16:9,20:9,4:3]
set -euo pipefail
IMAGE="${UNITY_IMAGE:-mirror.gcr.io/unityci/editor:ubuntu-6000.6.8f1-base-3}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$(mktemp -d)"
"${PYTHON:-python3}" "$ROOT/tools/ui_audit/extract.py" "$ROOT" "$OUT"
docker run --rm -v "$ROOT":/proj:ro -v "$OUT":/out -w /out "$IMAGE" bash -c '
set -e
D=/opt/unity/Editor/Data; DN=$D/DotNetSdk
CSC="$DN/dotnet $(find $DN/sdk -path "*Roslyn/bincore/csc.dll" | head -1)"
REF=$(ls -d $DN/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0 | head -1)
R=""; for f in $REF/*.dll; do R="$R -r:$f"; done
$CSC -nologo -target:exe -langversion:9 -nowarn:1701,1702 -out:audit.dll $R -r:$D/Managed/UnityEngine/UnityEngine.CoreModule.dll \
  /proj/Assets/Scripts/UI/TrainingLayout.cs /proj/tools/ui_audit/Audit.cs
cp $D/Managed/UnityEngine/UnityEngine.CoreModule.dll .
V=$(ls $DN/shared/Microsoft.NETCore.App | head -1)
echo "{\"runtimeOptions\":{\"tfm\":\"net8.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > audit.runtimeconfig.json
$DN/dotnet audit.dll inputs.json '"${1:-16:9,20:9,4:3}"'
'
