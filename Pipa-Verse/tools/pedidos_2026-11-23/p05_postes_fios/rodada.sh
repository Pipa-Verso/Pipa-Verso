#!/bin/bash
# 23/11/2026 (P05): Play da cidade por setores (sem gravar, mundo livre) -> fotos dos postes/fios + prova da pista do P02 -> sai; save conferido.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
parar() { [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe: paro"; rs parar_play.cs 40; exit 3; }; }
esperar_log() { for i in $(seq 1 $2); do sleep 6; parar; [ -f "$1" ] && break; done; cat "$1" 2>/dev/null; }
echo "== $(date +%T) P05 rodada"; md5sum "$SAVE/jogador.json"
parar
for i in $(seq 1 30); do r=$(rs so_play.cs 20); echo "$r" | grep -q "compilando=False" && break; sleep 5; done; echo "editor: $r"
rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
parar
rm -f "$M/depois_fotos_log.txt"; sed "s#@ARG@#depois#g" "$RS/p05_fotos.cs" > "$RS/p05tmp_fotos.cs"
echo "-- fotos P05: $(rs p05tmp_fotos.cs 60)"; esperar_log "$M/depois_fotos_log.txt" 300
rm -f "$T/pedidos_2026-11-23/p02_pista_concreto/medidas/geracao_p05_fotos_log.txt"
echo "-- fotos pista (P02): $(rs p05_p02_fotos.cs 60)"; esperar_log "$T/pedidos_2026-11-23/p02_pista_concreto/medidas/geracao_p05_fotos_log.txt" 120
rm -f "$T/pedidos_2026-11-23/p02_pista_concreto/medidas/medio_geracao_p05_log.txt"
echo "-- medio pista (P02): $(rs p05_p02_medio.cs 60)"; esperar_log "$T/pedidos_2026-11-23/p02_pista_concreto/medidas/medio_geracao_p05_log.txt" 120
rs parar_play.cs 40; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False" && break; sleep 5; done; echo "saiu: $r"; rs com_gravar.cs 30
md5sum "$SAVE/jogador.json"
cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { echo "save MUDOU: devolvendo"; cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
