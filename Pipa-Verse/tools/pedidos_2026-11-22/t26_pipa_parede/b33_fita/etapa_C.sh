#!/bin/bash
# 25/11/2026 (T26 b33) — ETAPA C (COLETA: o jogo fica ORIGINAL, só o teste ganha a coleta b32) da rodada_b33.sh. Gerado por b33_fita/gerar_rodada.py a partir de b31_fita/rodada_b31.sh; os
# comentários abaixo que falam de "raio medido"/b19 vêm do b31 e NÃO valem aqui. Trava: "RODADA_b33" ou "T26". Não rodar direto:
# use rodada_b33.sh (ou as opções --so-coleta / --so-patch dela).
# 25/11/2026 (T26 b33) — VEZ DE 8 MIN NO UNITY, EM UM COMANDO: mede a fita da rabiola caída COM a correção b33 (raio medido na pele).
# Não deixa nada aplicado. Gerado por b33_fita/gerar_rodada.py a partir de b25_fita/rodada_b25.sh (mesmas funções e guardas).
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b33"; aceita também "T26"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b33_fita/rodada_b33.sh"
#   opções: --seco                 só imprime os comandos (as conferências de leitura rodam; nada é gravado, o Unity não é tocado)
#           --ensaio-copia PASTA   só a cadeia de aplicadores (aplicar -> desfazer -> md5) em PASTA, com --copia; sem Unity, sem trava.
#                                  PASTA tem de ter Pipa.cs, CaudaFisica.cs, PipaParede.cs e t26_teste.cs. Código 0 = md5 final = o do começo.
# PONTO DE PARTIDA EXIGIDO (o b33 --conferir recusa outro): CaudaFisica.cs ORIGINAL (f93e3085…) e t26_teste.cs d35f157f… (laço + corpo
#   já aplicados; Pipa.cs e PipaParede.cs não são tocados).
# O QUE FAZ: confere (trava, .PARAR_MEMORIA/.janela_blender, save 5e2f, livre) -> guarda os md5 do COMEÇO -> fecha o Unity se estiver
#   aberto -> aplica, cada um só depois do seu --conferir dar código 0:  b32_fita/coleta_aplicar.py (b19 fita + b33 num passo) -> b20/lote.py
#   -> b23_fotos/fotos.py  -> tools/.t26_lote.txt = "M teto=13000" (16 casos M; incluem w3_Mdesc e w1_M-45, os 2 em que a fita
#   ORIGINAL entra 36–38 mm) -> abre o Unity, Play, play leve, Vila, rodar.sh b33 60 -> espera o RESUMO (até 300 s) -> copia
#   medidas/b33_log.txt e b33_casos.csv para rodada_b33_resultados/ e registra RESUMO b33, VEREDITO b33 e os 2 casos
#   -> sai do Play, fecha o Unity pela janela e DESFAZ na ordem inversa (fotos, lote, b33) -> confere os md5 com os do COMEÇO.
# Se qualquer aplicador não casar, nada mais é aplicado, o que já entrou é desfeito e o Unity NÃO é aberto.
# Não mata processo; não apaga pasta; não grava o save. Com o Unity aberto NÃO desfaz (fica PENDENTE GRAVE, com os comandos).
# Fotos de perto: as do b23_fotos (production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/), uma série por caso M.
TETO_TOTAL=340        # s do começo do script até entrar no fechamento (a vez é de 8 min = 480 s)
TETO_PLAY=270         # s de Play
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity)
LIVRE_ABRIR=10        # GB livres mínimos para começar (o mesmo da etapa D da b21)
ESPERA_RESUMO=230     # s de espera pelo RESUMO do teste
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z")
LOTE="M teto=13000"   # só os casos M (fita): 16 casos, com w3_Mdesc e w1_M-45 (os 2 em que a fita original entra)
TAG=b33c
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
ORIG=(0ba02eacba5d93877cc348c128f3c556 f93e3085d8fc8dc0fdf36a1a0d1e83a5 c0c8a6af70e77946194fe64cfb4081a5 f41e98c6263c2edd53b96252012dd7f0)
NOMES=(Pipa.cs CaudaFisica.cs PipaParede.cs t26_teste.cs)

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b33_resultados"; AND="$P22/RODADA_b33_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"
SCR="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
ARQS=("$SCR/Pipa.cs" "$SCR/CaudaFisica.cs" "$SCR/PipaParede.cs" "$T/ue/rs/t26_teste.cs")

SECO=0; ENSAIO=0; CP=()
USO="uso: rodada_b33.sh [--seco] [--ensaio-copia PASTA]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;;
  --ensaio-copia) [ -n "$2" ] || { echo "$USO"; exit 2; }; ENSAIO=1; PASTA="$(cygpath -m "$2" 2>/dev/null || echo "$2")"; shift;;
  *) echo "opção desconhecida: $1 ($USO)"; exit 2;; esac; shift; done
if [ $ENSAIO = 1 ]; then
  [ $SECO = 0 ] || { echo "--seco e --ensaio-copia não vão juntos. $USO"; exit 2; }
  case "$(echo "$PASTA" | tr 'A-Z' 'a-z')" in *pipaverse-unity63*|*pipaverse-web*|*/tools/ue*) echo "RECUSADO: --ensaio-copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools/ue."; exit 3;; esac
  CP=(--copia "$PASTA"); ARQS=("$PASTA/Pipa.cs" "$PASTA/CaudaFisica.cs" "$PASTA/PipaParede.cs" "$PASTA/t26_teste.cs")
  for f in "${ARQS[@]}"; do [ -f "$f" ] || { echo "RECUSADO: falta $f"; exit 3; }; done
fi

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; RSO=""; RESUMO=""; PEND=0
ABRIU=0; ABERTO=0; EM_F=0; MUDO=0   # ABERTO = o Unity está aberto por nós agora; MUDO = chamadas seguidas ao Unity sem resposta
MUDO_MAX=3            # tantas chamadas seguidas sem resposta = Unity travado: vai para o fechamento
FLAG_E="$RES/estouro_$$.flag"; FLAG_T="$RES/teto_$$.flag"
GRAVA=1; { [ $SECO = 1 ] || [ $ENSAIO = 1 ]; } && GRAVA=0     # GRAVA=0: nada em andamento/resultados
[ $GRAVA = 1 ] && mkdir -p "$RES"
agora() { echo $(( $(date +%s) - T0 )); }
resta() { echo $(( TETO_TOTAL - $(agora) )); }
play_gasto() { local g=$PLAY_USADO; [ $EM_PLAY = 1 ] && g=$(( g + $(date +%s) - PLAY_T0 )); echo $g; }
resta_play() { echo $(( TETO_PLAY - $(play_gasto) )); }
log() { local l="[$(date '+%d/%m %H:%M:%S') +$(agora)s] $*"; echo "$l"; [ $GRAVA = 1 ] && echo "$l" >> "$AND"; return 0; }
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
  if [ $SECO = 0 ] && unity_aberto; then log "Unity já estava aberto neste projeto: uso o que está (não confirmo -force-d3d11)"
  else log "abrindo o Unity -force-d3d11"; if [ $SECO = 1 ]; then echo "    + \"$UNITY\" -projectPath \"$R/PipaVerse-Unity63\" -force-d3d11 &"; else "$UNITY" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 & fi; fi
  ABRIU=1; local i
  for i in $(seq 1 30); do MUDO=0; dorme 6 || return 1; rs so_play.cs 20; tem "compilando=False" && break; done; MUDO=0
  tem "compilando=False" || { nota "Unity NÃO ficou pronto (30 tentativas) ($RSO)"; return 1; }
  local n=0; [ $SECO = 1 ] || n=$(grep -c "error CS" "$EDLOG" 2>/dev/null); n=${n:-0}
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
ir_vila() { x bash "$PP/rodar.sh" "$VILA" 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + bash t26_pipa_parede/rodar.sh \"$VILA\" 60"; dorme 8; }
play_leve() { rs "$PPU/b20/t26_play_leve.cs" 30; log "play leve: $(echo "$RSO" | cut -c1-300)"; dorme 10; }

md5_de() { md5sum "$1" 2>/dev/null | cut -c1-32; }
md5s_agora() { local f o=""; for f in "${ARQS[@]}"; do o="$o $(md5_de "$f")"; done; echo "${o# }"; }
md5s_txt() { local i o="" m=($1); for i in 0 1 2 3; do o="$o ${NOMES[i]} ${m[i]:-?}$( [ "${m[i]}" = "${ORIG[i]}" ] && echo '(original)');"; done; echo "${o# }"; }
save_ok() { cmp -s "$SAVE" "$SAVEC" && [ "$(md5_de "$SAVE")" = "$MD5_SAVE" ]; }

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

# ---------------------------------------------------------------- cadeia de aplicadores: aplica o que FALTA, desfaz SÓ o que aplicou
# PILHA = o que ESTA chamada aplicou, na ordem (b33 lote fotos).
PILHA=()
py() { local s="$1"; shift; python "$PP/$s" "$@" "${CP[@]}"; }
ult() { echo "$1" | tr -d '\r' | grep . | tail -1 | cut -c1-220; }
# passo <nome> <script> [args]: --conferir tem de dar código 0; só então --aplicar. Empilha o que gravou.
passo() {
  local nome="$1" s="$2" o c m0; shift 2
  o=$(py "$s" --conferir "$@" 2>&1); c=$?
  [ $c = 0 ] || { nota "APLICAR PAROU em $nome: $s --conferir $* = código $c ($(ult "$o")). Nada deste passo foi gravado."; return 1; }
  m0=$(md5s_agora); o=$(py "$s" --aplicar "$@" 2>&1); c=$?
  if [ $c != 0 ]; then
    [ "$(md5s_agora)" = "$m0" ] || PILHA+=("$nome")     # gravou alguma coisa antes de falhar: entra na pilha para ser desfeito
    nota "APLICAR PAROU em $nome: $s --aplicar $* = código $c ($(ult "$o"))$( [ "$(md5s_agora)" = "$m0" ] && echo '; nada gravado' || echo '; ARQUIVOS MUDARAM: vou desfazer')"; return 1; fi
  PILHA+=("$nome"); log "  aplicado $nome ($s $*): $(md5s_agora)"
}
aplicar_cadeia() {
  local o
  if [ $SECO = 1 ]; then
    o=$(py b32_fita/coleta_aplicar.py --conferir 2>&1); echo "    (b33 --conferir de AGORA: código $? — $(ult "$o"))"
    echo "    + python b32_fita/coleta_aplicar.py --conferir && python b32_fita/coleta_aplicar.py --aplicar   (CaudaFisica.cs original + t26_teste.cs d35f157f -> b19 fita + b33, num passo)"
    echo "    + python b20/lote.py --conferir && python b20/lote.py --aplicar"
    echo "    (qualquer --conferir diferente de 0: para, desfaz o que entrou e NÃO abre o Unity)"
    PILHA=(b33 lote); return 0; fi
  passo b33 b32_fita/coleta_aplicar.py || return 1
  passo lote b20/lote.py || return 1
}
desfazer_cadeia() {   # ordem inversa; para no primeiro que falhar (os de baixo não desfazem por cima de arquivo que mudou depois)
  local i nome o c s n=${#PILHA[@]}
  [ $n -gt 0 ] || { log "nada a desfazer (esta chamada não aplicou nada)"; return 0; }
  log "desfazendo o que esta chamada aplicou, na ordem inversa de [${PILHA[*]}]$( [ $ENSAIO = 1 ] || echo ', Unity fechado')"
  for (( i = n - 1; i >= 0; i-- )); do nome=${PILHA[i]}
    case $nome in b33) s=b32_fita/coleta_aplicar.py;; fotos) s=b23_fotos/fotos.py;; lote) s=b20/lote.py;; *) s="";; esac
    if [ $SECO = 1 ]; then echo "    + python $s --desfazer"; unset 'PILHA[i]'; continue; fi
    o=$(py "$s" --desfazer 2>&1); c=$?
    if [ $c != 0 ]; then PEND=1; nota "PENDENTE GRAVE: --desfazer de $nome FALHOU (código $c: $(ult "$o")). Ficaram aplicados: [${PILHA[*]}]. Com o Unity fechado, --desfazer na ordem inversa: b23_fotos/fotos.py, b20/lote.py, b32_fita/coleta_aplicar.py"; return 1; fi
    log "  desfeito $nome: $(ult "$o")"; unset 'PILHA[i]'
  done
  PILHA=()
}
conferir_md5_fim() {   # os 4 arquivos têm de estar com o md5 do COMEÇO desta chamada
  local i ok=1 m=($(md5s_agora))
  for i in 0 1 2 3; do [ "${m[i]}" = "${INI[i]}" ] || { ok=0; PEND=1; nota "MD5 DIFERENTE DO COMEÇO: ${NOMES[i]} = ${m[i]:-?} (começo ${INI[i]})$( [ -n "$GUARD" ] && echo " — cópia do começo: $GUARD/${NOMES[i]}")"; }; done
  [ $ok = 1 ] && log "md5 conferidos = os do COMEÇO desta chamada: $(md5s_txt "${m[*]}")"; [ $ok = 1 ]
}

# ---------------------------------------------------------------- ENSAIO em cópia (sem Unity, sem trava): aplicar -> desfazer -> md5
INI=($(md5s_agora)); GUARD=""
if [ $ENSAIO = 1 ]; then
  log "== ENSAIO em cópia: $PASTA"
  log "md5 do começo: $(md5s_txt "${INI[*]}")"
  if aplicar_cadeia; then log "tudo aplicado [${PILHA[*]}]: $(md5s_txt "$(md5s_agora)")"; AP=1; else AP=0; fi
  desfazer_cadeia; conferir_md5_fim; F=$?
  if [ $AP = 1 ] && [ $F = 0 ] && [ $PEND = 0 ]; then log "ENSAIO OK: cadeia aplicada e desfeita; md5 final = md5 do começo"; exit 0; fi
  log "ENSAIO FALHOU: aplicou tudo=$AP, md5 final igual ao começo=$( [ $F = 0 ] && echo sim || echo NÃO)$RESUMO"; exit 1
fi

# ---------------------------------------------------------------- conferências antes de mexer em qualquer coisa
log "== RODADA_b33 início (fita com a correção b33: lote \"$LOTE\", teste $TAG; teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
log "estimativa (tempos medidos em 24–25/11): aplicar 5 s + abrir/compilar 60 s + entrar no Play 99 s + play leve/Vila 25 s + teste dos 16 casos M ~75 s + sair/fechar/desfazer 20 s = ~285 s (4 min 45 s) de 480 s"
falta=""
grep -q "RODADA_b33\|T26" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(head -1 "$T/.trava_unity/dono.txt" 2>/dev/null); tem de conter RODADA_b33 ou T26);"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_ABRIR" && falta="$falta livre $l0 GB <= $LIVRE_ABRIR;"
for f in b32_fita/coleta_aplicar.py b20/lote.py b23_fotos/fotos.py rodar.sh b20/t26_play_leve.cs; do [ -f "$PP/$f" ] || falta="$falta falta $f;"; done
[ ${#INI[@]} = 4 ] || falta="$falta não li o md5 dos 4 arquivos (Pipa.cs, CaudaFisica.cs, PipaParede.cs, t26_teste.cs);"
log "md5 do COMEÇO: $(md5s_txt "${INI[*]}")"
[ "${INI[*]}" = "${ORIG[*]}" ] && log "ponto de partida: os 4 arquivos são os ORIGINAIS" || log "ponto de partida: DIFERENTE dos originais (outra rodada deixou algo aplicado): aplico só o que falta e devolvo a ESTES md5"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA E SEM APLICAR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB"; fi
if [ $SECO = 1 ]; then echo "    + cp (os 4 arquivos do começo) rodada_b33_resultados/inicio_HHMMSS/   (cópia de segurança; só leitura do projeto)"; else
  GUARD="$RES/inicio_$(date +%H%M%S)"; mkdir -p "$GUARD"; i=0
  for f in "${ARQS[@]}"; do cp "$f" "$GUARD/${NOMES[i]}" && [ "$(md5_de "$GUARD/${NOMES[i]}")" = "${INI[i]}" ] || { log "PAREI SEM APLICAR NADA: a cópia de segurança de ${NOMES[i]} não confere ($GUARD)"; exit 1; }; i=$(( i + 1 )); done
  log "cópia de segurança dos 4 arquivos do começo: $GUARD"
  guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

# ---------------------------------------------------------------- aplicar (Unity fechado) -> abrir -> Play -> teste dos casos M
LOTE_TINHA=0; MEDIU=0; N_OSSO=0
medir() {
  log "== APLICAR (fecha o Unity se estiver aberto; aplica só o que falta)"
  fechar_unity
  if [ $SECO = 0 ] && unity_aberto; then nota "NÃO RODOU: o Unity não fechou pela janela (nada foi aplicado)"; return 0; fi
  aplicar_cadeia || { desfazer_cadeia; return 0; }
  [ $SECO = 1 ] || log "tudo aplicado [${PILHA[*]}]: $(md5s_txt "$(md5s_agora)")"
  # log de rodada anterior não pode valer como o desta (a espera abaixo procura RESUMO no arquivo)
  if [ $SECO = 1 ]; then echo "    + mv medidas/${TAG}_log.txt medidas/${TAG}_casos.csv -> rodada_b33_resultados/*_anterior_HHMMSS (se existirem)"
    echo "    + (guarda o conteúdo atual de tools/.t26_lote.txt) ; echo \"$LOTE\" > tools/.t26_lote.txt"; else
    for f in ${TAG}_log.txt ${TAG}_casos.csv; do [ -f "$PP/medidas/$f" ] && mv "$PP/medidas/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done
    [ -f "$T/.t26_lote.txt" ] && { LOTE_TINHA=1; cp "$T/.t26_lote.txt" "$RES/lote_antes_$$.txt"; }
    echo "$LOTE" > "$T/.t26_lote.txt"; LOTE_POSTO=1; fi
  if abrir_unity && livre_ok_play && entrar_play; then
    play_leve; ir_vila
    x timeout 100 bash "$PP/rodar.sh" $TAG 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + timeout 100 bash t26_pipa_parede/rodar.sh $TAG 60 ; o teste espera os setores (3 a 30 s) e começa sozinho; espera RESUMO em medidas/${TAG}_log.txt (até $ESPERA_RESUMO s)"
    if [ $SECO = 1 ]; then echo "    + cp medidas/${TAG}_log.txt medidas/${TAG}_casos.csv rodada_b33_resultados/ ; registra RESUMO b33, VEREDITO b33 e os casos w3_Mdesc e w1_M-45"; else
      local i; for i in $(seq 1 $(( ESPERA_RESUMO / 3 ))); do grep -q RESUMO "$PP/medidas/${TAG}_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done
      cp "$PP/medidas/${TAG}_log.txt" "$RES/${TAG}_log.txt" 2>/dev/null; cp "$PP/medidas/${TAG}_casos.csv" "$RES/${TAG}_casos.csv" 2>/dev/null; cp "$PP/medidas/${TAG}_b32_coleta.txt" "$RES/${TAG}_b32_coleta.txt" 2>/dev/null
      contar
    fi
  fi
}
# 25/11/2026 (b33): com o editor RECÉM-ABERTO, só entra no Play com LIVRE_PLAY GB livres ou mais (pedido do coordenador: 10, não 12)
LIVRE_PLAY=10
livre_ok_play() {
  [ $SECO = 1 ] && { echo "    (com o editor aberto: só entra no Play com >= $LIVRE_PLAY GB livres; sai do Play aos $LIVRE_MIN GB)"; return 0; }
  local l; l=$(livre)
  if [ -n "$l" ] && menor_igual "$l" "$LIVRE_PLAY" && [ "$l" != "$LIVRE_PLAY" ]; then nota "NÃO ENTREI NO PLAY: com o editor aberto há $l GB livres (< $LIVRE_PLAY GB)"; log "GUARDA: $l GB livres com o editor aberto (< $LIVRE_PLAY): não entro no Play"; return 1; fi
  log "editor aberto: $l GB livres (>= $LIVRE_PLAY): entro no Play"; return 0
}
# leitura do log (etapa C, SÓ COLETA): por malha de cauda "<caso> b32 COLETA: ..."; no fim "RESUMO b32 coleta" e "VEREDITO b32 coleta"
contar() {
  local L="$RES/${TAG}_log.txt" C="$RES/${TAG}_b32_coleta.txt" l
  [ -f "$L" ] || { nota "SEM LOG: medidas/${TAG}_log.txt não existe (o teste não gravou nada)"; return 0; }
  MEDIU=1; N_OSSO=$(grep -c " b32 COLETA: " "$L")
  nota "teste $TAG: $(grep -c . "$L") linhas no log; malhas de cauda coletadas (linhas \"b32 COLETA:\"): $N_OSSO (esperado >= 16); erros da coleta: $(grep -c "b32 COLETA ERRO" "$L")"
  if [ -f "$C" ]; then nota "arquivo da coleta: $(grep -c . "$C") linhas — $(grep -c '^V;' "$C") vértices, $(grep -c '^OSSO;' "$C") ossos, $(grep -c '^AMOSTRA;' "$C") amostras do apoio, $(grep -c '^LADO;' "$C") faces ao lado"
  else nota "arquivo da coleta NÃO EXISTE (medidas/${TAG}_b32_coleta.txt): o teste não chegou ao fim"; fi
  grep "b23 setores:\|^RESUMO\|^VEREDITO\|^fim:" "$L" 2>/dev/null | tr -d '\r' | cut -c1-600 | while read -r l; do log "  $l"; done
  l=$(grep -m1 "^RESUMO b32 coleta" "$L" | tr -d '\r' | cut -c1-700); if [ -n "$l" ]; then nota "$l"; else nota "SEM a linha \"RESUMO b32 coleta\" no log"; fi
  l=$(grep -m1 "^VEREDITO b32 coleta" "$L" | tr -d '\r' | cut -c1-300); if [ -n "$l" ]; then nota "$l"; else nota "SEM VEREDITO b32 coleta no log (o teste não chegou ao resumo)"; fi
  l=$(grep -m1 "^RESUMO b19 penetração" "$L" | tr -d '\r' | cut -c1-400); [ -n "$l" ] && nota "jogo ORIGINAL nesta etapa — $l"
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b32 COLETA:\": a coleta não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"
  return 0
}
LOTE_POSTO=0
medir

# ---------------------------------------------------------------- fechar (sempre): sai do Play, fecha o Unity, desfaz, confere
EM_F=1; MUDO=0
log "== FECHAR$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela"; fechar_unity; }
if [ $SECO = 0 ] && unity_aberto && [ ${#PILHA[@]} -gt 0 ]; then PEND=1
  nota "PENDENTE GRAVE: o Unity não fechou — NÃO desfaço com ele aberto. Ficaram aplicados: [${PILHA[*]}]. Com ele fechado, --desfazer na ordem inversa: b23_fotos/fotos.py, b20/lote.py, b32_fita/coleta_aplicar.py"
else desfazer_cadeia; fi
if [ $SECO = 1 ]; then echo "    + (devolve tools/.t26_lote.txt ao conteúdo do começo; se não existia, esvazia)"
  echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum dos 4 arquivos = os do COMEÇO desta chamada"
else
  if [ $LOTE_POSTO = 1 ]; then if [ $LOTE_TINHA = 1 ]; then cp "$RES/lote_antes_$$.txt" "$T/.t26_lote.txt" && rm -f "$RES/lote_antes_$$.txt"; else : > "$T/.t26_lote.txt"; fi; log "tools/.t26_lote.txt devolvido ($(wc -c < "$T/.t26_lote.txt" | tr -d ' ') bytes)"; fi
  unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || { PEND=1; nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""; }
  conferir_md5_fim
  log "== RESUMO RODADA_b33: total $(agora)s, Play ${PLAY_USADO}s | mediu: $( [ $MEDIU = 1 ] && echo "sim ($N_OSSO malhas de cauda coletadas)" || echo NÃO) | pendência: $( [ $PEND = 1 ] && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (${TAG}_log.txt, ${TAG}_casos.csv, inicio_*/ = os 4 arquivos do começo, vigia_durante.txt); fotos em production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/"
  rm -f "$FLAG_E" "$FLAG_T"
fi
[ $PEND = 1 ] && exit 1
exit 0
