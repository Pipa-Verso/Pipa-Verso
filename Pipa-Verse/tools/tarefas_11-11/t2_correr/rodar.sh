#!/bin/bash
# espera play=False, aplica, compila e confere error CS (desfaz se quebrar)
cd "D:/Pipa Verse/Pipa-Verse/tools"
T="tarefas_11-11/t2_correr"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
for i in $(seq 1 80); do
  r=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
  echo "$(date +%H:%M:%S) $r"
  if [[ "$r" == "play=False compilando=False" ]]; then
    n0=$(wc -l < "$LOG")
    r2=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*')
    [[ "$r2" == "play=False" ]] || { sleep 30; continue; }
    python "$T/aplicar.py" || exit 1
    bash rs.sh estado.cs 120 | grep -o '"result":"[^"]*'
    for k in $(seq 1 40); do
      e=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "  $e"
      [[ "$e" == "compilando=False" ]] && break; sleep 10
    done
    sleep 5
    erros=$(tail -n +$n0 "$LOG" | grep "error CS")
    if [[ -n "$erros" ]]; then echo "ERROS:"; echo "$erros" | sort -u | head -30
      if echo "$erros" | grep -q "DicaControle\|JogoDicaCorrer\|BalaoCartoon\|HudUI\|Jogo.cs"; then python "$T/desfazer.py"; bash rs.sh estado.cs 120 >/dev/null; echo "DESFEITO POR ERRO"; fi
    else echo "ZERO error CS"; fi
    exit 0
  fi
  sleep 30
done
echo "DESISTI: Play continuou ligado"
