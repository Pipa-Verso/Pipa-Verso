#!/bin/bash
# T3 (13/12): prova no Play (cena Abertura, Nakama LOCAL) do bilhete na partida do jogo + correções do CQ (itens 2, 3, 4).
# uso: bash prova.sh vencido -> bilhete gerado, espera 65 s, Play: tem de ser RECUSADO
#      bash prova.sh outra   -> save antigo (do Eduardo, sem contaOnline) + conta que não foi a última deste PC: vai para a criação
#      bash prova.sh eduardo -> mesma conta da sessão anterior, SEM comprar nada: mantém o personagem do save (pagas sem posse viram a grátis do tipo)
#      bash prova.sh ok      -> conta nova: primeira criação ("Era eu mesmo"); Esc no espelho; convite recusado/aceito; Entrar -> Quarto
TOOLS="D:/Pipa Verse/Pipa-Verse/tools"; EV="D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t3"; S="$TOOLS/pedidos_2026-12-12b/t3_lobby/servidor"
PB="$TOOLS/pedidos_2026-12-12b/t3_lobby/prova_bilhete"
rs() { (cd "$TOOLS" && timeout $(( ${2:-40} + 30 )) bash rs.sh "$1" "${2:-40}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2 | cut -c1-900 | sed "s/^/$(date +%T) $1: /"); }
foto() { (cd "$TOOLS" && sed "s#@ARG@#t3b_$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t3b.cs && timeout 90 bash rs.sh cap_t3b.cs 60 >/dev/null 2>&1); local f="$TOOLS/historia/cap2/missao/fotos/t3b_$1.png"; for i in $(seq 1 20); do [ -s "$f" ] && break; sleep 1; done; [ -s "$f" ] && mv "$f" "$EV/t3b_$1.png" && echo "$(date +%T) foto t3b_$1.png" || echo "$(date +%T) FOTO FALHOU $1"; }
espera_play() { for i in $(seq 1 60); do sleep 2; r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && { echo "$r"; return 0; }; done; echo "PLAY NÃO ENTROU"; return 1; }
arg() { (cd "$TOOLS" && sed "s#@ARG@#$2#" "ue/rs/$1.cs" > "ue/rs/$1_x3b.cs"); rs "$1_x3b.cs"; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
curl -fsS -m 5 -o /dev/null http://127.0.0.1:17380/healthcheck || { echo "SERVIDOR LOCAL DESLIGADO"; exit 1; }
B=$(cd "$S" && node contas.js bilhete | tail -1); TB=$(date +%s); echo "$(date +%T) bilhete gerado"
[ -n "$B" ] || { echo "SEM BILHETE"; exit 1; }
(cd "$TOOLS" && sed "s#@ARG@#$B#" ue/rs/t3_teste_on.cs > ue/rs/t3b_teste_on.cs); rs t3b_teste_on.cs
[ "$1" = "vencido" ] && { echo "$(date +%T) esperando o bilhete vencer (65 s)"; sleep 65; }
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; echo "$(date +%T) Play aberto $(( $(date +%s) - TB )) s depois do bilhete"; rs fundo_on.cs
sleep 15; rs t3b_espelho.cs; rs t3_textos.cs; foto "$1_01_entrada"
if [ "$1" = "eduardo" ] || [ "$1" = "outra" ]; then sleep 15; rs t3b_espelho.cs; rs t3b_posse.cs; foto "$1_02_depois"; fi
if [ "$1" = "ok" ]; then
  # primeira criação (conta nova sem personagem): "Era eu mesmo"
  sleep 10; rs t3b_espelho.cs; foto ok_02_primeira_criacao; arg t3_clicar "Era eu mesmo"; sleep 25; rs t3b_espelho.cs; rs t3b_posse.cs; foto ok_03_lobby_com_personagem
  # Esc no espelho (aberto pela Personalização)
  arg t3_clicar "Personalização"; sleep 6; rs t3b_espelho.cs; foto ok_04_espelho_aberto; arg a9_zb "0.3 Escape"; sleep 3; rs t3b_espelho.cs; foto ok_05_depois_do_esc
  # convite com a janela aberta: Bia recusa, Duda aceita
  (cd "$S" && node contas.js presenca >/dev/null); arg t3_clicar "Convidar amigos"; sleep 4; arg t3b_convidar Bia; sleep 3; rs t3_textos.cs; foto ok_06_convite_enviado_bia
  (cd "$S" && node contas.js recusar Bia | cut -c1-120); sleep 8; rs t3_textos.cs; foto ok_07_convite_recusado
  arg t3_clicar "Convidar amigos"; sleep 3; arg t3b_convidar Duda; sleep 3; (cd "$S" && node contas.js aceitar Duda | cut -c1-120); sleep 8; rs t3_textos.cs; foto ok_08_convite_aceito
  # caminho real: Entrar no mundo -> Quarto
  rs t3_estado.cs; arg t3_clicar "entrar"; sleep 45; rs t3_estado.cs; foto ok_09_mundo
fi
tail -n +$INI "$L" | grep -a -E "\[EntradaOnline\]|\[Lobby\]|NullReference|Exception" | cut -c1-260 | sort | uniq -c | head -25 > "$PB/log_$1.txt"
echo "log:"; cat "$PB/log_$1.txt"
rs parar_play.cs; rs t3_teste_off.cs
