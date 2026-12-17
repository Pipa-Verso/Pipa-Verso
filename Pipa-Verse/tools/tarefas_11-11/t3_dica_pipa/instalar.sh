#!/bin/bash
# TAREFA 3 (11/11/2026) - instala a dica de subir a pipa ao olhar para o céu.
# Só copia se: so_play diz play=False compilando=False NA HORA e o DicaControle/JogoDicaCorrer da T2 já estão no Assets.
# Arquivos NOVOS apenas (nenhum existente é alterado). Desfazer: bash desfazer.sh
T="D:/Pipa Verse/Pipa-Verse/tools"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
N="$T/tarefas_11-11/t3_dica_pipa/novo"
[ -f "$A/Scripts/UI/DicaControle.cs" ] && [ -f "$A/Scripts/JogoDicaCorrer.cs" ] || { echo "ABORTADO: T2 (DicaControle/JogoDicaCorrer) ainda não está no Assets"; exit 1; }
for f in Scripts/JogoDicaPipaCeu.cs Scripts/DicaPipaCeuGancho.cs Resources/Hud/dica_pipa_ceu.json; do
  [ -f "$A/$f" ] && ! cmp -s "$A/$f" "$N/$f" && { echo "ABORTADO: $A/$f já existe e é diferente"; exit 1; }
done
cd "$T"
r=$(bash rs.sh so_play.cs 50)
[[ "$r" == *"play=False compilando=False"* ]] || { echo "ABORTADO: Unity em Play ou compilando -> $(echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')"; exit 1; }
cp "$N/Resources/Hud/dica_pipa_ceu.json" "$A/Resources/Hud/dica_pipa_ceu.json"
cp "$N/Scripts/DicaPipaCeuGancho.cs" "$A/Scripts/DicaPipaCeuGancho.cs"
cp "$N/Scripts/JogoDicaPipaCeu.cs" "$A/Scripts/JogoDicaPipaCeu.cs"
echo "copiado $(date +%H:%M:%S)"
