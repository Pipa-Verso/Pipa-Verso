#!/bin/bash
# t08 FASE A (método novo): na vez da fila, só aplica a edição mínima no PesNoChaoNpc.cs, compila (0 error CS) e solta. Sem Play.
cd "/d/Pipa Verse/Pipa-Verse/tools"; T="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t08_npcs_voando"
ARQ="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
FILA="agentes_12-11/fila_trava.txt"; grep -qx t08 "$FILA" || echo t08 >> "$FILA"
echo "esperando a vez $(date +%H:%M:%S)"
while true; do
  if [ "$(head -1 "$FILA" | tr -d '\r ')" = "t08" ] && mkdir .trava_unity 2>/dev/null; then
    sed -i '1d' "$FILA"; echo "t08 npcs voando: FASE A aplicar PesNoChaoNpc.cs ($(date +%H:%M), <=5 min)" > .trava_unity/dono.txt; break; fi
  sleep 5; done
for j in $(seq 1 30); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && break; sleep 5; done
echo "PEGUEI $(date +%H:%M:%S) $x"
if [[ "$x" == *"play=False compilando=False"* ]]; then
  mkdir -p agentes_12-11/travas; until mkdir agentes_12-11/travas/PesNoChaoNpc.cs 2>/dev/null; do sleep 5; done
  cp "$ARQ" "$T/antes/PesNoChaoNpc_na_hora.cs"
  n0=$(wc -l < "$LOG")
  r=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); if [[ "$r" == *"play=False"* ]]; then python "$T/patch_pes.py"; fi
  timeout 200 bash rs.sh refresh.cs 180 2>&1 | grep -o '"result":"[^"]*"'
  for j in $(seq 1 40); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"compilando=False"* ]] && break; sleep 5; done; echo "$x"
  erros=$(tail -n +$n0 "$LOG" | grep 'error CS' | sort -u)
  echo "error CS novos: $(echo -n "$erros" | grep -c 'error CS')"; echo "$erros" | head -5
  if echo "$erros" | grep -q 'PesNoChaoNpc'; then
    cp "$T/antes/PesNoChaoNpc_na_hora.cs" "$ARQ"; echo "DESFEITO (erro no PesNoChaoNpc)"; timeout 200 bash rs.sh refresh.cs 180 2>&1 | grep -o '"result":"[^"]*"'
  else
    echo "" >> "$T/relatorio.md"; echo "APLICADO $(date +%H:%M) (fase_a.sh; error CS novos: $(echo -n "$erros" | grep -c 'error CS'))" >> "$T/relatorio.md"
  fi
  rmdir agentes_12-11/travas/PesNoChaoNpc.cs
fi
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S)
git -C "/d/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
echo FIM_FASE_A
