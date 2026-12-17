#!/bin/bash
# 26/11/2026 (P04 SENTAR): ensaio FORA do Unity e de Assets — monta a cadeia inteira de patches numa pasta temporária (a partir do Assets de agora),
# confere definições repetidas e COMPILA A SECO o Assembly-CSharp inteiro com os 5 arquivos trocados. Sai 0 só com 0 erro. Não toca em Assets.
# Uso: bash sentar/seco.sh   (da pasta p04_npcs)
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; cd "$W"
D="$W/seco/sentar_$(date +%H%M%S)"; mkdir -p "$D"
python -I sentar/montar_v3.py > /dev/null || exit 1
bash sentar/juntar_outros.sh Morador.cs sentar/v3/Morador.cs "$D/Morador.cs" 70cdfeaad || exit 1
bash sentar/juntar_outros.sh Mundo/CadeiraConferida.cs sentar/v3/CadeiraConferida.cs "$D/CadeiraConferida.cs" 70cdfeaad || exit 1
cp "$S/Mundo/AssentoNpc.cs" "$S/Personagem.cs" "$S/Avatar/PesNoChaoNpc.cs" "$S/Mundo/AgendaNpc.cs" "$S/GTA4/Populacao/OcupanteCenario.cs" "$S/Mundo/RecolherNoite.cs" "$S/Mundo/NavegacaoNpc.cs" "$D/" || exit 1
python -I sentar/aplicar_banco.py "$D/AssentoNpc.cs" > /dev/null || exit 1
python -I sentar/aplicar_banco2.py "$D/AssentoNpc.cs" > /dev/null || exit 1
python -I sentar/v3_banco.py "$D/AssentoNpc.cs" > /dev/null || exit 1
python -I sentar/v3_banco_levantar.py "$D/AssentoNpc.cs" "$D/AgendaNpc.cs" "$D/OcupanteCenario.cs" "$D/RecolherNoite.cs" "$D/NavegacaoNpc.cs" > /dev/null || exit 1
python -I sentar/aplicar_clipes_mixer.py - "$D/Personagem.cs" "$D/PesNoChaoNpc.cs" > /dev/null || exit 1
grep -q "graph.IsPlaying()) graph.Play()" "$D/Personagem.cs" || python -I sentar/aplicar_personagem.py "$D/Personagem.cs" > /dev/null || exit 1
python -I sentar/montar_v3.py --personagem "$D/Personagem.cs" > /dev/null || exit 1
python -I sentar/conferir_copia.py "$D" | grep -v "nenhum | campos" ; python -I sentar/conferir_copia.py "$D" > /dev/null; c=$?
python -I sentar/seco_assets.py "$D" | tail -n 14 | sed 's/.*sentar_[0-9]*.//' | cut -c1-260; s=${PIPESTATUS[0]}
echo "$D" > sentar/ultimo_seco.txt
[ "$s" = 0 ] && echo "SECO: 0 erro" || { echo "SECO: FALHOU"; exit 1; }
