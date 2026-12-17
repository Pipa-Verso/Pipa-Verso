#!/bin/bash
# 08/12/2026 lista de 5: aplica as trocas nas CÓPIAS (copia/) dos arquivos do Assets e compila o Assembly-CSharp com as cópias no
# lugar dos originais (nada é gravado no Assets). Uso: bash preparar.sh   (refaz as cópias do Assets atual + todas as trocas)
R="D:/Pipa Verse/Pipa-Verse"; L="$R/tools/pedidos_2026-12-08/lista5"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"
T="$R/tools/pedidos_2026-12-07/combate_pipa/ferramentas/trocar.py"
rm -rf "$L/copia"; mkdir -p "$L/copia"
while read -r arq troca; do [ -z "$arq" ] && continue; mkdir -p "$L/copia/$(dirname "$arq")"; [ -f "$L/copia/$arq" ] || { if [ -f "$L/antes/$arq" ]; then cp "$L/antes/$arq" "$L/copia/$arq"; else cp "$A/$arq" "$L/copia/$arq"; fi; }
  python -X utf8 "$T" "$L/copia/$arq" "$L/trocas/$troca" || { echo "TROCA FALHOU: $troca em $arq"; exit 1; }; done < "$L/mapa.txt"
U="$R/PipaVerse-Unity63"; ED="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"; D="$L/tmp_csc"; mkdir -p "$D"
RSP=$(ls -t "$U"/Library/Bee/artifacts/*/Assembly-CSharp.rsp | head -1 | tr -d "\r"); DW=$(cd "$D" && pwd -W); LW=$(cd "$L" && pwd -W)
sed -e "s#^-out:.*#-out:\"$DW/A.dll\"#" -e "s#^-refout:.*#-refout:\"$DW/A.ref.dll\"#" "$RSP" > "$D/a.rsp"
cut -d' ' -f1 "$L/mapa.txt" | sort -u | grep "\.cs$" | while read -r arq; do sed -i "s#\"Assets/PipaVerse/$arq\"#\"$LW/copia/$arq\"#" "$D/a.rsp"; grep -q "$LW/copia/$arq" "$D/a.rsp" || echo "AVISO: $arq não achado no rsp"; done
echo >> "$D/a.rsp"
for f in $(cd "$L/novos" && find . -name "*.cs" | sed "s#^./##"); do grep -v "\"Assets/PipaVerse/$f\"" "$D/a.rsp" > "$D/b.rsp"; mv "$D/b.rsp" "$D/a.rsp"; echo "\"$LW/novos/$f\"" >> "$D/a.rsp"; done
cd "$U" && "$ED/NetCoreRuntime/dotnet.exe" "$ED/DotNetSdkRoslyn/csc.dll" -nologo "@$D/a.rsp" 2>&1 | grep -E "error CS" | sort -u | head -30
echo "compilação fim (exit ${PIPESTATUS[0]})"
