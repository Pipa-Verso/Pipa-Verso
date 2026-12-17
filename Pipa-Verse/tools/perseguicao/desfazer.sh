#!/bin/bash
# 11/11/2026 (agente 3-perseguicao): desfaz a instalação (apaga só os arquivos novos; nenhum arquivo existente foi alterado). COM A TRAVA, fora do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "em Play ou sem resposta: $r"; exit 1; }
rm -f "$A/Scripts/Perseguicao/"*.cs "$A/Scripts/Perseguicao/"*.cs.meta "$A/Resources/perseguicao_pipa.json" "$A/Resources/perseguicao_pipa.json.meta"
rmdir "$A/Scripts/Perseguicao" 2>/dev/null; rm -f "$A/Scripts/Perseguicao.meta"
echo "desfeito (espere o Unity recompilar: bash rs.sh estado.cs 50)"
