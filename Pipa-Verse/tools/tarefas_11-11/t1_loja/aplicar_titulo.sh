#!/bin/bash
T="D:/Pipa Verse/Pipa-Verse/tools"; B="$T/tarefas_11-11/t1_loja"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
estado() { bash rs.sh so_play.cs 50 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
livre() { for i in $(seq 1 60); do r=$(estado); [[ "$r" == "play=False compilando=False" ]] && return 0; sleep 20; done; return 1; }
livre || { echo ABORTA; exit 1; }
cmp -s "$S/UI/InstrucaoLoja.cs" "$B/antes/titulo_barb/InstrucaoLoja.cs" && cmp -s "$S/UI/ConfigInstrucaoLoja.cs" "$B/antes/titulo_barb/ConfigInstrucaoLoja.cs" || { echo "ABORTA mudou"; exit 1; }
base=$(wc -l < "$L"); r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo ABORTA; exit 1; }
cp "$B/unity/Scripts/UI/InstrucaoLoja.cs" "$B/unity/Scripts/UI/ConfigInstrucaoLoja.cs" "$S/UI/"; echo "$(date +%T) copiado"
bash rs.sh estado.cs 120 2>&1 | grep -o '"result":"play=[^ ]* compilando=[^ ]*'
for i in $(seq 1 40); do r=$(estado); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done; sleep 3
erros=$(tail -n +$base "$L" | grep "error CS" | sort -u); echo "error CS: $(echo -n "$erros" | grep -c 'error CS')"; echo "$erros" | head -5
if echo "$erros" | grep -q "InstrucaoLoja"; then echo QUEBROU; cp "$B/antes/titulo_barb/InstrucaoLoja.cs" "$B/antes/titulo_barb/ConfigInstrucaoLoja.cs" "$S/UI/"; r=$(estado); [[ "$r" == "play=False"* ]] && bash rs.sh estado.cs 120 >/dev/null 2>&1; exit 2; fi
livre || { echo "ABORTA asset"; exit 1; }; bash rs.sh t1_atualizar_config.cs 60 2>&1 | grep -o '"result":"[^"]*"'
livre || { echo "ABORTA foto"; exit 1; }; bash rs.sh t1_foto_instrucao.cs 120 2>&1 | grep -o '"result":"[^"]*"' | grep -o 'instrucao_barbearia_teclado[^\]*\|instrucao_pipas_teclado[^\]*\|"result":"config=[^\]*'
grep -n "m_Name" "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset"; echo FIM
