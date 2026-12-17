#!/bin/bash
# Compila o Assembly-CSharp atual FORA do Unity (Roslyn do editor), incluindo arquivos .cs novos que o .rsp antigo ainda não lista.
U="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; ED="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
R=$(ls -t "$U"/Library/Bee/artifacts/*/Assembly-CSharp.rsp | head -1 | tr -d "\r"); D="$(cd "$(dirname "$0")" && pwd -W)/tmp_csc"; mkdir -p "$D"
sed -e "s#^-out:.*#-out:\"$D/A.dll\"#" -e "s#^-refout:.*#-refout:\"$D/A.ref.dll\"#" "$R" > "$D/a.rsp"
echo >> "$D/a.rsp"
for f in "$@"; do grep -q "$f" "$D/a.rsp" || echo "\"$f\"" >> "$D/a.rsp"; done
cd "$U" && "$ED/NetCoreRuntime/dotnet.exe" "$ED/DotNetSdkRoslyn/csc.dll" -nologo "@$D/a.rsp" 2>&1 | grep -E "error CS|warning CS.*(ControleEspaco|CorteLinha|Jogo\.cs|Pipa\.cs|CarretelNaMao|Entrada|AjustesCorte)" | sort -u | head -30
echo "fim (exit ${PIPESTATUS[0]})"
