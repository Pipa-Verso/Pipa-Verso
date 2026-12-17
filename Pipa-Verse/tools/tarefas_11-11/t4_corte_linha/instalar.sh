#!/bin/bash
# 11/11/2026 tarefa 4: instala o corte garantido no cruzamento + som. Só com play=False. Patches sobre a versão ATUAL de Assets.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools/tarefas_11-11/t4_corte_linha"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
TOOLS="D:/Pipa Verse/Pipa-Verse/tools"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$TOOLS"
st=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
[ "$st" = "play=False compilando=False" ] || { echo "ABORTADO: $st"; exit 1; }
# cópias de segurança da versão de agora (pode ser diferente de antes/ se outro agente mexeu)
mkdir -p "$T/antes_instalar"
cp "$A/Scripts/CombateLinha.cs" "$A/Scripts/Pipa.cs" "$A/Scripts/Demo/Missao.cs" "$T/antes_instalar/"
for f in CombateLinha Pipa Missao; do cmp -s "$T/antes/$f.cs" "$T/antes_instalar/$f.cs" || echo "AVISO: $f.cs mudou em Assets desde o backup (patch aplicado sobre a versão atual)"; done
W="$T/instalar_tmp"; mkdir -p "$W"
python -I "$T/patch_combate.py" "$T/antes_instalar/CombateLinha.cs" "$W/CombateLinha.cs" || exit 1
python -I "$T/patch_pipa.py" "$T/antes_instalar/Pipa.cs" "$W/Pipa.cs" || exit 1
python -I "$T/patch_missao.py" "$T/antes_instalar/Missao.cs" "$W/Missao.cs" || exit 1
L0=$(stat -c %s "$LOG")
cp "$W/CombateLinha.cs" "$A/Scripts/CombateLinha.cs"
cp "$W/Pipa.cs" "$A/Scripts/Pipa.cs"
cp "$W/Missao.cs" "$A/Scripts/Demo/Missao.cs"
cp "$T/novo/AjustesCorteLinha.cs" "$A/Scripts/AjustesCorteLinha.cs"
cp "$T/novo/SomLinhaCortando.cs" "$A/Scripts/Audio/SomLinhaCortando.cs"
cp "$T/novo/ajustes_corte_linha.json" "$A/Resources/ajustes_corte_linha.json"
mkdir -p "$A/Resources/Sons"
cp "$T/novo/linha_cortando.wav" "$T/novo/linha_cortando.wav.meta" "$A/Resources/Sons/"
echo "copiado $(date +%T)"
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 40); do
  st=$(bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
  [ "$st" = "play=False compilando=False" ] && break; sleep 5
done
echo "estado: $st"
tail -c +$((L0+1)) "$LOG" > "$T/editor_log_instalar.txt"
n=$(grep -c "error CS" "$T/editor_log_instalar.txt")
echo "error CS no log novo: $n"
grep "error CS" "$T/editor_log_instalar.txt" | sort -u | head -20
[ "$n" = "0" ] || { echo "QUEBROU: desfazendo"; bash "$T/desfazer.sh"; exit 2; }
echo INSTALADO
