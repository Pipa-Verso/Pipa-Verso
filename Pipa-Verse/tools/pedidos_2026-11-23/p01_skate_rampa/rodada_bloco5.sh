#!/bin/bash
# P01 24/11 — BLOCO 5 (chão único, item 9), SEPARADO da prova das penetrações: só depois dos 4 blocos da final8 passarem.
# 1) fora do Play, com as duas travas: python aplicar_chao_unico.py  (desfazer: python aplicar_chao_unico.py --desfazer) e compilar;
# 2) bash rodada_bloco5.sh  → 16 casos (testes_final9_chao.txt), mesma guarda de memória, retomada e commit da rodada_setor.sh.
P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01_skate_rampa"
grep -q "ChaoMundo.Mascara" "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skateboard.cs" || { echo "aplicar_chao_unico.py ainda não aplicado: parei"; exit 1; }
mkdir -p "$P/bloco5"; cp "$P/testes_final9_chao.txt" "$P/bloco5/testes_final8_bloco04_chao.txt"
cd "$P" && sed 's#"\$P"/testes_final8_bloco\*.txt#"$P"/bloco5/testes_final8_bloco*.txt#; s#rodada.sh" final8#rodada.sh" final9#; s#final8_\$(echo#final9_$(echo#; s#rodada_final8.txt#rodada_final9.txt#; s#"\$M"/final8_\*#"$M"/final9_*#; s#final8_\*_SEQUENCIA#final9_*_SEQUENCIA#; s#folhas.py" "final8_"#folhas.py" "final9_"#' rodada_setor.sh > bloco5/rodada_setor_bloco5.sh && bash bloco5/rodada_setor_bloco5.sh
