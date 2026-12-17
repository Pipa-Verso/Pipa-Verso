#!/bin/bash
# t04: desfaz (só se o meu código quebrou a compilação). 12/11 Fase B: inverte SÓ os trechos do t04 no arquivo atual do disco
# (reverter_antes.py), preservando o que outros agentes mudaram depois; apaga os arquivos novos. Só fora do Play, com a trava.
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; P="$R/tools/agentes_12-11/t04_nado"
cd "$R/tools"; r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "PARADO: editor em Play"; exit 1; }
python "$P/reverter_antes.py" "$S" "$S" || { echo "PARADO: trechos não bateram (nada gravado)"; exit 1; }
rm -f "$S/AjustesNado.cs" "$S/AjustesNado.cs.meta" "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/ajustes_nado.json" "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/ajustes_nado.json.meta"
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
