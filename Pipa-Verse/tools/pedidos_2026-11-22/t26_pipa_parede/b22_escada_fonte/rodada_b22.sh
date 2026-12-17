#!/bin/bash
# 24/11/2026 (T26 b22) — COLISORES DAS ESCADAS NA CENA-FONTE + NAS Perto_*, COM PROVA DE SUBIDA, EM UM COMANDO. Molde: b21/rodada_b21.sh.
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b22"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b22_escada_fonte/rodada_b22.sh"
#   opções: --seco (só imprime os comandos, não executa nada)   --so-etapas A,B,C (F sempre roda)
# Etapas:  A  Play: subida das escadas "antes" (b21/t26_escada_subida.cs, sem colisor nenhum no disco); sai do Play
#          B  fora do Play, Unity REINICIADO e livre >= LIVRE_FONTE: grava as caixas na FONTE (t26_escada_fonte_aplicar.cs) e, só se
#             a fonte gravou, nas Perto_* (b20_escada/t26_escada_colisor_aplicar.cs). Reinicia o Unity de novo (a fonte aberta o deixa em ~10 GB).
#          C  Play: subida "depois". PROVA = terminou + caixas > 0 e menor distância cápsula x caixa > 0 em TODAS as escadas +
#             comparar.py igual ao "antes". Com prova os colisores FICAM (fonte e Perto_*); sem prova a etapa F desfaz os dois.
#          F  sai do Play; desfaz o que ficou sem prova e confere 0 no disco (fonte e Gerado); fecha o Unity pela janela;
#             QualitySettings; cmp do save; md5; resumo
# Vale nos DOIS modos de Play do editor (cidade inteira pela fonte, ou núcleo + setores depois da geração): o teste acha as caixas
# com FindObjectsByType<BoxCollider> em TODAS as cenas carregadas e as escadas por Resources/escadas_mao.json — não depende de qual
# cena está carregada. O andamento registra qual modo foi (cenas carregadas não são lidas aqui; ver PROVA.txt item 7).
# Não mata processo; não apaga pasta; não grava o save. A guarda (livre <= LIVRE_MIN ou .PARAR_MEMORIA) sai do Play e fecha o Unity
# pela janela; cada gravação da fonte é UMA chamada síncrona que salva ou descarta sozinha, então o fechamento nunca pega a cena suja.
TETO_TOTAL=1500       # s (25 min) do começo do script até entrar na etapa F (F com desfazer da fonte: até +11 min)
TETO_PLAY=600         # s (10 min) somados de Play
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity, não entra em Play de novo)
LIVRE_FONTE=15        # GB livres mínimos, com o Unity recém-aberto, para abrir a fonte (o script .cs recusa abaixo de 14; +1 de margem
                      #   para a guarda de 6,5 não disparar: abrir a fonte custa ~7,7 GB — 9,9 do Unity + 1,6 dos auxiliares - 3,8 ocioso)
T_FONTE=900           # s de timeout da chamada que abre e grava a fonte (outra sessão: abrir 3 min + aplicar e gravar 5 min)
T_PERTO=240           # s de timeout do aplicar/desfazer das Perto_* (b21 mediu 31 s e 13 s)
ESCADAS="4027,4086"   # ids de Resources/escadas_mao.json
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
B21="$PP/b21"; B22="$PP/b22_escada_fonte"; PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b22_resultados"; AND="$P22/RODADA_b22_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
GERADO="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"; FONTE="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SECO=0; ETAPAS="A,B,C"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;; --so-etapas) ETAPAS="$2"; shift;;
  *) echo "opção desconhecida: $1 (uso: rodada_b22.sh [--seco] [--so-etapas A,B,C])"; exit 2;; esac; shift; done
quer() { case ",$ETAPAS," in *",$1,"*) return 0;; esac; return 1; }

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; AP_FONTE=0; AP_PERTO=0; PROVA_ESCADA=0; RSO=""; RESUMO=""
ANTES_OK=0; ABRIU=0; EM_F=0; MUDO=0   # MUDO = chamadas seguidas ao Unity sem resposta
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
menor() { awk -v a="$1" -v b="$2" 'BEGIN{exit !(a == "" || a+0 < b+0)}'; }   # sem leitura = conta como menor (não arrisca)
estouro() { [ -e "$FLAG_E" ]; }
parou() { [ $EM_F = 1 ] && return 1; [ -e "$FLAG_E" ] || [ -e "$FLAG_T" ] || [ $MUDO -ge $MUDO_MAX ]; }
# rs <arquivo (nome em tools/ue/rs, ou caminho começando com /d/)> <timeout_s>  -> resultado em RSO
rs() {
  if [ $SECO = 1 ]; then echo "    + timeout $(( $2 + 40 )) bash tools/rs.sh \"$1\" $2"; RSO="SECO"; return 0; fi
  RSO=$(timeout $(( $2 + 40 )) bash "$T/rs.sh" "$1" "$2" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3 | cut -c1-1200)
  if [ -z "$RSO" ]; then MUDO=$(( MUDO + 1 )); [ $MUDO = $MUDO_MAX ] && nota "UNITY SEM RESPOSTA em $MUDO_MAX chamadas seguidas (última: $1): vou para o fechamento"; else MUDO=0; fi
}
tem() { [ $SECO = 1 ] && return 0; echo "$RSO" | grep -q "$1"; }
unity_aberto() { [ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | measure).Count" 2>/dev/null | tr -d '\r')" != "0" ]; }
fechar_unity() {
  x powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
}
abrir_unity() {
  if [ $SECO = 0 ] && unity_aberto; then log "Unity já estava aberto neste projeto: uso o que está (não confirmo -force-d3d11)"
  else log "abrindo o Unity -force-d3d11"; if [ $SECO = 1 ]; then echo "    + \"$UNITY\" -projectPath \"$R/PipaVerse-Unity63\" -force-d3d11 &"; else "$UNITY" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 & fi; fi
  ABRIU=1; local i
  for i in $(seq 1 40); do MUDO=0; dorme 6 || return 1; rs so_play.cs 20; tem "compilando=False" && break; done; MUDO=0
  tem "compilando=False" || { nota "Unity NÃO ficou pronto (40 tentativas) ($RSO)"; return 1; }
  local n=0; [ $SECO = 1 ] || n=$(grep -c "error CS" "$EDLOG" 2>/dev/null); n=${n:-0}
  log "Unity pronto ($RSO), 'error CS' no Editor.log: $n | $(vig)"
  [ "$n" = "0" ] || { nota "há $n 'error CS' no Editor.log: não sigo"; return 1; }
}
# fecha pela janela e abre de novo (devolve a memória da fonte/do Play). No fechamento (EM_F) não é interrompido pelo teto.
reiniciar_unity() {
  log "reiniciando o Unity ($1) | $(vig)"; fechar_unity
  if [ $SECO = 0 ]; then local i; for i in $(seq 1 10); do unity_aberto || break; sleep 3; done
    unity_aberto && { nota "o Unity NÃO fechou pela janela (reinício $1): não sigo com ele cheio"; return 1; }; sleep 8; fi
  abrir_unity
}
entrar_play() {   # modelo: b21/rodada_b21.sh (Continuar sem gravar, save do Eduardo no lugar)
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
play_leve() { rs "$PPU/b20/t26_play_leve.cs" 30; log "play leve: $(echo "$RSO" | cut -c1-300)"; dorme 10; }
subida() {   # $1 = antes | depois  -> $RES/escada_subida_$1.txt ; devolve 0 se o script terminou (FIM) e mediu ao menos 1 escada
  # o script é o do b21, sem mudança de lógica: o sed troca o argumento, a pasta de saída (b21/ -> b22_escada_fonte/) e o prefixo das fotos
  local i ok=1
  if [ $SECO = 1 ]; then echo "    + sed (ARG=\"$1 $ESCADAS\", saída em b22_escada_fonte/, fotos b22_) b21/t26_escada_subida.cs > b22_escada_fonte/_r_escada_subida.cs"; else
    sed -e "s#@ARG@#$1 $ESCADAS#" -e 's#t26_pipa_parede/b21/"#t26_pipa_parede/b22_escada_fonte/"#' -e 's#\$"b21_{modo}#$"b22_{modo}#' "$B21/t26_escada_subida.cs" > "$B22/_r_escada_subida.cs"
    grep -q 'const string DIR = ".*b22_escada_fonte/"' "$B22/_r_escada_subida.cs" || { nota "subida $1: o sed não trocou a pasta de saída — não rodo"; return 1; }
    : > "$B22/escada_subida_estado.txt"; fi
  rs "$PPU/b22_escada_fonte/_r_escada_subida.cs" 60; log "subida $1: $RSO"
  [ $SECO = 1 ] && { echo "    + (espera até 150 s por FIM em b22_escada_fonte/escada_subida_estado.txt; copia escada_subida_$1.txt para rodada_b22_resultados/)"; return 0; }
  for i in $(seq 1 50); do grep -q " FIM " "$B22/escada_subida_estado.txt" 2>/dev/null && { ok=0; break; }; parou && break; sleep 3; done
  cp "$B22/escada_subida_$1.txt" "$RES/escada_subida_$1.txt" 2>/dev/null
  log "subida $1: $( [ $ok = 0 ] && echo terminou || echo 'NÃO TERMINOU (sem FIM)') — $(tail -1 "$B22/escada_subida_estado.txt" 2>/dev/null)"
  grep "^escada " "$B22/escada_subida_$1.txt" 2>/dev/null | cut -c1-400 | while read -r l; do log "  $l"; done
  [ $ok = 0 ] && [ "$(grep -c '^DADO;'"$1"';[0-9]' "$B22/escada_subida_$1.txt" 2>/dev/null)" -ge 1 ]
}
# DADO;modo;id;engatou;alt_ini;alt_max;laje;t_sub;saiu;desceu;t_desc;menor_distancia(12);caixas(13);PASSOU(14)
caixas_ok() { awk -F';' '$1=="DADO" && $3 ~ /^[0-9]+$/ { n++; if ($13+0 > 0 && $12 != "" && $12+0 > 0) ok++ } END { exit !(n > 0 && ok == n) }' "$1" 2>/dev/null; }
sem_caixas() { awk -F';' '$1=="DADO" && $3 ~ /^[0-9]+$/ { n++; if ($13+0 == 0) ok++ } END { exit !(n > 0 && ok == n) }' "$1" 2>/dev/null; }
perto_no_disco() { grep -rl --include=*.unity "T26_ColisorEscada" "$GERADO" 2>/dev/null | wc -l | tr -d ' '; }
fonte_no_disco() { local n; n=$(grep -c "m_Name: T26_ColisorEscada" "$FONTE" 2>/dev/null); echo "${n:-0}"; }
no_disco() { echo "fonte $(fonte_no_disco) caixas, Gerado $(perto_no_disco) cenas"; }
desfazer_escadas() {   # fonte e Perto_*; confere 0 no disco nos dois
  log "DESFAZENDO os colisores das escadas (fora do Play): fonte $AP_FONTE, Perto_* $AP_PERTO"
  if [ $AP_PERTO = 1 ] || [ "$( [ $SECO = 1 ] && echo 0 || perto_no_disco)" != "0" ]; then rs "$PPU/b20_escada/t26_escada_colisor_desfazer.cs" $T_PERTO; log "  Perto_*: $(echo "$RSO" | cut -c1-400)"; fi
  if [ $AP_FONTE = 1 ] || [ "$( [ $SECO = 1 ] && echo 0 || fonte_no_disco)" != "0" ]; then
    local lv; lv=$(livre)
    if [ $SECO = 0 ] && menor "$lv" "$LIVRE_FONTE"; then reiniciar_unity "antes de desfazer a fonte: livre $lv GB < $LIVRE_FONTE"; lv=$(livre); fi
    if [ $SECO = 0 ] && menor "$lv" "$LIVRE_FONTE"; then nota "PENDENTE GRAVE: livre $lv GB < $LIVRE_FONTE mesmo com o Unity reiniciado — a FONTE continua com as caixas SEM PROVA. Desfazer depois: bash tools/rs.sh \"$PPU/b22_escada_fonte/t26_escada_fonte_desfazer.cs\" $T_FONTE (ou devolver a cópia de rodada_b22_resultados/fonte_antes/ com o Unity fechado)"
    else rs "$PPU/b22_escada_fonte/t26_escada_fonte_desfazer.cs" $T_FONTE; log "  fonte: $(echo "$RSO" | cut -c1-700)"; fi
  fi
  local nf np; nf=$( [ $SECO = 1 ] && echo 0 || fonte_no_disco ); np=$( [ $SECO = 1 ] && echo 0 || perto_no_disco )
  if [ "$nf" = "0" ] && [ "$np" = "0" ]; then nota "colisores das escadas DESFEITOS: 0 T26_ColisorEscada na fonte e 0 cenas em Gerado"; AP_FONTE=0; AP_PERTO=0
  else nota "PENDENTE: ainda há T26_ColisorEscada no disco — fonte $nf caixas, Gerado $np cenas (cópias de antes: rodada_b22_resultados/fonte_antes/ e rodada_b20_resultados/cenas_escada_antes/)"; fi
}
md5_de() { md5sum "$1" 2>/dev/null | cut -c1-32; }
conferir_md5() {
  local ok=1 f m
  while read -r m f; do [ "$(md5_de "$R/$f")" = "$m" ] || { ok=0; nota "MD5 DIFERENTE: $f = $(md5_de "$R/$f") (esperado $m)"; }; done <<EOF
0ba02eacba5d93877cc348c128f3c556 PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs
f93e3085d8fc8dc0fdf36a1a0d1e83a5 PipaVerse-Unity63/Assets/PipaVerse/Scripts/CaudaFisica.cs
c0c8a6af70e77946194fe64cfb4081a5 PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaParede.cs
f41e98c6263c2edd53b96252012dd7f0 tools/ue/rs/t26_teste.cs
EOF
  [ $ok = 1 ] && log "md5 conferidos: Pipa.cs, CaudaFisica.cs, PipaParede.cs, t26_teste.cs = os de antes"; [ $ok = 1 ]
}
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
log "== RODADA_b22 início (etapas $ETAPAS, teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s, fonte >= ${LIVRE_FONTE} GB$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
falta=""
grep -q "RODADA_b22" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null | head -1));"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_MIN" && falta="$falta livre $l0 GB <= $LIVRE_MIN;"
[ -f "$B21/t26_escada_subida.cs" ] && [ -f "$B21/comparar.py" ] && [ -f "$PP/b20_escada/t26_escada_colisor_aplicar.cs" ] && [ -f "$PP/b20_escada/t26_escada_colisor_desfazer.cs" ] \
  && [ -f "$B22/t26_escada_fonte_aplicar.cs" ] && [ -f "$B22/t26_escada_fonte_desfazer.cs" ] && [ -f "$PP/b20/t26_play_leve.cs" ] || falta="$falta falta script;"
[ -f "$FONTE" ] || falta="$falta não existe a cena-fonte $FONTE;"
nf0=$(fonte_no_disco); np0=$(perto_no_disco)
{ [ "$nf0" != "0" ] || [ "$np0" != "0" ]; } && quer A && falta="$falta já há T26_ColisorEscada no disco (fonte $nf0 caixas, Gerado $np0 cenas): o 'antes' não seria sem colisor;"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB, 0 colisores de escada no disco (fonte e Gerado)"; fi
[ $SECO = 1 ] || log "fonte antes: $(stat -c '%s bytes, %y' "$FONTE" | cut -c1-40) md5 $(md5_de "$FONTE")"
if [ $SECO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

PRONTO=0; abrir_unity && PRONTO=1

# ---------------------------------------------------------------- A: subida "antes" (sem colisor)
if quer A && [ $PRONTO = 1 ] && ! parou; then
  log "== ETAPA A: subida ANTES (Play leve, sem colisores)"
  if entrar_play; then
    play_leve
    if ! parou && [ "$(resta_play)" -ge 100 ]; then
      if subida antes; then
        if [ $SECO = 1 ] || sem_caixas "$RES/escada_subida_antes.txt"; then ANTES_OK=1; else nota "subida ANTES achou caixas T26_ColisorEscada carregadas: a referência não é sem colisor — não aplico"; fi
      fi
    else nota "subida ANTES não rodou (resta $(resta)s total, $(resta_play)s de Play, parou=$(parou && echo sim || echo não))"; fi
  fi
  sair_play
fi
[ $SECO = 1 ] && ANTES_OK=1
if quer B && ! quer A && [ -s "$RES/escada_subida_antes.txt" ]; then ANTES_OK=1; log "usando o ANTES já medido em rodada_b22_resultados/escada_subida_antes.txt"; fi

# ---------------------------------------------------------------- B: fonte + Perto_* (só com o ANTES medido, tempo para o DEPOIS e memória)
PRECISA_B=$(( T_FONTE / 2 + 60 + 150 + 220 ))   # fonte (metade do timeout = os 8 min medidos) + Perto_* + reinício + etapa C
if quer B && [ $PRONTO = 1 ] && ! parou; then
  if [ $ANTES_OK = 1 ] && [ "$(resta)" -ge $PRECISA_B ] && [ "$(resta_play)" -ge 190 ]; then
    log "== ETAPA B: gravar os colisores na FONTE e nas Perto_* (fora do Play)"
    if reiniciar_unity "antes de abrir a fonte" && ! parou; then
      lv=$(livre)
      if [ $SECO = 0 ] && menor "$lv" "$LIVRE_FONTE"; then nota "ETAPA B não rodou: livre $lv GB < $LIVRE_FONTE com o Unity recém-aberto. Nada aplicado."
      else
        rs "$PPU/b22_escada_fonte/t26_escada_fonte_aplicar.cs" $T_FONTE; log "  fonte: $(echo "$RSO" | cut -c1-900)"
        [ $SECO = 1 ] || [ "$(fonte_no_disco)" = "0" ] || AP_FONTE=1          # o que decide é o DISCO, não o texto
        if tem "FONTE_APLICAR OK" && { [ $SECO = 1 ] || [ "$(fonte_no_disco)" != "0" ]; }; then
          AP_FONTE=1; log "  fonte depois: $( [ $SECO = 1 ] && echo '(seco)' || echo "$(stat -c '%s bytes' "$FONTE") md5 $(md5_de "$FONTE"), $(fonte_no_disco) caixas no arquivo")"
          rs "$PPU/b20_escada/t26_escada_colisor_aplicar.cs" $T_PERTO; AP_PERTO=1
          log "  Perto_*: $(echo "$RSO" | cut -c1-500)"; log "  no disco: $( [ $SECO = 1 ] && echo '(seco)' || no_disco)"
          [ $SECO = 1 ] || [ "$(perto_no_disco)" != "0" ] || nota "ATENÇÃO: o aplicar das Perto_* não deixou nenhuma cena com caixas (setores regerados sem escadas? ver t26_escada_colisor_aplicar_saida.txt em rodada_b20_resultados/) — a prova segue só com a fonte"
        else nota "FONTE NÃO GRAVADA ($(echo "$RSO" | cut -c1-300)) — Perto_* não aplicadas (fonte e setores ficam iguais: sem caixas)"; fi
      fi
    else nota "ETAPA B não rodou: o Unity não reiniciou. Nada aplicado."; fi
  else nota "ETAPA B não rodou: antes medido=$ANTES_OK, resta $(resta)s total e $(resta_play)s de Play (precisa $PRECISA_B/190). Nada aplicado."; fi
fi

# ---------------------------------------------------------------- C: subida "depois" e comparação
if quer C && [ $AP_FONTE = 1 ] && ! parou; then
  log "== ETAPA C: subida DEPOIS (Play leve) e comparação"
  if reiniciar_unity "depois de gravar a fonte" && entrar_play; then
    play_leve
    if ! parou && subida depois; then
      if [ $SECO = 1 ]; then echo "    + caixas_ok rodada_b22_resultados/escada_subida_depois.txt (caixas > 0 e menor distância > 0 em todas)"; echo "    + python b21/comparar.py rodada_b22_resultados/escada_subida_antes.txt rodada_b22_resultados/escada_subida_depois.txt"; PROVA_ESCADA=1
      else c=$(python "$B21/comparar.py" "$RES/escada_subida_antes.txt" "$RES/escada_subida_depois.txt" 2>&1); cr=$?; echo "$c" > "$RES/escada_comparacao.txt"
        echo "$c" | cut -c1-500 | while read -r l; do log "  $l"; done
        if caixas_ok "$RES/escada_subida_depois.txt"; then log "  caixas: > 0 e menor distância cápsula x caixa > 0 em todas as escadas"; [ $cr = 0 ] && PROVA_ESCADA=1
        else log "  caixas: FALHOU (alguma escada com caixas 0 ou distância <= 0): $(grep '^DADO;depois' "$RES/escada_subida_depois.txt" | tr '\n' ' ' | cut -c1-300)"; fi
      fi
    fi
  fi
  sair_play
  [ $PROVA_ESCADA = 1 ] && nota "ESCADAS: caixas carregadas, cápsula não encosta, depois = antes e PASSOU — colisores FICAM na fonte e nas Perto_* (decisão final do coordenador)" || nota "ESCADAS: sem prova (diferente, não passou, não mediu ou caixas 0) — desfazer na etapa F"
fi

# ---------------------------------------------------------------- F: fechar (sempre)
EM_F=1; MUDO=0
log "== ETAPA F: fechar$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
if { [ $AP_FONTE = 1 ] || [ $AP_PERTO = 1 ]; } && [ $PROVA_ESCADA != 1 ]; then
  if [ $SECO = 0 ] && ! unity_aberto; then   # a guarda fechou o Unity: só reabre (sem Play) se a memória deixar
    if [ ! -e "$T/.PARAR_MEMORIA" ] && ! menor_igual "$(livre)" "$LIVRE_MIN"; then abrir_unity && desfazer_escadas
    else nota "PENDENTE GRAVE: colisores das escadas APLICADOS SEM PROVA (fonte $AP_FONTE, Perto_* $AP_PERTO) e sem memória para reabrir o Unity. Desfazer depois, Unity recém-aberto e fora do Play: bash tools/rs.sh \"$PPU/b22_escada_fonte/t26_escada_fonte_desfazer.cs\" $T_FONTE ; bash tools/rs.sh \"$PPU/b20_escada/t26_escada_colisor_desfazer.cs\" $T_PERTO"; fi
  else desfazer_escadas; fi
fi
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela"; fechar_unity; }
if [ $SECO = 1 ]; then echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum dos 4 arquivos ; grep T26_ColisorEscada na fonte e em Gerado"
else
  unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""
  conferir_md5
  log "== RESUMO RODADA_b22: total $(agora)s, Play ${PLAY_USADO}s | subida antes: $( [ $ANTES_OK = 1 ] && echo sim || echo NÃO) | no disco: $(no_disco) ($( [ $PROVA_ESCADA = 1 ] && echo 'COM prova' || echo 'sem prova')) | fonte: $(stat -c '%s bytes' "$FONTE") md5 $(md5_de "$FONTE") | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (escada_subida_antes/depois.txt, escada_comparacao.txt, t26_escada_fonte_*_saida.txt, fonte_antes/, vigia_durante.txt)"
  rm -f "$FLAG_E" "$FLAG_T"
fi
exit 0
