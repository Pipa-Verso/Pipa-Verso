#!/bin/bash
# 11/11/2026 tarefa 1: espera play=False, copia os 3 .cs + troca 1 linha do Jogo.cs, compila (estado.cs), confere error CS; se quebrou, desfaz.
T="D:/Pipa Verse/Pipa-Verse/tools"; B="$T/tarefas_11-11/t1_loja"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T"
estado() { bash rs.sh so_play.cs 50 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
for i in $(seq 1 240); do r=$(estado); echo "$(date +%T) $r"; [[ "$r" == "play=False compilando=False" ]] && break; sleep 30; done
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA: $r"; exit 1; }
# relê a versão atual do Jogo.cs (pode ter mudado por outro agente) e guarda cópia datada
cp "$S/Jogo.cs" "$B/antes/Jogo.cs.$(date +%H%M%S)"
base=$(wc -l < "$L")
r=$(estado); [[ "$r" == "play=False compilando=False" ]] || { echo "ABORTA antes de copiar: $r"; exit 1; }
cp "$B/unity/Scripts/UI/InstrucaoLoja.cs" "$S/UI/InstrucaoLoja.cs"
cp "$B/unity/Scripts/UI/ConfigInstrucaoLoja.cs" "$S/UI/ConfigInstrucaoLoja.cs"
cp "$B/unity/Scripts/JogoInstrucaoLoja.cs" "$S/JogoInstrucaoLoja.cs"
python -I "$B/rs/t1_editar_jogo.py" "$S/Jogo.cs" || { rm -f "$S/UI/InstrucaoLoja.cs" "$S/UI/ConfigInstrucaoLoja.cs" "$S/JogoInstrucaoLoja.cs"; echo "ABORTA: Jogo.cs mudou"; exit 1; }
echo "$(date +%T) copiado; compilando"
bash rs.sh estado.cs 120 2>&1 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do r=$(estado); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
sleep 3
echo "$(date +%T) $r"
erros=$(tail -n +$base "$L" | grep "error CS" | sort -u)
meus=$(echo "$erros" | grep -E "InstrucaoLoja|ConfigInstrucaoLoja|JogoInstrucaoLoja|Jogo\.cs")
echo "error CS desde a cópia: $(echo -n "$erros" | grep -c 'error CS')"; echo "$erros" | head -20
if [ -n "$meus" ]; then
  echo "QUEBROU -> desfazendo"
  rm -f "$S/UI/InstrucaoLoja.cs" "$S/UI/InstrucaoLoja.cs.meta" "$S/UI/ConfigInstrucaoLoja.cs" "$S/UI/ConfigInstrucaoLoja.cs.meta" "$S/JogoInstrucaoLoja.cs" "$S/JogoInstrucaoLoja.cs.meta"
  python -I "$B/rs/t1_desfazer_jogo.py" "$S/Jogo.cs"
  r=$(estado); [[ "$r" == "play=False"* ]] && bash rs.sh estado.cs 120 >/dev/null 2>&1
  exit 2
fi
echo "OK compilado"
