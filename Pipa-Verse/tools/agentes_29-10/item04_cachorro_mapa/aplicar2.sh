#!/bin/bash
# item 4 (29/10/2026): aplica no Assets com trava + play=False; compila; 0 error CS ou desfaz na hora.
T="D:/Pipa Verse/Pipa-Verse/tools"
D="$T/agentes_29-10/item04_cachorro_mapa"
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
R="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T" || exit 1
solta() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; }
ok=0
for i in $(seq 1 2400); do
  if mkdir "$T/.trava_unity" 2>/dev/null; then
    echo "item04 (29/10) GpsMapa.cs 2a passada + Play" > "$T/.trava_unity/dono.txt"
    r=$(bash rs.sh so_play.cs 50)
    if [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]]; then ok=1; break; fi
    echo "em Play/compilando, solto e espero ($i)"; solta
    sleep 30
  else [ $((i % 20)) = 0 ] && echo "trava ocupada ($(cat "$T/.trava_unity/dono.txt" 2>/dev/null)), $i"; fi
  sleep 3
done
[ $ok = 1 ] || { echo "SEM TRAVA: nada gravado"; exit 1; }
mkdir -p "$D/antes_aplicar2/UI"; cp "$S/UI/GpsMapa.cs" "$D/antes_aplicar2/UI/"
python -I "$D/aplicar_trechos2.py" "$S" || { echo "ANCORA FALHOU: nada gravado"; solta; exit 1; }
n0=$(wc -l < "$LOG")
bash rs.sh estado.cs 120 | grep -o "play=[A-Za-z]* compilando=[A-Za-z]*"
for k in $(seq 1 30); do
  e=$(bash rs.sh so_play.cs 50); [[ "$e" == *"compilando=False"* ]] && break; sleep 4
done
echo "$e" | grep -o "play=[A-Za-z]* compilando=[A-Za-z]*"
erros=$(tail -n +"$n0" "$LOG" | grep "error CS" | sort -u)
if [ -n "$erros" ]; then
  echo "ERROS:"; echo "$erros"
  if echo "$erros" | grep -qE "GpsMapa|JogoCapitulo1|Jogo\.cs"; then
    echo "DESFAZENDO"; cp "$D/antes_aplicar2/UI/GpsMapa.cs" "$S/UI/"
    bash rs.sh estado.cs 120 | grep -o "play=[A-Za-z]* compilando=[A-Za-z]*"
    solta; echo "FIM (desfeito)"; exit 1
  fi
  solta; echo FIM; exit 1
else echo "0 error CS"; fi
echo "APLICADO; seguindo para o Play com a mesma trava"
JA_TRAVA=1 bash "$D/play_teste.sh"
