#!/bin/bash
# t33: espera ser a 1ª linha da fila + trava livre; FASE A: aplica (t33_aplicar.py, edição pontual), compila, confere error CS, solta. Sem Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
Q=agentes_12-11/fila_trava.txt; T=agentes_12-11/t33_duracao_dia; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; R=$T/vez.log
until [ "$(head -1 $Q | tr -d '\r ')" = "t33" ] && mkdir .trava_unity 2>/dev/null; do sleep 2; done
echo "t33 duracao_dia $(date) (FASE A: aplicar 2 .cs + json, compilar, sem Play)" > .trava_unity/dono.txt; sed -i '1d' $Q
echo "PEGOU $(date)" > $R
solta() { rmdir agentes_12-11/travas/CicloDiaNoite.cs agentes_12-11/travas/ChuvaClima.cs 2>/dev/null; rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "SOLTOU $(date)" >> $R; }
for f in CicloDiaNoite.cs ChuvaClima.cs; do n=0; until mkdir agentes_12-11/travas/$f 2>/dev/null; do sleep 3; n=$((n+1)); [ $n -gt 60 ] && { echo "trava de arquivo $f ocupada" >> $R; solta; exit 1; }; done; done
tam=$(stat -c %s "$LOG")
r=$(bash rs.sh so_play.cs 50); echo "$r" >> $R; [[ "$r" == *"play=False"* ]] || { echo "EDITOR EM PLAY/OCUPADO" >> $R; solta; exit 1; }
python $T/t33_aplicar.py >> $R 2>&1 || { echo "APLICAR FALHOU" >> $R; solta; exit 1; }
sleep 5
for i in $(seq 1 40); do e=$(bash rs.sh estado.cs 50 2>&1); echo "$e" | head -1 >> $R; [[ "$e" == *"compilando=False"* ]] && break; sleep 5; done
erros=$(tail -c +$tam "$LOG" | grep "error CS" | sort -u)
if [ -n "$erros" ]; then echo "ERROS:" >> $R; echo "$erros" >> $R
  if echo "$erros" | grep -q -E "CicloDiaNoite|ChuvaClima|AjustesCiclo|SegundosReaisPorHora|MINUTOS_REAIS|FATOR_RELOGIO"; then
    A=../PipaVerse-Unity63/Assets/PipaVerse; cp "$(ls -t $T/antes/CicloDiaNoite.cs_*_disco | head -1)" $A/Scripts/Mundo/CicloDiaNoite.cs; cp "$(ls -t $T/antes/ChuvaClima.cs_*_disco | head -1)" $A/Scripts/GTA4/Mundo/ChuvaClima.cs; rm -f $A/Resources/ciclo_dia_noite.json $A/Resources/ciclo_dia_noite.json.meta
    echo "DESFEITO (erro meu)" >> $R; bash rs.sh estado.cs 50 >> $R 2>&1; fi
else echo "0 error CS — APLICADO $(date +%H:%M)" >> $R; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings >> $R
solta
