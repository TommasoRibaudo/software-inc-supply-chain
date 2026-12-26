# Compiles the code mod outside the game, with the language version the game allows (C# 3). Finds mistakes without a launch.
# Usage: bash tools/check-code-mod.sh [output.dll]
M="${SWINC:-F:/SteamLibrary/steamapps/common/Software Inc}/Software Inc_Data/Managed"
cd "$(dirname "$0")/../code-mod/Supply Chain Contracts"
R=(); for d in mscorlib System System.Core netstandard UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.TextRenderingModule Assembly-CSharp Assembly-CSharp-firstpass; do [ -f "$M/$d.dll" ] && R+=("-r:$M/$d.dll"); done
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe; T="$(cygpath -w "${TMPDIR:-/tmp}")"
"$CSC" -nologo -noconfig -nostdlib -langversion:3 -target:library "${R[@]}" "-out:${1:-$T\\sc-check.dll}" *.cs || exit 1
# Once more after the game's own rewriting, which trips over some correct code
W="${TMPDIR:-/tmp}/sc-rewritten"; mkdir -p "$W"; rm -f "$W"/*.cs
"$CSC" -nologo "-out:$T\\sc-rewrite.exe" "$(cygpath -w "$PWD/../../tools/rewrite-like-game.cs")" && "${TMPDIR:-/tmp}/sc-rewrite.exe" "$M" "$(cygpath -w "$W")" *.cs || exit 1
cd "$W" && "$CSC" -nologo -noconfig -nostdlib -langversion:3 -target:library "${R[@]}" "-out:$T\\sc-rewritten.dll" *.cs && echo OK
