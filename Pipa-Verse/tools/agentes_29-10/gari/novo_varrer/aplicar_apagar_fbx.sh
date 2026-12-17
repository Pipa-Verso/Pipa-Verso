#!/bin/bash
cd "/d/Pipa Verse/Pipa-Verse"
while [ -d tools/.trava_unity ]; do sleep 15; done
mkdir tools/.trava_unity && echo "pipa-verse-93: apagar FBX antigos do gari" > tools/.trava_unity/dono.txt || exit 1
A=PipaVerse-Unity63/Assets/PipaVerse
cp tools/agentes_29-10/gari/novo_varrer/ImportarClipesGenies_novo.cs $A/Editor/ImportarClipesGenies.cs
rm -f $A/Animacoes/Genies/genies_varrer_ida.fbx $A/Animacoes/Genies/genies_varrer_ida.fbx.meta $A/Animacoes/Genies/genies_andar_vassoura.fbx $A/Animacoes/Genies/genies_andar_vassoura.fbx.meta
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n=$(wc -l < "$L")
bash tools/rs.sh compilar_agora.cs 300 > /dev/null
for i in $(seq 1 30); do tail -n +$n "$L" | grep -a -q "successfully reloaded" && break; sleep 5; done
echo "erros: $(tail -n +$n "$L" | grep -a -c 'error CS')"
tail -n +$n "$L" | grep -a "error CS" | head -5
rm -rf tools/.trava_unity
ls $A/Animacoes/Genies/ | grep -c "varrer_ida\|andar_vassoura"
