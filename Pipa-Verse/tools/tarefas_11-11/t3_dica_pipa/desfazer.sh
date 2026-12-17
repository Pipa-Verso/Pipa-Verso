#!/bin/bash
# TAREFA 3: tira os 3 arquivos novos (e .meta) do Assets. Só com play=False.
T="D:/Pipa Verse/Pipa-Verse/tools"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
cd "$T"
r=$(bash rs.sh so_play.cs 50)
[[ "$r" == *"play=False"* ]] || { echo "ABORTADO: Unity em Play"; exit 1; }
rm -f "$A/Scripts/JogoDicaPipaCeu.cs" "$A/Scripts/JogoDicaPipaCeu.cs.meta" "$A/Scripts/DicaPipaCeuGancho.cs" "$A/Scripts/DicaPipaCeuGancho.cs.meta" \
      "$A/Resources/Hud/dica_pipa_ceu.json" "$A/Resources/Hud/dica_pipa_ceu.json.meta"
echo "removido $(date +%H:%M:%S)"
