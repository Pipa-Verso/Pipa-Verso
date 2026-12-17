#!/bin/bash
# 11/11/2026 (agente 1B-pipas-remover): instala os .cs da cópia (unity/Scripts) em Assets com a trava e play=False.
# Aborta se algum original mudou desde a cópia "antes" (outra sessão mexeu: fazer merge primeiro).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 9
B=pipas_3varetas/1B; S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
mkdir .trava_unity 2>/dev/null || { echo "TRAVA OCUPADA: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 2; }
echo "1B-pipas-remover $(date '+%F %T')" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "EM PLAY/COMPILANDO: $r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; soltar; exit 1; }
for f in $(cd $B/unity/Scripts && find . -name "*.cs"); do
  cmp -s "$B/antes/$f" "$S/$f" || { echo "MUDOU $f (merge antes)"; soltar; exit 3; }
done
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(grep -c "error CS" "$L")
for f in $(cd $B/unity/Scripts && find . -name "*.cs"); do cp "$B/unity/Scripts/$f" "$S/$f"; done
RC=../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/catalogo.json
cmp -s "$B/antes/Resources/PipasModelos/catalogo.json" "$RC" && cp "$B/unity/Resources/PipasModelos/catalogo.json" "$RC" || echo "catalogo.json MUDOU fora: não copiado"
echo "copiados"
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 120); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
n=$(grep -c "error CS" "$L"); echo "error CS novos no Editor.log: $((n-n0)) (antes $n0)"
[ $n -gt $n0 ] && grep "error CS" "$L" | tail -8
soltar
