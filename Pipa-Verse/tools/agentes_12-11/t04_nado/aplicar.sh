#!/bin/bash
# t04 FASE A: aplica (só fora do Play), compila e confere error CS. Uso: bash aplicar.sh  (com a trava do Unity já pega)
set -u
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; RES="$R/PipaVerse-Unity63/Assets/PipaVerse/Resources"
P="$R/tools/agentes_12-11/t04_nado"; TV="$R/tools/agentes_12-11/travas"
cd "$R/tools"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "PARADO: editor em Play/compilando"; exit 1; }
for f in Jogador.cs Mergulho.cs; do mkdir "$TV/$f" 2>/dev/null || { echo "PARADO: trava de $f com outro"; for g in Jogador.cs Mergulho.cs; do [[ -f "$TV/$g/t04" ]] && rm -f "$TV/$g/t04" && rmdir "$TV/$g"; done; exit 1; }; echo t04 > "$TV/$f/t04"; done
cp "$S/Jogador.cs" "$P/antes/Jogador.cs"; cp "$S/Mergulho.cs" "$P/antes/Mergulho.cs"
python "$P/patch_nado.py" "$S"; ok=$?
for f in Jogador.cs Mergulho.cs; do rm -f "$TV/$f/t04"; rmdir "$TV/$f"; done
[[ $ok == 0 ]] || { echo "PARADO: patch falhou (nada gravado)"; exit 1; }
cp "$P/AjustesNado.cs" "$S/AjustesNado.cs"; cp "$P/ajustes_nado.json" "$RES/ajustes_nado.json"
date +%s > "$P/aplicado_em.txt"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 30); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
tail -n +$n0 "$L" | grep "error CS" | sort -u | head -20; echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS')"
