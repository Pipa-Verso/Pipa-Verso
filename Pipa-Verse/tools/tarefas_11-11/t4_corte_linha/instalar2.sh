#!/bin/bash
# 11/11/2026 tarefa 4b: crianças cortam + chance de serrar + rodada 2 do desafio. Só com play=False; patch sobre a versão ATUAL.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools/tarefas_11-11/t4_corte_linha"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "D:/Pipa Verse/Pipa-Verse/tools"
st=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
[ "$st" = "play=False compilando=False" ] || { echo "ABORTADO: $st"; exit 1; }
B="$T/antes2_instalar"; W="$T/instalar2_tmp"; mkdir -p "$B" "$W"
cp "$A/Scripts/CombateLinha.cs" "$A/Scripts/Demo/Missao.cs" "$A/Scripts/JogoCapitulo2Desafio.cs" "$A/Scripts/AjustesCorteLinha.cs" "$A/Resources/ajustes_corte_linha.json" "$B/"
for f in CombateLinha.cs Missao.cs JogoCapitulo2Desafio.cs AjustesCorteLinha.cs ajustes_corte_linha.json; do cmp -s "$T/antes2/$f" "$B/$f" || echo "AVISO: $f mudou em Assets (patch sobre a versão atual)"; done
python -I "$T/patch2.py" "$B" "$W" || exit 1
L0=$(stat -c %s "$LOG")
cp "$W/CombateLinha.cs" "$A/Scripts/CombateLinha.cs"; cp "$W/Missao.cs" "$A/Scripts/Demo/Missao.cs"; cp "$W/JogoCapitulo2Desafio.cs" "$A/Scripts/JogoCapitulo2Desafio.cs"
cp "$W/AjustesCorteLinha.cs" "$A/Scripts/AjustesCorteLinha.cs"; cp "$W/ajustes_corte_linha.json" "$A/Resources/ajustes_corte_linha.json"
echo "copiado $(date +%T)"
bash rs.sh estado.cs 120 > /dev/null 2>&1
for i in $(seq 1 40); do st=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); [ "$st" = "play=False compilando=False" ] && break; sleep 5; done
echo "estado: $st"
tail -c +$((L0+1)) "$LOG" > "$T/editor_log_instalar2.txt"
n=$(grep -c "error CS" "$T/editor_log_instalar2.txt"); echo "error CS no log novo: $n"
grep "error CS" "$T/editor_log_instalar2.txt" | sort -u | head -20
[ "$n" = "0" ] || { echo "QUEBROU: desfazendo"; bash "$T/desfazer2.sh"; exit 2; }
echo INSTALADO
