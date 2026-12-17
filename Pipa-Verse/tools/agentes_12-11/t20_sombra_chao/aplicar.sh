#!/bin/bash
# t20 FASE A: com a trava -> aplica malhas (sem Play), confere compilação, solta a trava, marca APLICADO no relatório
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/t20_sombra_chao
grep -q "^t20" .trava_unity/dono.txt || { echo "SEM TRAVA"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
if [[ "$r" == *"play=False compilando=False"* ]]; then
  cmp -s ../PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Caminhos.asset $D/antes/Caminhos.asset && echo "Caminhos.asset igual ao antes/ (ok)" || echo "ATENÇÃO: Caminhos.asset mudou desde a cópia"
  res=$(timeout 170 bash rs.sh t20s_aplicar.cs 150 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'); echo "$res"
  for i in $(seq 1 30); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done
  echo "erros CS recentes: $(tail -3000 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -c 'error CS')"
  md5sum ../PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Caminhos.asset ../PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes/Trilha_Alameda_2.001_zf.asset
  [[ "$res" == *"->0"* ]] && echo "- APLICADO $(date +%H:%M) (t20s_aplicar.cs): $res" >> $D/relatorio.md
else echo "editor em Play/compilando: não apliquei"; fi
rm .trava_unity/dono.txt && rmdir .trava_unity && echo "SOLTEI $(date +%T)"
