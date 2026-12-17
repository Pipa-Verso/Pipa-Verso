#!/bin/bash
# ITEM 14 — desfaz o passo 1 (se a compilação quebrar): devolve os .cs de antes/ e tira os arquivos novos (nomes exatos, sem curinga).
R="D:/Pipa Verse/Pipa-Verse"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"; D="$R/tools/pedidos_2026-11-29/i14_maos_unity"
cp "$D/antes/CarretelNaMao.cs" "$D/antes/Jogo.cs" "$D/antes/MaosPipaPrimeiraPessoa.cs" "$D/antes/EmpinarComoJogador.cs" "$A/Scripts/"
cp "$D/antes/PreviaManobra.cs" "$A/Scripts/Demo/"
cp "$D/antes/ImportarClipesGenies.cs" "$D/antes/PrepararAnimacoesGenies.cs" "$A/Editor/"
for n in pinca recolher puxada girar pegar_fio lancamento chegada emenda; do
  rm -f "$A/Resources/pose_i14_$n.json" "$A/Resources/pose_i14_$n.json.meta"
done
rm -f "$A/Resources/Pipa/i14_carretel.json" "$A/Resources/Pipa/i14_carretel.json.meta"
rm -f "$A/Animacoes/Genies/genies_maos_pipa_i14.fbx" "$A/Animacoes/Genies/genies_maos_pipa_i14.fbx.meta"
echo "DESFEITO $(date +%T)"
