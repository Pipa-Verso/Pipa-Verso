#!/bin/bash
# QQ 07/11: espera a b8 terminar e faz as medições (PC fraco; mínimo com censo; mínimo -hdr-on; mínimo -grd-on), save guardado e conferido.
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming"; LOG="$R/tools/web/unity_Windows.log"
until grep -q -E "Build Windows:|resultado Failed|Aborting batchmode" "$LOG" 2>/dev/null; do sleep 30; done
grep -E "Build Windows:|resultado" "$LOG" | tail -2
grep -q "resultado Succeeded" "$LOG" || { echo "BUILD FALHOU"; exit 1; }
cp "$R/tools/web/relatorio_setores_cenas.txt" "$Q/medicoes/relatorio_setores_cenas_build8.txt"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p "$Q/save_antes8"; cp -p "$S/jogador.json" "$S/jogador.json.bak" "$Q/save_antes8/"
O="$Q/medicoes/b8"
bash "$Q/medir_b.sh" fraco "$O" -pc-fraco
bash "$Q/medir_b.sh" minimo "$O" -pc-fraco -vram 512 -ram 4096 -censo-video 40
bash "$Q/medir_b.sh" minimo_hdr "$O" -pc-fraco -vram 512 -ram 4096 -hdr-on
bash "$Q/medir_b.sh" minimo_grd "$O" -pc-fraco -vram 512 -ram 4096 -grd-on
cmp "$S/jogador.json" "$Q/save_antes8/jogador.json" && echo "save igual"; cmp "$S/jogador.json.bak" "$Q/save_antes8/jogador.json.bak" && echo "bak igual"
echo "medições terminadas"
