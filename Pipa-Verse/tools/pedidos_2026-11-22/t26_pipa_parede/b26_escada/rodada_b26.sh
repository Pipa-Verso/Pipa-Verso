#!/bin/bash
# 25/11/2026 (T26 b26_escada) — RODADA CURTA DAS ESCADAS: só as etapas A, B, C e F do b21/rodada_b21.sh (copiadas; o original não
# foi editado), apontando para os scripts desta pasta (b26_escada/). NUNCA RODOU DE VERDADE: só `bash -n` e `--seco`.
#   bash tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/rodada_b26.sh [--seco] [--so-etapas B,C]
#   opções: --seco (só imprime os comandos, não executa nada)   --so-etapas A,B,C (F sempre roda)
#   etapas: A  Play leve + subida ANTES (sem caixas)            -> rodada_b26_resultados/escada_subida_antes.txt
#           B  fora do Play: aplica as caixas (b26_escada/t26_escada_colisor_aplicar.cs)   [só com o "antes" medido]
#           C  Play leve + subida DEPOIS + comparar.py           -> escada_subida_depois.txt, escada_comparacao.txt
#           F  fechar (sempre): sai do Play; SEM prova = desfaz as caixas; fecha o Unity se foi este script que abriu; confere
#              QualitySettings.asset e o save.
#   PADRÃO = B,C: o teto é de 7 min e duas entradas em Play (A e C) não cabem nele. Sem a etapa A o "antes" é o já medido em
#   25/11 00:10 sem caixas (rodada_b21_resultados/escada_subida_antes.txt, copiado para rodada_b26_resultados/ se lá não houver):
#   o comparar.py só usa as colunas DADO (engatou, alturas, tempos), que o teste novo grava iguais. Com --so-etapas A,B,C o "antes"
#   é medido de novo com o teste novo (e ganha o .csv de amostras), mas é provável que o teto corte antes da etapa C.
#   Trava: tools/.trava_unity/dono.txt tem de conter RODADA_b26 (os .cs de aplicar/desfazer aceitam T26 ou RODADA).
TETO_TOTAL=420        # s (7 min) do começo do script até entrar na etapa F
TETO_PLAY=330         # s (5,5 min) somados de Play
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity, não entra em Play de novo)
ESCADAS="4027,4086"   # ids de Resources/escadas_mao.json
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z")
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
B26="$PP/b26_escada"; PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b26_resultados"; AND="$P22/RODADA_b26_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
ANTES_B21="$P22/rodada_b21_resultados/escada_subida_antes.txt"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
GERADO="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"; QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SECO=0; ETAPAS="B,C"
USO="uso: rodada_b26.sh [--seco] [--so-etapas A,B,C]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;; --so-etapas) ETAPAS="$2"; shift;;
  *) echo "opção desconhecida: $1 ($USO)"; exit 2;; esac; shift; done
quer() { case ",$ETAPAS," in *",$1,"*) return 0;; esac; return 1; }

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; APLICADO=0; PROVA_ESCADA=0; RSO=""; RESUMO=""
ANTES_OK=0; ABRIU=0; ABERTO=0; EM_F=0; MUDO=0
MUDO_MAX=3            # tantas chamadas seguidas sem resposta = Unity travado: vai para o fechamento
FLAG_E="$RES/estouro_$$.flag"; FLAG_T="$RES/teto_$$.flag"
[ $SECO = 1 ] || mkdir -p "$RES"
agora() { echo $(( $(date +%s) - T0 )); }
resta() { echo $(( TETO_TOTAL - $(agora) )); }
play_gasto() { local g=$PLAY_USADO; [ $EM_PLAY = 1 ] && g=$(( g + $(date +%s) - PLAY_T0 )); echo $g; }
resta_play() { echo $(( TETO_PLAY - $(play_gasto) )); }
log() { local l="[$(date '+%d/%m %H:%M:%S') +$(agora)s] $*"; echo "$l"; [ $SECO = 1 ] || echo "$l" >> "$AND"; }
nota() { RESUMO="$RESUMO
  - $*"; log "$*"; }
x() { if [ $SECO = 1 ]; then echo "    + $*"; return 0; fi; "$@"; }
dorme() { [ $SECO = 1 ] && return 0; local i; for i in $(seq 1 "$1"); do parou && return 1; sleep 1; done; return 0; }
vig() { tail -c 300 "$VIG" 2>/dev/null | tr -d '\000' | tail -1; }
livre() { vig | sed -n 's/.*livre=\([0-9,.]*\)GB.*/\1/p' | tr , .; }
menor_igual() { awk -v a="$1" -v b="$2" 'BEGIN{exit !(a != "" && a+0 <= b+0)}'; }
estouro() { [ -e "$FLAG_E" ]; }
parou() { [ $EM_F = 1 ] && return 1; [ -e "$FLAG_E" ] || [ -e "$FLAG_T" ] || [ $MUDO -ge $MUDO_MAX ]; }
# rs <arquivo (nome em tools/ue/rs, ou caminho começando com /d/)> <timeout_s>  -> resultado em RSO
rs() {
  if [ $SECO = 1 ]; then echo "    + timeout $(( $2 + 40 )) bash tools/rs.sh \"$1\" $2"; RSO="SECO"; return 0; fi
  RSO=$(timeout $(( $2 + 40 )) bash "$T/rs.sh" "$1" "$2" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3 | cut -c1-600)
  if [ -z "$RSO" ]; then MUDO=$(( MUDO + 1 )); [ $MUDO = $MUDO_MAX ] && nota "UNITY SEM RESPOSTA em $MUDO_MAX chamadas seguidas (última: $1): vou para o fechamento"; else MUDO=0; fi
}
tem() { [ $SECO = 1 ] && return 0; echo "$RSO" | grep -q "$1"; }
unity_aberto() { [ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | measure).Count" 2>/dev/null | tr -d '\r')" != "0" ]; }
fechar_unity() {
  ABERTO=0
  x powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
}
abrir_unity() {
  if [ $SECO = 0 ] && unity_aberto; then log "Unity já estava aberto neste projeto: uso o que está (não confirmo -force-d3d11) e NÃO o fecho no fim"
  else log "abrindo o Unity -force-d3d11"; ABRIU=1; if [ $SECO = 1 ]; then echo "    + \"$UNITY\" -projectPath \"$R/PipaVerse-Unity63\" -force-d3d11 &"; else "$UNITY" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 & fi; fi
  local i
  for i in $(seq 1 30); do MUDO=0; dorme 6 || return 1; rs so_play.cs 20; tem "compilando=False" && break; done; MUDO=0
  tem "compilando=False" || { nota "Unity NÃO ficou pronto (30 tentativas) ($RSO)"; return 1; }
  local n=0; [ $SECO = 1 ] || n=$(grep -c "error CS" "$EDLOG" 2>/dev/null); n=${n:-0}
  log "Unity pronto ($RSO), 'error CS' no Editor.log: $n | $(vig)"
  [ "$n" = "0" ] || { nota "há $n 'error CS' no Editor.log: não sigo"; return 1; }
  ABERTO=1
}
entrar_play() {   # igual ao b21/rodada_b21.sh (Continuar sem gravar, save do Eduardo no lugar)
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
ir_vila() { x bash "$PP/rodar.sh" "$VILA" 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + bash t26_pipa_parede/rodar.sh \"$VILA\" 60"; dorme 8; }
play_leve() { rs "$PPU/b20/t26_play_leve.cs" 30; log "play leve: $(echo "$RSO" | cut -c1-300)"; dorme 10; }
subida() {   # $1 = antes | depois  -> $RES/escada_subida_$1.txt e _amostras.csv ; devolve 0 se o script terminou (FIM)
  local i ok=1
  if [ $SECO = 1 ]; then echo "    + sed \"s#@ARG@#$1 $ESCADAS#\" b26_escada/t26_escada_subida.cs > b26_escada/_r_escada_subida.cs"; else
    sed "s#@ARG@#$1 $ESCADAS#" "$B26/t26_escada_subida.cs" > "$B26/_r_escada_subida.cs"; : > "$B26/escada_subida_estado.txt"; fi
  rs "$PPU/b26_escada/_r_escada_subida.cs" 60; log "subida $1: $RSO"
  [ $SECO = 1 ] && { echo "    + (espera até 150 s por FIM em b26_escada/escada_subida_estado.txt; copia b26_escada/escada_subida_$1.txt e escada_subida_$1_amostras.csv para rodada_b26_resultados/)"; return 0; }
  for i in $(seq 1 50); do grep -q " FIM " "$B26/escada_subida_estado.txt" 2>/dev/null && { ok=0; break; }; parou && break; sleep 3; done
  cp "$B26/escada_subida_$1.txt" "$RES/escada_subida_$1.txt" 2>/dev/null
  cp "$B26/escada_subida_$1_amostras.csv" "$RES/escada_subida_$1_amostras.csv" 2>/dev/null
  log "subida $1: $( [ $ok = 0 ] && echo terminou || echo 'NÃO TERMINOU (sem FIM)') — $(tail -1 "$B26/escada_subida_estado.txt" 2>/dev/null)"
  grep "^escada " "$B26/escada_subida_$1.txt" 2>/dev/null | cut -c1-900 | while read -r l; do log "  $l"; done
  [ $ok = 0 ] && [ "$(grep -c '^DADO;'"$1"';[0-9]' "$B26/escada_subida_$1.txt" 2>/dev/null)" -ge 1 ]
}
caixas_no_disco() { grep -rl --include=*.unity "T26_ColisorEscada" "$GERADO" 2>/dev/null | wc -l | tr -d ' '; }
desfazer_escadas() {
  log "DESFAZENDO os colisores das escadas (fora do Play)"
  rs "$PPU/b26_escada/t26_escada_colisor_desfazer.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"
  local n; n=$( [ $SECO = 1 ] && echo 0 || caixas_no_disco )
  if [ "$n" = "0" ]; then nota "colisores das escadas DESFEITOS: 0 cenas com T26_ColisorEscada no disco"; APLICADO=0
  else nota "PENDENTE: $n cenas ainda têm T26_ColisorEscada no disco (cópias de antes em rodada_b26_resultados/cenas_escada_antes/)"; fi
}
md5_de() { md5sum "$1" 2>/dev/null | cut -c1-32; }
save_ok() { cmp -s "$SAVE" "$SAVEC" && [ "$(md5_de "$SAVE")" = "$MD5_SAVE" ]; }

# ---------------------------------------------------------------- guarda (segundo plano): memória e teto total
guarda() {
  local l min=99
  while :; do
    sleep 5; l=$(livre); echo "$(date +%T) +$(agora)s $(vig)" >> "$RES/vigia_durante.txt"
    [ -n "$l" ] && menor_igual "$l" "$min" && { min=$l; echo "$l GB às $(date +%T): $(vig)" > "$RES/vigia_pico.txt"; }
    if [ ! -e "$FLAG_T" ] && [ "$(agora)" -ge "$TETO_TOTAL" ]; then echo "$(date +%T)" > "$FLAG_T"; echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: TETO de ${TETO_TOTAL}s — pulando para F" | tee -a "$AND"; fi
    if [ ! -e "$FLAG_E" ] && { [ -e "$T/.PARAR_MEMORIA" ] || menor_igual "$l" "$LIVRE_MIN"; }; then
      echo "$(date +%T) livre=$l" > "$FLAG_E"
      echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: ESTOURO (livre ${l} GB, .PARAR_MEMORIA $( [ -e "$T/.PARAR_MEMORIA" ] && echo existe || echo não )) — saindo do Play e fechando o Unity" | tee -a "$AND"
      timeout 70 bash "$T/rs.sh" parar_play.cs 30 > /dev/null 2>&1; fechar_unity
      echo "[$(date '+%d/%m %H:%M:%S')] GUARDA: Unity fechado | $(vig)" | tee -a "$AND"
    fi
  done
}

# ---------------------------------------------------------------- conferências antes de abrir
log "== RODADA_b26 início (etapas $ETAPAS + F, teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
falta=""
grep -q "RODADA_b26" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null | head -1));"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_MIN" && falta="$falta livre $l0 GB <= $LIVRE_MIN;"
[ -f "$B26/t26_escada_subida.cs" ] && [ -f "$B26/t26_escada_colisor_aplicar.cs" ] && [ -f "$B26/t26_escada_colisor_desfazer.cs" ] && [ -f "$B26/comparar.py" ] && [ -f "$PP/b20/t26_play_leve.cs" ] || falta="$falta falta script;"
quer A || [ -s "$RES/escada_subida_antes.txt" ] || [ -s "$ANTES_B21" ] || falta="$falta sem a etapa A e sem 'antes' medido (nem em rodada_b26_resultados nem em rodada_b21_resultados);"
nd=$(caixas_no_disco); [ "$nd" != "0" ] && falta="$falta já há $nd cenas com T26_ColisorEscada no disco (desfazer antes: b26_escada/t26_escada_colisor_desfazer.cs);"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB, 0 colisores de escada no disco"; fi
if [ $SECO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

ABC_OK=0
if ! parou && abrir_unity; then ABC_OK=1; fi
# ---------------------------------------------------------------- A: play leve + subida "antes" (opcional)
if quer A && [ $ABC_OK = 1 ] && ! parou; then
  log "== ETAPA A: play leve + subida ANTES (sem caixas)"
  if entrar_play; then
    ir_vila; log "jogador na Vila ($VILA)"; play_leve
    if ! parou && [ "$(resta_play)" -ge 100 ] && [ "$(resta)" -ge 150 ]; then subida antes && ANTES_OK=1
    else nota "subida ANTES não rodou (resta $(resta)s total, $(resta_play)s de Play, parou=$(parou && echo sim || echo não))"; fi
  fi
  sair_play
fi
[ $SECO = 1 ] && ANTES_OK=1
if quer B && ! quer A; then
  if [ $SECO = 0 ] && [ ! -s "$RES/escada_subida_antes.txt" ] && [ -s "$ANTES_B21" ]; then cp "$ANTES_B21" "$RES/escada_subida_antes.txt" && log "ANTES copiado de rodada_b21_resultados/escada_subida_antes.txt (medido 25/11 00:10, sem caixas, com o teste do b21)"; fi
  [ $SECO = 1 ] && echo "    + cp -n rodada_b21_resultados/escada_subida_antes.txt rodada_b26_resultados/escada_subida_antes.txt   (só se lá não houver)"
  if [ -s "$RES/escada_subida_antes.txt" ]; then ANTES_OK=1; log "usando o ANTES já medido em rodada_b26_resultados/escada_subida_antes.txt"; fi
fi

# ---------------------------------------------------------------- B: aplica os colisores (só com o ANTES medido e tempo para o DEPOIS)
if quer B && [ $ABC_OK = 1 ] && ! parou; then
  if [ $ANTES_OK = 1 ] && [ "$(resta)" -ge 240 ] && [ "$(resta_play)" -ge 190 ]; then
    log "== ETAPA B: aplicar os colisores das escadas (fora do Play)"
    rs "$PPU/b26_escada/t26_escada_colisor_aplicar.cs" 240; APLICADO=1
    log "  $(echo "$RSO" | cut -c1-500)"; log "  cenas com T26_ColisorEscada no disco: $( [ $SECO = 1 ] && echo '(seco)' || caixas_no_disco)"
  else nota "ETAPA B não rodou: antes medido=$ANTES_OK, resta $(resta)s total e $(resta_play)s de Play (precisa 240/190). Nada aplicado."; fi
fi

# ---------------------------------------------------------------- C: subida "depois" e comparação
if quer C && [ $APLICADO = 1 ] && ! parou; then
  log "== ETAPA C: subida DEPOIS (Play leve) e comparação"
  if entrar_play; then
    quer A || { ir_vila; log "jogador na Vila ($VILA)"; }
    play_leve
    if ! parou && subida depois; then
      if [ $SECO = 1 ]; then echo "    + python b26_escada/comparar.py rodada_b26_resultados/escada_subida_antes.txt rodada_b26_resultados/escada_subida_depois.txt"; PROVA_ESCADA=1
      else c=$(python "$B26/comparar.py" "$RES/escada_subida_antes.txt" "$RES/escada_subida_depois.txt" 2>&1); cr=$?; echo "$c" > "$RES/escada_comparacao.txt"
        echo "$c" | cut -c1-500 | while read -r l; do log "  $l"; done
        [ $cr = 0 ] && PROVA_ESCADA=1; fi
    fi
  fi
  sair_play
  [ $PROVA_ESCADA = 1 ] && nota "ESCADAS: depois = antes e PASSOU (folga >= 2 cm em todo o trajeto) — colisores FICAM aplicados (decisão final do coordenador)" || nota "ESCADAS: sem prova (diferente, não passou ou não mediu) — desfazer na etapa F"
fi

# ---------------------------------------------------------------- F: fechar (sempre)
EM_F=1; MUDO=0
log "== ETAPA F: fechar$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
if [ $APLICADO = 1 ] && [ $PROVA_ESCADA != 1 ]; then
  if [ $SECO = 0 ] && ! unity_aberto; then   # a guarda fechou o Unity: só reabre (sem Play) se a memória deixar
    if [ ! -e "$T/.PARAR_MEMORIA" ] && ! menor_igual "$(livre)" "$LIVRE_MIN"; then abrir_unity && desfazer_escadas
    else nota "PENDENTE GRAVE: colisores das escadas APLICADOS SEM PROVA e sem memória para reabrir o Unity. Desfazer depois, com o Unity aberto e fora do Play: bash tools/rs.sh \"$PPU/b26_escada/t26_escada_colisor_desfazer.cs\" 240"; fi
  else desfazer_escadas; fi
fi
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela (foi esta rodada que abriu)"; fechar_unity; }
if [ $SECO = 1 ]; then echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json"
else
  [ $ABRIU = 1 ] && unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""
  nd=$(caixas_no_disco)
  log "== RESUMO RODADA_b26: total $(agora)s, Play ${PLAY_USADO}s | subida antes: $( [ $ANTES_OK = 1 ] && echo sim || echo NÃO) | colisores de escada no disco: $nd cenas ($( [ $PROVA_ESCADA = 1 ] && echo 'COM prova' || echo 'sem prova')) | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (escada_subida_antes/depois.txt, escada_subida_<modo>_amostras.csv, escada_comparacao.txt, t26_escada_colisor_aplicar_saida.txt, cenas_escada_antes/, vigia_durante.txt)"
  rm -f "$FLAG_E" "$FLAG_T"
fi
exit 0
