#!/bin/bash
T="D:/Pipa Verse/Pipa-Verse/tools"; B="$T/tarefas_11-11/t1_loja"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
estado() { bash rs.sh so_play.cs 50 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
for i in $(seq 1 360); do r=$(estado); echo "$(date +%T) $r"; [[ "$r" == "play=False compilando=False" ]] && break; sleep 30; done
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA $r"; exit 1; }
cmp -s "$S/UI/ConfigInstrucaoLoja.cs" "$B/antes/barbearia/ConfigInstrucaoLoja.cs" && cmp -s "$S/JogoInstrucaoLoja.cs" "$B/antes/barbearia/JogoInstrucaoLoja.cs" || { echo "ABORTA: arquivo em Assets mudou desde o backup"; exit 1; }
base=$(wc -l < "$L")
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA $r"; exit 1; }
cp "$B/unity/Scripts/UI/ConfigInstrucaoLoja.cs" "$S/UI/ConfigInstrucaoLoja.cs"; cp "$B/unity/Scripts/JogoInstrucaoLoja.cs" "$S/JogoInstrucaoLoja.cs"
echo "$(date +%T) copiado"; bash rs.sh estado.cs 120 2>&1 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do r=$(estado); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done; sleep 3
erros=$(tail -n +$base "$L" | grep "error CS" | sort -u); echo "error CS: $(echo -n "$erros" | grep -c 'error CS')"; echo "$erros" | head
if echo "$erros" | grep -qE "InstrucaoLoja|JogoInstrucaoLoja"; then
  echo QUEBROU; cp "$B/antes/barbearia/ConfigInstrucaoLoja.cs" "$S/UI/"; cp "$B/antes/barbearia/JogoInstrucaoLoja.cs" "$S/"
  r=$(estado); [[ "$r" == "play=False"* ]] && bash rs.sh estado.cs 120 >/dev/null 2>&1; exit 2; fi
for i in $(seq 1 60); do r=$(estado); [[ "$r" == "play=False compilando=False" ]] && break; sleep 30; done
[[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA asset $r"; exit 1; }
bash rs.sh t1_atualizar_config.cs 60 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA foto $r"; exit 1; }
bash rs.sh t1_foto_instrucao.cs 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'
echo FIM
