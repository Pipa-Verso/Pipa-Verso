#!/bin/bash
# t21: roda com a trava já pega. Confere editor, copia a cena para antes/, apaga os planos (t21_apagar_aplicar.cs), solta a trava.
cd "D:/Pipa Verse/Pipa-Verse/tools"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o '"result":"[^"]*"'
if [[ "$r" != *"play=False compilando=False"* ]]; then echo "editor ocupado - nao apliquei"; rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1; fi
cp "../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" agentes_12-11/t21_asfalto/antes/ReeloCity_antes_t21.unity && echo "copia da cena ok $(date +%T)"
bash rs.sh t21_apagar_aplicar.cs 280 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -3
date +%T
rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "trava solta $(date +%T)"
cat agentes_12-11/t21_asfalto/apagar_aplicar.txt
