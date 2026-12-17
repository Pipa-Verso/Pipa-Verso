#!/bin/bash
# 19/10/2026: um Play do teste de entrada no grind (save copiado e devolvido)
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="/d/Pipa Verse/Pipa-Verse/Backups/save_teste_grinds_1910"
P="/d/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_grinds"
cd "/d/Pipa Verse/Pipa-Verse/tools/ue/rs"
bash ../../rs.sh so_play.cs 60 | grep -q "play=False compilando=False" || { echo ocupado; exit 1; }
cp "$S"/* "$B"/; md5sum "$B"/jogador.json; rm -f "$P/entrada_pronto.txt"
bash ../../rs.sh play_on.cs 60 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do sleep 10; bash ../../rs.sh so_play.cs 60 2>&1 | grep -q "play=True" && break; done; sleep 25
bash ../../rs.sh rodas_entrar.cs 60 | grep -o '"result":"[^"]*"'; sleep 8
bash ../../rs.sh teste_skate_grind_entrada.cs 60 | grep -o '"result":"[^"]*"\|"diagnostics":\[[^]]\+\]' | cut -c1-300
for i in $(seq 1 100); do [ -f "$P/entrada_pronto.txt" ] && break; sleep 5; done
Q="/d/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_pes"; rm -f "$Q/pronto.txt"
bash ../../rs.sh teste_skate_pes.cs 60 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do [ -f "$Q/pronto.txt" ] && break; sleep 5; done
bash ../../rs.sh parar_play.cs 60 | grep -o '"result":"[^"]*"'; sleep 15; bash ../../rs.sh so_play.cs 60 | grep -o 'play=[A-Za-z]*'
cp "$B"/* "$S"/; md5sum "$S"/jogador.json; cat "$P/entrada.txt"; echo; cat "$Q/relatorio.txt"
