#!/bin/bash
# T26 b30 — RODADA CURTA: só a 2ª medida do custo de física das molduras de janela (b30_custo/t26_molduras_custo2.cs).
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b30"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b30_custo/rodada_b30.sh"
#   opções: --seco                    só imprime os comandos (as conferências de leitura rodam; nada é gravado, o Unity não é tocado)
#           --unity-aberto-em-play    para ser chamada por OUTRA rodada que já está no Play, na Vila, em modo leve: não abre, não entra
#                                     no Play, não teleporta, não sai e não fecha — só mede, espera a linha final e copia o resultado.
#                                     A trava tem de conter RODADA_b30 ou o texto de --dono (o nome da rodada que chama).
#           --dono TEXTO              (só com --unity-aberto-em-play) texto que a trava pode conter no lugar de RODADA_b30
#           --ensaio ARQ|nada         ENSAIO FORA DO UNITY com respostas gravadas: o Unity não é aberto nem chamado, nada do projeto é
#                                     lido ou gravado, as saídas vão para uma pasta temporária nova. As respostas do rs.sh são as reais
#                                     de 25/11 (rodada_b30_console.txt); a "medição" é o arquivo ARQ (um molduras_custo2.txt gravado)
#                                     copiado 2 s depois do INICIADA_OK; "nada" = a linha final nunca chega. Ver ensaio.sh.
# REGRA DO SHELL (corrigida em 25/11 depois da rodada das 07:41): a medida só VALE (código 0) com as três coisas no arquivo:
#   "RESTAURADO: sim" + "MEDIU n pares" com n >= 6 + "CUSTO DAS MOLDURAS: <número> ...". Linha final "NÃO MEDIDO" (Play caiu,
#   conferência abortou, poucos pares) = código 1, com o motivo no resumo e o fim do Editor.log guardado em resultados/.
# O QUE FAZ (sem opção): confere (trava, .PARAR_MEMORIA/.janela_blender, save 5e2f, livre) -> abre o Unity -> Play (sem gravar) ->
#   play leve (b20/t26_play_leve.cs) -> Vila (rodar.sh "ir 4.84 52.04") -> rs t26_molduras_custo2.cs -> espera a linha
#   "CUSTO DAS MOLDURAS" em b30_custo/molduras_custo2.txt (até 62 s; a medição leva 47 a 50 s) -> copia o .txt e o .csv para
#   b30_custo/resultados/ -> sai do Play -> fecha o Unity pela janela -> confere o save. NÃO aplica nem desfaz nenhum patch: mede o
#   projeto como está. Sem a linha no prazo: rs t26_molduras_religar2.cs (religa colisores e o StreamingSetores).
# Funções e guardas copiadas de b25_fita/rodada_b25.sh (que rodou em 25/11 06:39).
TETO_TOTAL=420        # s do começo do script até entrar no fechamento
TETO_PLAY=340         # s de Play
ESPERA_CUSTO=62       # s de espera pela linha "CUSTO DAS MOLDURAS" (teto da medição 50 s + chamada)
RESERVA_CUSTO=70      # s que têm de sobrar (de Play e de total) para começar a medição
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity)
LIVRE_ABRIR=9         # GB livres mínimos para começar
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z") — o mesmo da medida de 25/11 06:42

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"; B="$PP/b30_custo"
RES="$B/resultados"; AND="$B/RODADA_b30_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SECO=0; JA_PLAY=0; DONO="RODADA_b30"; ENSAIO=0; ENS_ARQ=""; ENS_PLAY=0; PARES_MIN=6
USO="uso: rodada_b30.sh [--seco] [--unity-aberto-em-play [--dono TEXTO]] [--ensaio ARQ|nada]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;;
  --unity-aberto-em-play) JA_PLAY=1;;
  --dono) shift; [ -n "$1" ] || { echo "--dono pede um texto. $USO"; exit 2; }; DONO="$1";;
  --ensaio) shift; [ -n "$1" ] || { echo "--ensaio pede um arquivo ou 'nada'. $USO"; exit 2; }; ENSAIO=1; ENS_ARQ="$1";;
  *) echo "opção desconhecida: $1. $USO"; exit 2;;
esac; shift; done
[ "$DONO" = "RODADA_b30" ] || [ $JA_PLAY = 1 ] || { echo "--dono só vale com --unity-aberto-em-play. $USO"; exit 2; }
M="$B/molduras_custo2.txt"; MC="$B/molduras_custo2_quadros.csv"     # o que o t26_molduras_custo2.cs grava
if [ $ENSAIO = 1 ]; then
  [ $SECO = 0 ] || { echo "--seco e --ensaio não vão juntos. $USO"; exit 2; }
  [ "$ENS_ARQ" = nada ] || [ -f "$ENS_ARQ" ] || { echo "--ensaio: não achei $ENS_ARQ"; exit 2; }
  ENS_DIR=$(mktemp -d 2>/dev/null) || { echo "--ensaio: sem pasta temporária"; exit 2; }
  RES="$ENS_DIR/resultados"; AND="$ENS_DIR/andamento.txt"; M="$ENS_DIR/molduras_custo2.txt"; MC="$ENS_DIR/molduras_custo2_quadros.csv"; ESPERA_CUSTO=6
  echo "ENSAIO fora do Unity (respostas gravadas; medição = $ENS_ARQ); saídas em $ENS_DIR"
fi

T0=$(date +%s); PLAY_T0=0; PLAY_USADO=0; EM_PLAY=0; RESUMO=""; PEND=0
ABRIU=0; ABERTO=0; EM_F=0; MUDO=0
MUDO_MAX=3            # tantas chamadas seguidas sem resposta = Unity travado: vai para o fechamento
FLAG_E="$RES/estouro_$$.flag"; FLAG_T="$RES/teto_$$.flag"
GRAVA=1; [ $SECO = 1 ] && GRAVA=0     # GRAVA=0: nada em andamento/resultados

agora() { echo $(( $(date +%s) - T0 )); }
resta() { echo $(( TETO_TOTAL - $(agora) )); }
play_gasto() { local g=$PLAY_USADO; [ $EM_PLAY = 1 ] && g=$(( g + $(date +%s) - PLAY_T0 )); echo $g; }
resta_play() { echo $(( TETO_PLAY - $(play_gasto) )); }
log() { local l="[$(date '+%d/%m %H:%M:%S') +$(agora)s] $*"; echo "$l"; [ $GRAVA = 1 ] && echo "$l" >> "$AND"; return 0; }
nota() { RESUMO="$RESUMO
  - $*"; log "NOTA: $*"; }
x() { if [ $SECO = 1 ]; then echo "    + $*"; return 0; fi; "$@"; }
dorme() { [ $SECO = 1 ] && return 0; [ $ENSAIO = 1 ] && return 0; local i; for i in $(seq 1 "$1"); do parou && return 1; sleep 1; done; return 0; }
vig() { tail -c 300 "$VIG" 2>/dev/null | tr -d '\000' | tail -1; }
livre() { vig | sed -n 's/.*livre=\([0-9,.]*\)GB.*/\1/p' | tr , .; }
menor_igual() { awk -v a="$1" -v b="$2" 'BEGIN{exit !(a != "" && a+0 <= b+0)}'; }
estouro() { [ -e "$FLAG_E" ]; }
parou() { [ $EM_F = 1 ] && return 1; [ -e "$FLAG_E" ] || [ -e "$FLAG_T" ] || [ $MUDO -ge $MUDO_MAX ]; }
rs_ensaio() {   # respostas REAIS da rodada de 25/11 07:41 (rodada_b30_console.txt), pelo nome do script
  case "$1" in
    *so_play.cs) RSO="\"result\":\"play=$( [ $ENS_PLAY = 1 ] && echo True || echo False) compilando=False\"";;
    *play_on.cs) ENS_PLAY=1; RSO='"result":"PLAY solicitado"';;
    *parar_play.cs) ENS_PLAY=0; RSO='"result":"stop"';;
    *db_entrar_cidade.cs) RSO='"result":"jogo=True"';;
    *db_modo_livre.cs) RSO='"result":"antes emPrologo=False EmMissao=False EmCena=False dialogo=True | depois livre=True caes=True fase=Livre"';;
    *t26_play_leve.cs) RSO='"result":"25/11/2026 07:44:16 PLAY LEVE: nível do streaming 0 -> 0; sem anel longe True; visão 50 m; médio 110 m; reservado pelo Unity 4597 MB |   desligado PipaVerse.TrafegoCidade em TrafegoCidade |   componentes desligados: 1 | "';;
    *t26_molduras_custo2.cs) RSO='"result":"INICIADA_OK guarnicoes=413 colisores_nossos=413 ligados=413 religados_de_antes=0 cenas=33 contador_cauda=False saida=b30_custo/molduras_custo2.txt"'
      echo "EM ANDAMENTO desde (ensaio)" > "$M"; [ "$ENS_ARQ" = nada ] || ( sleep 2; cp "$ENS_ARQ" "$M" ) & ;;
    *t26_molduras_religar2.cs) RSO='"result":"RELIGAR_OK colisores_nossos=413 religados=413 ligados=413 streaming=ja ligado"'; echo "    (ensaio) RESERVA CHAMADA: t26_molduras_religar2.cs";;
    *) RSO='"result":"ok (ensaio)"';;
  esac; MUDO=0
}
rs() {
  [ $ENSAIO = 1 ] && { rs_ensaio "$1"; return 0; }
  if [ $SECO = 1 ]; then echo "    + timeout $(( $2 + 40 )) bash tools/rs.sh \"$1\" $2"; RSO="SECO"; return 0; fi
  RSO=$(timeout $(( $2 + 40 )) bash "$T/rs.sh" "$1" "$2" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3 | cut -c1-600)
  if [ -z "$RSO" ]; then MUDO=$(( MUDO + 1 )); [ $MUDO = $MUDO_MAX ] && nota "UNITY SEM RESPOSTA em $MUDO_MAX chamadas seguidas (última: $1): vou para o fechamento"; else MUDO=0; fi
}
tem() { [ $SECO = 1 ] && return 0; echo "$RSO" | grep -q "$1"; }
unity_aberto() { [ $ENSAIO = 1 ] && { [ $ABERTO = 1 ]; return; }; [ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | measure).Count" 2>/dev/null | tr -d '\r')" != "0" ]; }
fechar_unity() {
  ABERTO=0; [ $ENSAIO = 1 ] && return 0
  x powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
}
abrir_unity() {
  if [ $SECO = 0 ] && unity_aberto; then log "Unity já estava aberto neste projeto: uso o que está (não confirmo -force-d3d11)"
  elif [ $ENSAIO = 1 ]; then log "(ensaio) o Unity NÃO é aberto"
  else log "abrindo o Unity -force-d3d11"; if [ $SECO = 1 ]; then echo "    + \"$UNITY\" -projectPath \"$R/PipaVerse-Unity63\" -force-d3d11 &"; else "$UNITY" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 & fi; fi
  ABRIU=1; local i
  for i in $(seq 1 30); do MUDO=0; dorme 6 || return 1; rs so_play.cs 20; tem "compilando=False" && break; done; MUDO=0
  tem "compilando=False" || { nota "Unity NÃO ficou pronto (30 tentativas) ($RSO)"; return 1; }
  local n=0; [ $SECO = 1 ] || [ $ENSAIO = 1 ] || n=$(grep -c "error CS" "$EDLOG" 2>/dev/null); n=${n:-0}
  log "Unity pronto ($RSO), 'error CS' no Editor.log: $n | $(vig)"
  [ "$n" = "0" ] || { nota "há $n 'error CS' no Editor.log: não sigo ($(grep -m1 "error CS" "$EDLOG" 2>/dev/null | cut -c1-240))"; return 1; }
  ABERTO=1
}
entrar_play() {   # modelo: tools/pedidos_2026-11-19/t23_chao_unity/rodada.sh (Continuar sem gravar, save do Eduardo no lugar)
  estouro && { log "ESTOURO: não entro em Play"; return 1; }
  local i; log "entrando no Play (sem gravar) | $(vig)"
  rs sem_gravar.cs 30; rs play_on.cs 30; PLAY_T0=$(date +%s); EM_PLAY=1
  for i in $(seq 1 24); do dorme 5 || return 1; rs so_play.cs 20; tem "play=True" && break; done
  tem "play=True" || { nota "não entrou em Play ($RSO)"; return 1; }
  rs fundo_on.cs 30; dorme 3 || return 1
  for i in $(seq 1 20); do rs db_entrar_cidade.cs 40; tem "jogo=True" && break; dorme 8 || return 1; done
  tem "jogo=True" || { nota "não entrou na cidade ($RSO)"; return 1; }
  dorme 15 || return 1; rs continuar_sem_gravar.cs 40; dorme 20 || return 1; rs fundo_on.cs 30; rs db_modo_livre.cs 40; dorme 8 || return 1; rs db_modo_livre.cs 40; dorme 4 || return 1
  log "no Play, cidade, modo livre ($RSO) | $(vig)"
}
sair_play() {
  [ $EM_PLAY = 1 ] || return 0; local i
  if [ $SECO = 0 ] && ! unity_aberto; then log "Unity já fechado (guarda): Play encerrado"; else
    rs parar_play.cs 40; for i in $(seq 1 8); do rs so_play.cs 20; tem "play=False" && break; [ $MUDO -ge $MUDO_MAX ] && break; [ $SECO = 1 ] || sleep 5; done
    tem "play=False" && log "saiu do Play: $RSO | $(vig)" || nota "NÃO CONFIRMEI a saída do Play ($RSO) — o fechamento fecha o Unity pela janela"; fi
  PLAY_USADO=$(( PLAY_USADO + $(date +%s) - PLAY_T0 )); EM_PLAY=0; log "Play somado: ${PLAY_USADO}s de ${TETO_PLAY}s"
}
ir_vila() { [ $ENSAIO = 1 ] && { echo "    (ensaio) rodar.sh \"$VILA\" não é chamado"; return 0; }; x bash "$PP/rodar.sh" "$VILA" 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + bash t26_pipa_parede/rodar.sh \"$VILA\" 60"; dorme 8; }
play_leve() { rs "$PPU/b20/t26_play_leve.cs" 30; log "play leve: $(echo "$RSO" | cut -c1-300)"; dorme 10; }
md5_de() { md5sum "$1" 2>/dev/null | cut -c1-32; }
save_ok() { [ $ENSAIO = 1 ] && return 0; cmp -s "$SAVE" "$SAVEC"; }
# o Editor.log é regravado quando a sessão seguinte abre o Unity (foi assim que se perdeu o de 25/11 07:41): guardar o fim dele já
guardar_log() { [ $ENSAIO = 1 ] && return 0; tail -n 1200 "$EDLOG" > "$RES/editor_log_fim_$(date +%H%M%S).txt" 2>/dev/null && log "fim do Editor.log guardado em resultados/ (1200 linhas)"; return 0; }

# ---------------------------------------------------------------- a medida
CUSTO_MEDIU=0
custo2() {
  log "== CUSTO DAS MOLDURAS, 2ª medida (8 pares ABBA de 2 x 2,5 s, streaming travado; jogador parado na Vila)"
  if [ $SECO = 1 ]; then
    echo "    (a medida só vale com RESTAURADO: sim + MEDIU n pares, n >= $PARES_MIN + linha final com número; senão código 1)"
    echo "    + mv b30_custo/molduras_custo2.txt b30_custo/molduras_custo2_quadros.csv -> b30_custo/resultados/*_anterior_HHMMSS (se existirem)"
    rs "$PPU/b30_custo/t26_molduras_custo2.cs" 60
    echo "    + espera a linha \"CUSTO DAS MOLDURAS\" em b30_custo/molduras_custo2.txt (até $ESPERA_CUSTO s)"
    echo "    + cp b30_custo/molduras_custo2.txt b30_custo/molduras_custo2_quadros.csv b30_custo/resultados/ ; registra no andamento as linhas MOLDURAS, RESTAURADO, STREAMING, DIFERENÇA, CAUDA REAL e CUSTO DAS MOLDURAS"
    echo "    (sem a linha no prazo, ou sem \"RESTAURADO: sim\": rs b30_custo/t26_molduras_religar2.cs 30)"
    return 0
  fi
  if [ $JA_PLAY = 0 ] && { [ "$(resta_play)" -lt $RESERVA_CUSTO ] || [ "$(resta)" -lt $RESERVA_CUSTO ]; }; then nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (sobram $(resta_play) s de Play e $(resta) s de total; preciso de $RESERVA_CUSTO)"; return 1; fi
  [ -e "$T/.PARAR_MEMORIA" ] && { nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (tools/.PARAR_MEMORIA existe)"; return 1; }
  local f l i np rest=0
  for f in "$M" "$MC"; do [ -f "$f" ] && { np=$(basename "$f"); mv "$f" "$RES/${np%.*}_anterior_$(date +%H%M%S).${np##*.}"; }; done
  rs "$PPU/b30_custo/t26_molduras_custo2.cs" 60; log "custo2: $(echo "$RSO" | cut -c1-300)"
  if ! tem "INICIADA_OK"; then nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (a chamada não armou: $(echo "$RSO" | cut -c1-200))"; return 1; fi
  for i in $(seq 1 $ESPERA_CUSTO); do grep -q "^CUSTO DAS MOLDURAS" "$M" 2>/dev/null && break; parou && break; sleep 1; done
  cp "$M" "$RES/molduras_custo2.txt" 2>/dev/null; cp "$MC" "$RES/molduras_custo2_quadros.csv" 2>/dev/null
  l=$(grep -m1 "^CUSTO DAS MOLDURAS" "$M" 2>/dev/null | tr -d '\r' | cut -c1-700)
  np=$(sed -n 's/^MEDIU \([0-9][0-9]*\) pares.*/\1/p' "$M" 2>/dev/null | head -1); np=${np:-0}
  grep -q "^RESTAURADO: sim" "$M" 2>/dev/null && rest=1
  grep "^MOLDURAS:\|^RESTAURADO:\|^STREAMING:\|^CONFERÊNCIA:\|^MEDIU \|^QUEM SAIU\|^DIFERENÇA\|^CUSTO a 60\|^CAUDA REAL\|^ATENÇÃO\|^par [0-9]* DESCARTADO" "$M" 2>/dev/null | tr -d '\r' | cut -c1-600 | while read -r f; do log "  $f"; done
  if [ -z "$l" ]; then nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (sem a linha final em $ESPERA_CUSTO s; 1ª linha do arquivo: $(head -1 "$M" 2>/dev/null | tr -d '\r' | cut -c1-120))"
  elif [ $rest = 1 ] && [ "$np" -ge $PARES_MIN ] && echo "$l" | grep -q "^CUSTO DAS MOLDURAS: -\?[0-9]"; then
    CUSTO_MEDIU=1; nota "MEDIU $np pares | $l"; guardar_log; return 0
  else nota "A MEDIDA NÃO VALE (pares válidos $np, mínimo $PARES_MIN; RESTAURADO: $( [ $rest = 1 ] && echo sim || echo 'NÃO CONFIRMADO')) | $l"; fi
  guardar_log
  [ $rest = 1 ] && return 1          # colisores e streaming já religados pelo próprio script: nada a fazer
  MUDO=0; rs "$PPU/b30_custo/t26_molduras_religar2.cs" 30; log "reserva (religar molduras e streaming): $(echo "$RSO" | cut -c1-200)"
  tem "RELIGAR_OK" || { PEND=1; nota "ATENÇÃO: não confirmei que os colisores das molduras e o StreamingSetores estão ligados ($(echo "$RSO" | cut -c1-160)) — sair do Play devolve tudo (é estado de Play; nenhuma cena é salva)"; }
  return 1
}

# ---------------------------------------------------------------- guarda (segundo plano): memória e teto total
guarda() {
  local l min=99
  while :; do
    sleep 5; l=$(livre); echo "$(date +%T) +$(agora)s $(vig)" >> "$RES/vigia_durante.txt"
    [ -n "$l" ] && menor_igual "$l" "$min" && { min=$l; echo "$l GB às $(date +%T): $(vig)" > "$RES/vigia_pico.txt"; }
    if [ ! -e "$FLAG_T" ] && [ "$(agora)" -ge "$TETO_TOTAL" ]; then echo "$(date +%T)" > "$FLAG_T"; echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: TETO de ${TETO_TOTAL}s — pulando para o fechamento" | tee -a "$AND"; fi
    if [ ! -e "$FLAG_E" ] && { [ -e "$T/.PARAR_MEMORIA" ] || menor_igual "$l" "$LIVRE_MIN"; }; then
      echo "$(date +%T) livre=$l" > "$FLAG_E"
      echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: ESTOURO (livre ${l} GB, .PARAR_MEMORIA $( [ -e "$T/.PARAR_MEMORIA" ] && echo existe || echo não )) — saindo do Play e fechando o Unity" | tee -a "$AND"
      timeout 70 bash "$T/rs.sh" parar_play.cs 30 > /dev/null 2>&1; fechar_unity
      echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: Unity fechado | $(vig)" | tee -a "$AND"
    fi
  done
}

# ---------------------------------------------------------------- conferências
[ $GRAVA = 1 ] && mkdir -p "$RES"
log "== RODADA_b30 início (só o custo das molduras, 2ª medida; teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')$( [ $JA_PLAY = 1 ] && echo ', Unity JÁ em Play: não abro, não fecho')) | vigia: $(vig)"
[ $JA_PLAY = 0 ] && log "estimativa (tempos medidos em 24 e 25/11): abrir/compilar 60 s + entrar no Play 99 s + play leve/Vila 25 s + custo2 ~52 s (chamada 3 s + setores 3 a 8 s + 8 pares de 5,5 s) + sair/fechar 20 s = ~256 s de ${TETO_TOTAL} s; Play ~185 s de ${TETO_PLAY} s"
falta=""
[ $ENSAIO = 1 ] ||
grep -q -F -e "RODADA_b30" -e "$DONO" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(head -1 "$T/.trava_unity/dono.txt" 2>/dev/null); tem de conter RODADA_b30$( [ "$DONO" != RODADA_b30 ] && echo " ou \"$DONO\""));"
[ $ENSAIO = 0 ] && [ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ $ENSAIO = 0 ] && [ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
for f in b30_custo/t26_molduras_custo2.cs b30_custo/t26_molduras_religar2.cs; do [ -f "$PP/$f" ] || falta="$falta falta $f;"; done
if [ $JA_PLAY = 0 ] && [ $ENSAIO = 0 ]; then
  save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
  l0=$(livre); menor_igual "$l0" "$LIVRE_ABRIR" && falta="$falta livre $l0 GB <= $LIVRE_ABRIR;"
  for f in rodar.sh b20/t26_play_leve.cs; do [ -f "$PP/$f" ] || falta="$falta falta $f;"; done
fi
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender$( [ $JA_PLAY = 0 ] && echo ", save 5e2f idêntico à cópia, livre ${l0} GB")"; fi

# ---------------------------------------------------------------- modo "Unity já em Play": só mede
if [ $JA_PLAY = 1 ]; then
  [ $ENSAIO = 1 ] && ENS_PLAY=1
  rs so_play.cs 20
  if tem "play=True"; then custo2
  else nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (--unity-aberto-em-play, mas o Unity não respondeu play=True: $(echo "$RSO" | cut -c1-160))"; PEND=1; fi
  [ $SECO = 1 ] || log "== RESUMO RODADA_b30 (Unity já em Play; fica como estava): total $(agora)s | custo das molduras: $( [ $CUSTO_MEDIU = 1 ] && echo "tem a linha (b30_custo/resultados/molduras_custo2.txt)" || echo "NÃO MEDIDO") | pendência: $( [ $PEND = 1 ] && echo SIM || echo não)$RESUMO"
  [ $SECO = 1 ] && exit 0
  [ $CUSTO_MEDIU = 1 ] && [ $PEND = 0 ] && exit 0; exit 1
fi

# ---------------------------------------------------------------- rodada inteira: abrir -> Play -> leve -> Vila -> custo2
QS_SUJO=0; [ $ENSAIO = 1 ] && QS_SUJO=1; [ $ENSAIO = 1 ] || git -C "$R" diff --quiet -- "$QS" || QS_SUJO=1     # já estava mudado antes de nós? então não é nosso para restaurar
if [ $SECO = 0 ] && [ $ENSAIO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi
if abrir_unity && entrar_play; then
  play_leve && ir_vila && custo2
fi

# ---------------------------------------------------------------- fechar (sempre): sai do Play, fecha o Unity, confere
EM_F=1; MUDO=0
log "== FECHAR$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela"; fechar_unity; }
if [ $SECO = 1 ]; then
  echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS   (só se estava limpo no começo; agora: $( [ $QS_SUJO = 1 ] && echo 'JÁ MUDADO, não restauraria' || echo limpo))"
  echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json"
else
  unity_aberto && { PEND=1; nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"; }
  if [ $QS_SUJO = 0 ]; then git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset mudou durante a rodada (play leve): restaurado com git checkout"; }
  elif [ $ENSAIO = 0 ]; then log "QualitySettings.asset já estava mudado antes da rodada: não mexi"; fi
  save_ok && log "save: idêntico à cópia 5e2f" || { PEND=1; nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""; }
  log "== RESUMO RODADA_b30: total $(agora)s, Play ${PLAY_USADO}s | custo das molduras: $( [ $CUSTO_MEDIU = 1 ] && echo "tem a linha (b30_custo/resultados/molduras_custo2.txt)" || echo "NÃO MEDIDO") | pendência: $( [ $PEND = 1 ] && echo SIM || echo não) | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  rm -f "$FLAG_E" "$FLAG_T"
fi
[ $PEND = 1 ] && exit 1
[ $SECO = 1 ] || [ $CUSTO_MEDIU = 1 ] || exit 1
exit 0
