#!/bin/bash
# T7 (13/12, reprovação do CQ): prova pelo CAMINHO REAL do jogador depois da T3, com cada etapa conferida e um 2º modo se a 1ª falhar:
# Abertura -> lobby -> "Entrar no mundo" -> quarto -> porta (E de verdade; senão o mesmo aoInteragir do E) -> cidade (calçada da G131)
# -> Praça do Vento (Digo, saudação e fala solta no balão) + mapa (diárias, M01).
# uso: bash prova_online.sh <eu|novo> <prefixo_fotos> [s1]   (s1 = põe o save antigo s1 no jogador.json da história antes)
source "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/prova_comum.sh"
QUEM=$1; P=$2; TT="$TOOLS/pedidos_2026-12-12b/t7_sem_digo"; SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; INI=$(wc -l < "$L"); LOG="$TT/log_online_$P.txt"
etapa() { echo "$(date +%T) ===== $*"; }
tecla() { (cd "$TOOLS" && sed "s#@ARG@#$1#" ue/rs/a9_tecla.cs > ue/rs/t07_tecla.cs); rs t07_tecla.cs; }
bal() { (cd "$TOOLS" && sed "s#@ARG@#listar#" ue/rs/t07_balao.cs > ue/rs/t07_balao_tmp.cs); rs t07_balao_tmp.cs; }
porta() { (cd "$TOOLS" && sed "s#@ARG@#$1#" ue/rs/t07_porta.cs > ue/rs/t07_porta_tmp.cs); rs t07_porta_tmp.cs; }
clicar() { (cd "$TOOLS" && sed "s#@ARG@#$1#" ue/rs/t3_clicar.cs > ue/rs/t07_clicar.cs); rs t07_clicar.cs; }
bilhete() { if [ "$QUEM" = "novo" ]; then node "$TT/online/conta_nova.js" bilhete | tail -1; else node "$TT/online/conta_nova.js" bilhete_eu | tail -1; fi; }
cena() { rs t07_cidade.cs | grep -o 'cena=[^ ]*' | head -1; }
# espera a cena $1 (até $2 s), mostrando a cena a cada 10 s
espera_cena() { for k in $(seq 1 $(( $2 / 10 ))); do c=$(cena); echo "$(date +%T) $c"; [ "$c" = "cena=$1" ] && return 0; sleep 8; done; return 1; }
# a cidade: qualquer cena que não seja o Quarto nem a Abertura (a cidade carrega por setores; o nome da cena ativa pode variar)
espera_cidade() { for k in $(seq 1 $(( $1 / 10 ))); do c=$(cena); echo "$(date +%T) $c"; [ -n "$c" ] && [ "$c" != "cena=Quarto" ] && [ "$c" != "cena=Abertura" ] && return 0; sleep 8; done; return 1; }

if ! curl -fsS -m 5 -o /dev/null http://127.0.0.1:17380/healthcheck; then
  etapa "0 servidor local desligado: religo (ligar_local.sh da T3) e crio as contas (contas.js criar)"
  S3="$TOOLS/pedidos_2026-12-12b/t3_lobby/servidor"; (cd "$S3" && nohup bash ligar_local.sh > "$TT/ligar_local.log" 2>&1 &)
  for k in $(seq 1 40); do curl -fsS -m 2 -o /dev/null http://127.0.0.1:17380/healthcheck 2>/dev/null && break; sleep 3; done
  curl -fsS -m 5 -o /dev/null http://127.0.0.1:17380/healthcheck || { echo "SERVIDOR LOCAL NÃO LIGOU"; exit 1; }
  (cd "$S3" && timeout 120 node contas.js criar | tail -1)
fi
node "$TT/online/conta_nova.js" bilhete_eu > /dev/null 2>&1 || { etapa "0b contas do Eu não existem neste banco: contas.js criar"; (cd "$TOOLS/pedidos_2026-12-12b/t3_lobby/servidor" && timeout 120 node contas.js criar | tail -1); }
[ "${3:-}" = "s1" ] && { cp "$TT/saves_teste/s1_real_cap01_1.2.json" "$SV/jogador.json"; echo "save s1 no jogador.json (história)"; }
[ "$QUEM" = "novo" ] && node "$TT/online/conta_nova.js" novo
rs t3_abrir_ab.cs
etapa "1 Play na Abertura"
rs sem_gravar.cs; rs play_on.cs; espera_play || exit 1; T0=$(date +%s); rs fundo_on.cs
etapa "2 lobby: bilhete novo (vale 60 s) e conexão"
sleep 8; B=$(bilhete); (cd "$TOOLS" && sed "s#@ARG@#$B#" ue/rs/t3_teste_on.cs > ue/rs/t07_teste_on.cs); rs t07_teste_on.cs
clicar "Tentar de novo"; sleep 12; foto ${P}_01_lobby
etapa "3 Entrar no mundo -> Quarto"
clicar entrar
espera_cena Quarto 60 || { etapa "3b ainda sem Quarto: Entrar de novo"; clicar "Tentar de novo"; sleep 5; clicar entrar; espera_cena Quarto 60 || { echo "FALHOU: não chegou ao Quarto"; }; }
sleep 4; rs t07_cidade.cs
etapa "4 porta do quarto (E de verdade)"
tecla "0.2 mouseL"; sleep 1; porta ir; sleep 2; foto ${P}_02_quarto_porta; tecla "0.3 E"
if espera_cidade 20; then echo "porta pelo E: ok"; else c=$(cena); if [ "$c" = "cena=Quarto" ]; then etapa "4b o E não pegou: aciono a porta pelo mesmo aoInteragir"; porta ir; porta acionar; fi; fi
etapa "5 cidade (calçada da G131)"
espera_cidade 120 || echo "FALHOU: não chegou à cidade ($(cena))"
for k in 1 2 3 4 5 6; do r=$(rs t07_digo.cs); echo "$r"; echo "$r" | grep -q "tela=Jogo" && break; sleep 8; done
sleep 5; tecla "0.2 mouseL"; sleep 2; foto ${P}_03_cidade; rs t07_cidade.cs; tempo
etapa "6 Praça do Vento: o Digo"
(cd "$TOOLS" && bash tel.sh "pos 735;0.4;36"); sleep 4
for k in $(seq 1 8); do r=$(rs t07_digo.cs); echo "$r"; echo "$r" | grep -q "digo=(77[0-9]\|digo=(78[0-9]" && break; (cd "$TOOLS" && bash tel.sh "pos 735;0.4;36") >/dev/null; sleep 5; done
rs t07_frente_digo.cs; tecla "0.2 mouseL"; bal; foto ${P}_04_digo_saudacao; bal; sleep 2; bal; foto ${P}_05_digo_fala; bal; rs t07_falando.cs; rs t07_digo.cs; tempo
etapa "7 mapa: diárias e M01"
tecla "0.3 M"; sleep 3; foto ${P}_06_mapa_diarias_m01; tecla "0.3 M"
tail -n +$INI "$L" | grep -a -E "\[Historia\]|\[Prologo\]|cap01|TutorialDigo|DesafioDigo|Hall com o Digo|NullReference|Exception|Missing script|referenced script" | sort | uniq -c | head -20 > "$LOG"
tail -n +$INI "$L" | grep -a "\[DigoPraca\]\|\[Quarto\]\|\[Save\] online\|\[EntradaOnline\]" | head -8 >> "$LOG"; echo "log:"; cat "$LOG"
rs parar_play.cs; rs t3_teste_off.cs; tempo
