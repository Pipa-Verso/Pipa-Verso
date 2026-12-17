#!/bin/bash
# ITEM 14 — passo 1 (com a trava do Unity e as travas dos arquivos já pegas): confere play=False, guarda os "antes", gera os .cs
# novos a partir do disco (edição mínima), copia .cs + FBX + JSON para Assets. Não apaga nada (o passo 2, i14m_importar.cs, apaga).
set -e
R="D:/Pipa Verse/Pipa-Verse"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"; D="$R/tools/pedidos_2026-11-29/i14_maos_unity"
cd "$R/tools"
r=$(bash rs.sh so_play.cs 50); echo "$r" | tail -1
[[ "$r" == *"play=False"* ]] || { echo "ABORTA: editor em Play ou sem resposta"; exit 1; }
mkdir -p "$D/antes" "$D/novo"
for f in Scripts/CarretelNaMao.cs Scripts/Jogo.cs Scripts/MaosPipaPrimeiraPessoa.cs Scripts/EmpinarComoJogador.cs Scripts/Demo/PreviaManobra.cs \
         Editor/ImportarClipesGenies.cs Editor/PrepararAnimacoesGenies.cs; do cp "$A/$f" "$D/antes/"; done
cd "$D"
python -X utf8 aplicar_i14.py novo
python -X utf8 editor_patch.py novo
cp novo/CarretelNaMao.cs novo/Jogo.cs novo/MaosPipaPrimeiraPessoa.cs novo/EmpinarComoJogador.cs "$A/Scripts/"
cp novo/PreviaManobra.cs "$A/Scripts/Demo/"
cp novo/ImportarClipesGenies.cs novo/PrepararAnimacoesGenies.cs "$A/Editor/"
cp "$R/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx" "$A/Animacoes/Genies/genies_maos_pipa_i14.fbx"
cp poses/pose_i14_*.json "$A/Resources/"
python -X utf8 gerar_carretel.py "$A/Resources/Pipa/i14_carretel.json" > /dev/null
echo "COPIADO $(date +%T)"
