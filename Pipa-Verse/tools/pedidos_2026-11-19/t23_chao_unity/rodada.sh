#!/bin/bash
# 22/11/2026 (T23): uma rodada de prova no Play (cidade por setores, Continuar sem gravar) com o SAVE DE TESTE. Uso: bash rodada.sh <tag>
# Quem chama pega/solta a trava do Unity. O save do Eduardo (md5 5e2f9d40…) fica em save/ e é devolvido por devolver_save.sh.
TAG="$1"; NOME="$2"; T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-19/t23_chao_unity"
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t23tmp_$1.cs"; rs "t23tmp_$1.cs" "${3:-60}"; }
echo "== $TAG $(date +%T)"
if [ ! -f "$W/save/jogador_eduardo_original.json" ]; then
  cp "$S/jogador.json" "$W/save/jogador_eduardo_original.json"; cp "$S/jogador.json.bak" "$W/save/jogador_eduardo_original.json.bak"
fi
md5sum "$W/save/jogador_eduardo_original.json" | grep -q 5e2f9d401ff689a8586e90df1911060b || { echo "CÓPIA DO ORIGINAL ERRADA — parei"; exit 1; }
cp "$W/save/jogador_eduardo_original.json" "$W/save/save_teste.json"; cp "$W/save/save_teste.json" "$S/jogador.json"; echo "save de teste no lugar"
r=$(rs so_play.cs 20); echo "$r"
if ! echo "$r" | grep -q "play=True"; then
  rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
  rs fundo_on.cs 30; sleep 3
  for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
  sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 5
fi
arg t23_chao_diag "$TAG $NOME" 60
for i in $(seq 1 60); do sleep 6; grep -q RESUMO "$W/medidas/${TAG}_log.txt" 2>/dev/null && break; done
echo "$r"; arg t23_chao_diag ler 30
rs parar_play.cs 40; for i in $(seq 1 30); do r=$(rs so_play.cs 30); echo "$r" | grep -q "play=False" && break; sleep 5; done; echo "saiu do Play: $r"
echo "== fim $TAG $(date +%T)"
