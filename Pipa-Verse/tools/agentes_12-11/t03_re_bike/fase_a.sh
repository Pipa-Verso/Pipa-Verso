#!/bin/bash
# t03 FASE A: aplica as 2 edições (Pedalar.cs, AjustesBike.cs) com o editor fora do Play, compila, confere erros, solta a trava.
cd "D:/Pipa Verse/Pipa-Verse/tools"
T=agentes_12-11/travas; R=agentes_12-11/t03_re_bike/relatorio.md; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
soltar() { grep -q "^t03" .trava_unity/dono.txt 2>/dev/null && { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "trava solta $(date +%H:%M:%S)"; }; }
grep -q "^t03" .trava_unity/dono.txt || { echo "SEM TRAVA"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "EDITOR EM PLAY/COMPILANDO/SEM RESPOSTA — não apliquei"; soltar; exit 1; }
for f in Pedalar.cs AjustesBike.cs; do for i in $(seq 1 40); do mkdir $T/$f 2>/dev/null && break; sleep 3; done; done
L=$(wc -l < "$LOG")
python agentes_12-11/t03_re_bike/aplicar.py; ok=$?
rmdir $T/Pedalar.cs $T/AjustesBike.cs
[ $ok -eq 0 ] || { echo "APLICAR FALHOU"; soltar; exit 1; }
compilar() { for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 60); c=$(echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$c"; [[ "$c" == *"compilando=False"* ]] && [ $i -gt 1 ] && break; sleep 4; done; }
compilar
E=$(tail -n +$L "$LOG" | grep "error CS" | sort -u)
echo "--- erros novos no Editor.log:"; echo "$E" | head -20; echo "--- fim"
if echo "$E" | grep -q "Pedalar.cs\|AjustesBike.cs"; then
  echo "ERRO MEU — desfazendo"; for f in Pedalar.cs AjustesBike.cs; do mkdir $T/$f 2>/dev/null; done
  python agentes_12-11/t03_re_bike/aplicar.py --desfazer; rmdir $T/Pedalar.cs $T/AjustesBike.cs; compilar
  printf "\nDESFEITO %s (erro de compilação meu)\n" "$(date +%H:%M)" >> $R
else
  printf "\n**APLICADO %s** (Pedalar.cs + Bike/AjustesBike.cs; compilou; erros CS novos de outros: %s)\n" "$(date +%H:%M)" "$(echo "$E" | grep -c 'error CS')" >> $R
fi
git -C "D:/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
soltar
