#!/bin/sh
# Compila y ejecuta MapConsole SIN SDK de .NET: usa el compilador de C# que trae Unity (Roslyn) y el runtime
# de .NET instalado (C:\Program Files\dotnet). Si tienes el SDK, basta con «dotnet run -- <opciones>».
#
#   sh Tools/MapConsole/build.sh                      → compila
#   sh Tools/MapConsole/build.sh --semilla 42         → compila y ejecuta con esas opciones
#
# Variables opcionales: UNITY_EDITOR_DATA (carpeta Editor/Data de Unity), DOTNET_ROOT.
set -e
HERE=$(cd "$(dirname "$0")" && pwd)
ROOT=$(cd "$HERE/../.." && pwd)
DOTNET_ROOT=${DOTNET_ROOT:-"/c/Program Files/dotnet"}
UNITY_EDITOR_DATA=${UNITY_EDITOR_DATA:-$(ls -d "/c/Program Files/Unity/Hub/Editor/"*/Editor/Data 2>/dev/null | sort | tail -1)}
RT=$(ls -d "$DOTNET_ROOT/shared/Microsoft.NETCore.App/"* | sort -V | tail -1)
CSC="$UNITY_EDITOR_DATA/DotNetSdkRoslyn/csc.dll"
CSC_HOST="$UNITY_EDITOR_DATA/NetCoreRuntime/dotnet.exe"
[ -f "$CSC" ] || { echo "No encuentro csc.dll de Unity en $UNITY_EDITOR_DATA (define UNITY_EDITOR_DATA)"; exit 1; }
OUT="$HERE/bin/csc"
mkdir -p "$OUT"
w() { cygpath -w "$1"; }

RSP="$OUT/build.rsp"
{
  echo "-nologo -noconfig -nostdlib -langversion:9.0 -nullable:disable -nowarn:CS8632,CS0168,CS0219"
  echo "-out:\"$(w "$OUT/MapConsole.dll")\""
  for f in "$RT"/*.dll; do
    case "$(basename "$f")" in
      *Native*) ;;  # nativas: no son ensamblados .NET
      Microsoft.*|System.*|netstandard.dll|mscorlib.dll) echo "-r:\"$(w "$f")\"" ;;
    esac
  done
  for f in "$HERE"/*.cs "$ROOT"/Assets/_Balatruc/Code/Core/Map/*.cs "$ROOT"/Assets/_Balatruc/Code/Core/Common/SeededRng.cs; do
    echo "\"$(w "$f")\""
  done
} > "$RSP"
rm -f "$OUT/MapConsole.dll"  # si la compilación falla, que no se ejecute el binario anterior
"$CSC_HOST" "$(w "$CSC")" "@$(w "$RSP")" | grep -v "warning" || true
[ -f "$OUT/MapConsole.dll" ] || { echo "La compilación ha fallado."; exit 1; }

VERSION=$(basename "$RT")
cat > "$OUT/MapConsole.runtimeconfig.json" <<J
{ "runtimeOptions": { "tfm": "net${VERSION%%.*}.0", "framework": { "name": "Microsoft.NETCore.App", "version": "$VERSION" } } }
J

if [ $# -gt 0 ]; then "$DOTNET_ROOT/dotnet.exe" "$OUT/MapConsole.dll" "$@"; else echo "Compilado: $OUT/MapConsole.dll"; fi
