#!/bin/bash
# t32 rodada2 — APLICAR (coordenador, com a .trava_unity, FORA do Play): edição mínima de 2 linhas no CeuNublado.shader
# (disco do sol/lua some aos poucos). Relê o arquivo de Assets na hora; falha sem gravar se o trecho não bater.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Shaders/CeuNublado.shader"; R=agentes_12-11/t32_sol_lua/rodada2
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play ($r)"; exit 1; }
mkdir agentes_12-11/travas/CeuNublado.shader 2>/dev/null || { echo "ABORTADO: trava do arquivo ocupada (agentes_12-11/travas/CeuNublado.shader)"; exit 1; }
cp "$A" "$R/antes_CeuNublado_$(date +%H%M).shader"
python "$R/patch_ceu.py" "$A"; st=$?
rmdir agentes_12-11/travas/CeuNublado.shader
[ $st -eq 0 ] || exit 1
bash rs.sh refresh.cs 60 2>/dev/null || true
for k in $(seq 1 30); do s=$(bash rs.sh estado.cs 50); [[ "$s" == *"compilando=False"* ]] && break; sleep 4; done; echo "$s"
grep -n "CeuNublado" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -i "error" | tail -5
echo "desfazer: cp \"$R/antes_CeuNublado_*.shader\" \"$A\""
