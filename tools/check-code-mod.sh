# Compiles the code mod outside the game, with the language version the game allows (C# 3). Finds mistakes without a launch.
# Usage: bash tools/check-code-mod.sh [output.dll [mod folder]]
# For another version of the game: SWINC="<game folder>" bash tools/check-code-mod.sh
M="${SWINC:-F:/SteamLibrary/steamapps/common/Software Inc}/Software Inc_Data/Managed"
TOOLS="$(cd "$(dirname "$0")" && pwd)"
cd "${2:-$TOOLS/../code-mod/Supply Chain Contracts}" || exit 1
R=(); for d in mscorlib System System.Core netstandard UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.TextRenderingModule Assembly-CSharp Assembly-CSharp-firstpass; do [ -f "$M/$d.dll" ] && R+=("-r:$M/$d.dll"); done
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe; W="$(mktemp -d)"; T="$(cygpath -w "$W")"; trap 'rm -rf "$W"' EXIT; mkdir "$W/out"
# The game defines symbols for its own version, such as SWINCBETA1, in every file it compiles
"$CSC" -nologo "-out:$T\\rewrite.exe" "$(cygpath -w "$TOOLS/rewrite-like-game.cs")" || exit 1
D="$("$W/rewrite.exe" "$M" | tr -d '\r')"; [ -n "$D" ] || { echo "No version symbols found in $M"; exit 1; }
"$CSC" -nologo -noconfig -nostdlib -langversion:3 -target:library "-define:$D" "${R[@]}" "-out:${1:-$T\\check.dll}" *.cs || exit 1
# Once more after the game's own rewriting, which adds the symbols itself and trips over some correct code
"$W/rewrite.exe" "$M" "$T\\out" *.cs || exit 1
cd "$W/out" && "$CSC" -nologo -noconfig -nostdlib -langversion:3 -target:library "${R[@]}" "-out:$T\\rewritten.dll" *.cs && echo "OK $D"
