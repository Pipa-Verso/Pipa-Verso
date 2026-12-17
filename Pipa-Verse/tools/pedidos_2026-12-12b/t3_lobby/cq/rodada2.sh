#!/usr/bin/env bash
# T3 CORRETOR — 2ª conferência (13/12): um cenário por chamada, Play na cena Abertura contra o Nakama LOCAL.
# Uso: bash rodada2.sh <cenario>   (cada um: bilhete → teste_on → sem_gravar → Play → provas → parar → teste_off)
#   vencido  eu   bilhete com 65 s → tem de ser recusado
#   a4       eu2  Caddy desligado na partida → silhueta + "Tentar de novo", sem criação; liga o Caddy e tenta de novo
#   antigo   eu2  E11 SEM comprar_save: mantém o personagem do save, pagas sem posse → grátis do mesmo slot, sem criação
#   prime    eu3  conta nova com outra conta antes: primeira criação (A3); Esc não fecha; Aleatório respeita posse; sem confirmar
#   comprado eu3  E11 COM comprar_save (rodar "conta comprar_save eu3" antes): as 3 pagas continuam vestidas
#   criar    eu   primeira criação confirmada, Esc no espelho, convites (recusa/aceite/vencido), sala sem vaga (D4)
#   mundo    eu   rede caindo + duplo clique (D5), sala com vaga em outra pública (D4), Quarto → cidade → Menu inicial → lobby (A6)
#   privada  eu   código privado válido (D6)
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; CQ="$T/pedidos_2026-12-12b/t3_lobby/cq"; passo() { bash "$CQ/passo.sh" "$@"; }; PV=/c/pvteste
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L")
c="$1"; log() { echo "$(date +%T) $*"; }
conta() { (cd "$CQ" && node contas_cq.js "$@" 2>&1 | tail -2 | cut -c1-700); }
textos() { passo rs t3_textos.cs | grep -o '"result":"[^"]*"' | cut -c1-1200; }
esp() { passo rs t3b_espelho.cs | grep -o '"result":"[^"]*"'; }
posse() { passo rs t3b_posse.cs "$1" | grep -o '"result":"[^"]*"' | cut -c1-900; }
clicar() { passo clicar "$1" | grep -o '"result":"[^"]*"'; }
foto() { passo cap "r2_${c}_$1" | tail -1; }
caddy_off() { taskkill //F //IM caddy.exe > /dev/null 2>&1; log "Caddy DESLIGADO"; }
caddy_on() { (cd "$PV" && DOMINIO_API=":17380" HTTP_KEY=http-key-teste nohup bin_caddy/caddy.exe run --config Caddyfile.teste --adapter caddyfile >> "$PV/caddy.log" 2>&1 &); for i in $(seq 1 15); do curl -fsS -m 2 -o /dev/null http://127.0.0.1:17380/healthcheck 2>/dev/null && break; sleep 1; done; log "Caddy LIGADO $(curl -s -m 2 -o /dev/null -w '%{http_code}' http://127.0.0.1:17380/healthcheck)"; }
inicio() {   # $1 = conta (eu/eu2/eu3); $2 = segundos de espera antes do Play
  curl -fsS -m 5 -o /dev/null http://127.0.0.1:17380/healthcheck || { log "SERVIDOR LOCAL DESLIGADO"; exit 1; }
  B=$(conta bilhete "$1" | tail -1); TB=$(date +%s); log "bilhete de $1 gerado"
  [ ${#B} -gt 40 ] || { log "SEM BILHETE: $B"; exit 1; }
  passo rs t3_teste_on.cs "$B" | grep -o '"result":"[^"]*"'
  [ "${2:-0}" -gt 0 ] && { log "esperando ${2} s"; sleep "$2"; }
  [ "$c" = "a4" ] && caddy_off
  passo rs sem_gravar.cs | grep -o '"result":"[^"]*"'; passo rs play_on.cs > /dev/null
  for i in $(seq 1 60); do sleep 2; r=$(passo rs so_play.cs | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "play=True" && break; done
  log "Play aberto $(( $(date +%s) - TB )) s depois do bilhete: $r"; passo rs fundo_on.cs > /dev/null
}
fim() {
  tail -n +$INI "$L" | grep -a -E "\[EntradaOnline\]|\[Lobby\]|\[Pausa\]|NullReference|Exception|error CS" | cut -c1-300 | sort | uniq -c | head -40 > "$CQ/log_r2_$c.txt"
  log "log:"; cat "$CQ/log_r2_$c.txt"
  passo rs parar_play.cs > /dev/null; sleep 4; passo rs t3_teste_off.cs | grep -o '"result":"[^"]*"'; log "FIM $c"
}
case "$c" in
  vencido) inicio eu 65; sleep 15; esp; textos; foto 01; sleep 10; textos; foto 02; fim;;
  a4) inicio eu2; sleep 20; esp; textos; foto 01_sem_rede; caddy_on; sleep 3; clicar "Tentar de novo"; sleep 15; esp; textos; foto 02_depois; fim;;
  antigo) inicio eu2; sleep 18; esp; textos; foto 01_entrada; sleep 8; esp; posse ver; conta estado eu2; foto 02_lobby
          clicar "Personalização"; sleep 6; esp; posse ver; foto 03_espelho; passo rs t3_observar_escape_codex.cs > /dev/null; passo rs a9_zb.cs "0.3 Escape" > /dev/null; sleep 3; esp; fim;;
  prime) inicio eu3; sleep 18; esp; textos; foto 01_primeira; passo rs a9_zb.cs "0.3 Escape" > /dev/null; sleep 3; esp; foto 02_depois_esc
         for i in 1 2 3 4 5 6 7 8 9 10; do posse sortear > /dev/null; sleep 1; posse ver | grep -o "pagas=[0-9]*[^,]*" ; done; foto 03_aleatorio; conta estado eu3; fim;;
  comprado) inicio eu3; sleep 18; esp; textos; foto 01_entrada; sleep 8; posse ver; conta estado eu3; foto 02_lobby; fim;;
  criar) conta presenca > /dev/null; inicio eu; sleep 18; esp; foto 01_primeira; clicar "Era eu mesmo"; sleep 20; esp; posse ver; conta estado eu; foto 02_lobby
         clicar "Personalização"; sleep 6; esp; foto 03_espelho; clicar "Voltar (Esc)"; sleep 3; esp; foto 04_depois_esc
         conta presenca > /dev/null; clicar "Convidar amigos"; sleep 3; passo rs t3b_convidar.cs Bia | grep -o '"result":"[^"]*"'; sleep 2; textos; foto 05_convite_bia
         conta recusar bia; sleep 8; textos; foto 06_recusado
         clicar "Convidar amigos"; sleep 3; passo rs t3b_convidar.cs Duda | grep -o '"result":"[^"]*"'; sleep 2; conta aceitar duda; sleep 8; textos; foto 07_aceito
         conta presenca > /dev/null; clicar "Convidar amigos"; sleep 3; passo rs t3b_convidar.cs Caio | grep -o '"result":"[^"]*"'; log "esperando o convite do Caio vencer"; sleep 30; conta presenca > /dev/null; sleep 35; textos; foto 08_vencido
         clicar fechar > /dev/null; conta lotar 23; clicar "Entrar no mundo do PIPA VERSO"; sleep 8; textos; foto 09_sem_vaga; conta grupo duda; fim;;
  mundo) conta presenca > /dev/null; conta lotar 23 50; inicio eu; sleep 18; esp; textos; foto 01_lobby
         caddy_off; clicar "Entrar no mundo do PIPA VERSO"; clicar "Entrar no mundo do PIPA VERSO"; sleep 12; textos; foto 02_sem_rede
         caddy_on; conta presenca > /dev/null; clicar "Tentar de novo"; sleep 4; textos; foto 03_reconectou; conta grupo duda; sleep 30; passo rs t3cq_saldo.cs | grep -o '"result":"[^"]*"'; foto 04_quarto
         passo rs t07_sair_quarto.cs | grep -o '"result":"[^"]*"'; sleep 60; passo rs t3cq_saldo.cs | grep -o '"result":"[^"]*"'; passo rs t3_memoria.cs | grep -o '"result":"[^"]*"'; foto 05_cidade
         passo rs a9_zb.cs "0.3 Escape" > /dev/null; sleep 3; clicar "Menu inicial"; sleep 25; esp; textos; foto 06_volta_lobby; conta presenca > /dev/null; sleep 5; conta grupo duda; textos; fim;;
  privada) conta lotar 0; X=$(conta privada eva); log "Eva: $X"; COD=$(echo "$X" | grep -o 'PV[0-9]\{4\}' | head -1); inicio eu; sleep 18; esp; textos; foto 01_lobby
         clicar "Sala privada"; sleep 1; clicar "Abrir sala privada"; sleep 3; textos; passo rs t3cq_codigo.cs "$COD" | grep -o '"result":"[^"]*"'; sleep 10; textos; conta grupo duda; foto 02_codigo_$COD; sleep 20; passo rs t3cq_saldo.cs | grep -o '"result":"[^"]*"'; foto 03_entrou; fim;;
  *) echo "cenário?";;
esac
