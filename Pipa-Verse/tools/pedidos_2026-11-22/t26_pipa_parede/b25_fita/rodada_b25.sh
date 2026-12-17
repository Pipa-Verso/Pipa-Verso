#!/bin/bash
# 24/11/2026 (T26 b25) — VEZ DE 8 MIN NO UNITY, EM UM COMANDO: só MEDIDA da fita da rabiola (DiagOssos). Não deixa nada aplicado.
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b25"; aceita também "T26"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b25_fita/rodada_b25.sh"
#   opções: --seco                 só imprime os comandos (as conferências de leitura rodam; nada é gravado, o Unity não é tocado)
#           --ensaio-copia PASTA   só a cadeia de aplicadores (aplicar -> desfazer -> md5) em PASTA, com --copia; sem Unity, sem trava.
#                                  PASTA tem de ter Pipa.cs, CaudaFisica.cs, PipaParede.cs e t26_teste.cs. Código 0 = md5 final = o do começo.
# Funções e guardas copiadas de b21/rodada_b21.sh (22:40 de 24/11), reduzidas à etapa D.
# O QUE FAZ: confere (trava, .PARAR_MEMORIA/.janela_blender, save 5e2f, livre) -> guarda os md5 do COMEÇO -> fecha o Unity se estiver
#   aberto -> aplica o que FALTA, nesta ordem, cada um só depois do seu --conferir dar código 0:
#       b19/aplicar.py (--partes laco,fita; ou só --partes fita se o laço JÁ estiver aplicado) -> b19_corpo/aplicar.py (pulado se "JA
#       APLICADO") -> b20/lote.py -> b23_fotos/fotos.py -> b25_fita/aplicar.py
#   -> tools/.t26_lote.txt = "M teto=13000" -> abre o Unity, Play, play leve, Vila, rodar.sh b25 60 -> espera o RESUMO (até 300 s)
#   -> copia medidas/b25_log.txt e b25_casos.csv para rodada_b25_resultados/ e conta as linhas "b25 osso" e as classes
#   -> sai do Play, fecha o Unity pela janela e DESFAZ, na ordem inversa, SÓ o que esta chamada aplicou -> confere os md5 com os do COMEÇO.
# Se qualquer aplicador não casar, nada mais é aplicado, o que já entrou é desfeito e o Unity NÃO é aberto.
# Não mata processo; não apaga pasta; não grava o save. Com o Unity aberto NÃO desfaz (fica PENDENTE GRAVE, com os comandos).
# 25/11 00:30 — CUSTO DAS MOLDURAS (pedido da fila): logo depois de play leve + Vila e ANTES do teste da fita roda
#   b25_fita/t26_molduras_custo.cs (física COM x SEM o MeshCollider das Guarnicao_*_janela, A/B/A/B de 5 s; só liga/desliga `enabled`
#   no Play e religa no fim), espera a linha "CUSTO DAS MOLDURAS" em b25_fita/molduras_custo.txt (até 35 s), copia o .txt e o .csv
#   para rodada_b25_resultados/ e registra a linha no andamento. NÃO BLOQUEIA: se não medir, a rodada segue para a fita; se a medição
#   não fechar no prazo, roda b25_fita/t26_molduras_religar.cs antes da fita (a fita nunca roda com moldura sem colisor).
TETO_TOTAL=420        # s do começo do script até entrar no fechamento (a vez é de 8 min = 480 s); era 390 antes do custo das molduras
TETO_PLAY=340         # s de Play; era 300 antes do custo das molduras (+30 s)
ESPERA_CUSTO=35       # s de espera pela linha "CUSTO DAS MOLDURAS" (a medição leva ~22 s + até 6 s de espera dos setores; teto dela 32 s)
RESERVA_FITA=140      # s que têm de sobrar (de Play e de total) para começar o custo das molduras: senão pula direto para a fita
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity)
LIVRE_ABRIR=9         # GB livres mínimos para começar (o mesmo da etapa D da b21)
ESPERA_RESUMO=300     # s de espera pelo RESUMO do teste
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z")
LOTE="M teto=13000"   # só os casos M (fita): 16 casos; o DiagOssos só grava em caso M
TAG=b25
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
ORIG=(0ba02eacba5d93877cc348c128f3c556 f93e3085d8fc8dc0fdf36a1a0d1e83a5 c0c8a6af70e77946194fe64cfb4081a5 f41e98c6263c2edd53b96252012dd7f0)
NOMES=(Pipa.cs CaudaFisica.cs PipaParede.cs t26_teste.cs)

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b25_resultados"; AND="$P22/RODADA_b25_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"
SCR="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
ARQS=("$SCR/Pipa.cs" "$SCR/CaudaFisica.cs" "$SCR/PipaParede.cs" "$T/ue/rs/t26_teste.cs")

SECO=0; ENSAIO=0; CP=()
USO="uso: rodada_b25.sh [--seco] [--ensaio-copia PASTA]"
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
# custo de física das molduras de janela (COM x SEM colisor). Nunca bloqueia: qualquer falha vira nota e a rodada segue para a fita.
CUSTO_MEDIU=0
custo_molduras() {
  local B="$PP/b25_fita" i l f
  log "== CUSTO DAS MOLDURAS (física COM x SEM o colisor das Guarnicao_*_janela; jogador parado na Vila; não bloqueia a fita)"
  if [ $SECO = 1 ]; then
    echo "    + mv b25_fita/molduras_custo.txt b25_fita/molduras_custo_quadros.csv -> rodada_b25_resultados/*_anterior_HHMMSS (se existirem)"
    rs "$PPU/b25_fita/t26_molduras_custo.cs" 60
    echo "    + espera a linha \"CUSTO DAS MOLDURAS\" em b25_fita/molduras_custo.txt (até $ESPERA_CUSTO s; a medição leva ~22 s + até 6 s de espera dos setores)"
    echo "    + cp b25_fita/molduras_custo.txt b25_fita/molduras_custo_quadros.csv rodada_b25_resultados/ ; registra no andamento as linhas MOLDURAS, RESTAURADO, DIFERENÇA e CUSTO DAS MOLDURAS"
    echo "    (sem a linha no prazo: rs b25_fita/t26_molduras_religar.cs 30 e segue para a fita; só começa se sobrarem $RESERVA_FITA s de Play e de total)"
    return 0; fi
  [ -f "$B/t26_molduras_custo.cs" ] || { nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (falta b25_fita/t26_molduras_custo.cs) — sigo para a fita"; return 0; }
  parou && { nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (estouro/teto/Unity mudo antes de começar)"; return 0; }
  if [ "$(resta_play)" -lt $RESERVA_FITA ] || [ "$(resta)" -lt $RESERVA_FITA ]; then
    nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (sobram $(resta_play) s de Play e $(resta) s de total; preciso de $RESERVA_FITA para não tirar o tempo da fita) — sigo para a fita"; return 0; fi
  for f in molduras_custo.txt molduras_custo_quadros.csv; do [ -f "$B/$f" ] && mv "$B/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done
  rs "$PPU/b25_fita/t26_molduras_custo.cs" 60; log "custo das molduras: $(echo "$RSO" | cut -c1-300)"
  if ! tem "INICIADA_OK"; then nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (o script não começou: $(echo "$RSO" | cut -c1-200)) — sigo para a fita"; return 0; fi
  for i in $(seq 1 $ESPERA_CUSTO); do grep -q "^CUSTO DAS MOLDURAS" "$B/molduras_custo.txt" 2>/dev/null && break; parou && break; sleep 1; done
  cp "$B/molduras_custo.txt" "$RES/molduras_custo.txt" 2>/dev/null; cp "$B/molduras_custo_quadros.csv" "$RES/molduras_custo_quadros.csv" 2>/dev/null
  l=$(grep -m1 "^CUSTO DAS MOLDURAS" "$B/molduras_custo.txt" 2>/dev/null | tr -d '\r' | cut -c1-600)
  if [ -n "$l" ]; then CUSTO_MEDIU=1
    grep "^MOLDURAS:\|^RESTAURADO:\|^DIFERENÇA\|^ATENÇÃO" "$B/molduras_custo.txt" 2>/dev/null | tr -d '\r' | cut -c1-400 | while read -r f; do log "  $f"; done
    nota "$l"
    grep -q "^RESTAURADO: sim" "$B/molduras_custo.txt" 2>/dev/null && return 0
    log "custo das molduras: o relatório não diz \"RESTAURADO: sim\" — religo por garantia antes da fita"
  else nota "CUSTO DAS MOLDURAS: NÃO MEDIDO (sem a linha final em $ESPERA_CUSTO s; 1ª linha do arquivo: $(head -1 "$B/molduras_custo.txt" 2>/dev/null | tr -d '\r' | cut -c1-120)) — religo os colisores e sigo para a fita"; fi
  parou && return 0
  rs "$PPU/b25_fita/t26_molduras_religar.cs" 30; log "religar molduras: $(echo "$RSO" | cut -c1-200)"
  tem "RELIGAR_OK" || nota "ATENÇÃO: não confirmei que os colisores das molduras estão ligados ($(echo "$RSO" | cut -c1-160)) — a fita desta rodada pode ter rodado com moldura sem colisor (conferir \"b25 osso\" perto de janela)"
  return 0
}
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
# PILHA = o que ESTA chamada aplicou, na ordem (b19 corpo lote fotos b25). B19P = partes do b19 que esta chamada aplicou.
PILHA=(); B19P=""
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
  local o c
  # b19: laco,fita sobre o código sem o laço; só fita por cima do laço já aplicado (o aplicador exige "folgasB19" no t26_teste.cs)
  if o=$(py b19/aplicar.py --conferir --partes laco,fita 2>&1); then B19P="laco,fita"; log "  b19: o laço NÃO está aplicado — aplico --partes laco,fita"
  elif o=$(py b19/aplicar.py --conferir --partes fita 2>&1); then B19P="fita"; log "  b19: o LAÇO JÁ ESTÁ APLICADO — aplico só --partes fita por cima (e no fim desfaço só a fita)"
  else nota "APLICAR PAROU em b19: nem --partes laco,fita nem --partes fita casam ($(ult "$o")). Nada foi gravado."; return 1; fi
  if [ $SECO = 1 ]; then
    echo "    + python b19/aplicar.py --aplicar --partes $B19P"
    o=$(py b19_corpo/aplicar.py --conferir 2>&1); c=$?
    if echo "$o" | grep -q "JA APLICADO"; then echo "    (corpo JÁ APLICADO: não aplico e não desfaço)"; else echo "    + python b19_corpo/aplicar.py --conferir && python b19_corpo/aplicar.py --aplicar     (conferir de AGORA, antes do b19: código $c)"; fi
    echo "    + python b20/lote.py --conferir && python b20/lote.py --aplicar"
    echo "    + python b23_fotos/fotos.py --conferir && python b23_fotos/fotos.py --aplicar"
    echo "    + python b25_fita/aplicar.py --conferir && python b25_fita/aplicar.py --aplicar"
    echo "    (qualquer --conferir diferente de 0: para, desfaz o que entrou e NÃO abre o Unity)"
    PILHA=(b19 corpo lote fotos b25); echo "$o" | grep -q "JA APLICADO" && PILHA=(b19 lote fotos b25); return 0; fi
  passo b19 b19/aplicar.py --partes "$B19P" || return 1
  o=$(py b19_corpo/aplicar.py --conferir 2>&1); c=$?
  if [ $c != 0 ] && echo "$o" | grep -q "JA APLICADO"; then log "  corpo: JÁ ESTÁ APLICADO — não aplico e não desfaço"
  else passo corpo b19_corpo/aplicar.py || return 1; fi
  passo lote b20/lote.py || return 1
  passo fotos b23_fotos/fotos.py || return 1
  passo b25 b25_fita/aplicar.py || return 1
}
desfazer_cadeia() {   # ordem inversa; para no primeiro que falhar (os de baixo não desfazem por cima de arquivo que mudou depois)
  local i nome o c n=${#PILHA[@]}
  [ $n -gt 0 ] || { log "nada a desfazer (esta chamada não aplicou nada)"; return 0; }
  log "desfazendo o que esta chamada aplicou, na ordem inversa de [${PILHA[*]}]$( [ $ENSAIO = 1 ] || echo ', Unity fechado')"
  for (( i = n - 1; i >= 0; i-- )); do nome=${PILHA[i]}
    if [ $SECO = 1 ]; then case $nome in b25) echo "    + python b25_fita/aplicar.py --desfazer";; fotos) echo "    + python b23_fotos/fotos.py --desfazer";; lote) echo "    + python b20/lote.py --desfazer";;
        corpo) echo "    + python b19_corpo/aplicar.py --desfazer";; b19) echo "    + python b19/aplicar.py --desfazer --partes $B19P";; esac; unset 'PILHA[i]'; continue; fi
    case $nome in
      b25)   o=$(py b25_fita/aplicar.py --desfazer 2>&1);;
      fotos) o=$(py b23_fotos/fotos.py --desfazer 2>&1);;
      lote)  o=$(py b20/lote.py --desfazer 2>&1);;
      corpo) o=$(py b19_corpo/aplicar.py --desfazer 2>&1);;
      b19)   o=$(py b19/aplicar.py --desfazer --partes "$B19P" 2>&1);;
    esac; c=$?
    if [ $c != 0 ]; then PEND=1; nota "PENDENTE GRAVE: --desfazer de $nome FALHOU (código $c: $(ult "$o")). Ficaram aplicados: [${PILHA[*]}] (b19 = --partes $B19P). Com o Unity fechado, --desfazer na ordem inversa: b25_fita/aplicar.py, b23_fotos/fotos.py, b20/lote.py, b19_corpo/aplicar.py, b19/aplicar.py --partes $B19P (só os da lista)."; return 1; fi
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
  if aplicar_cadeia; then log "tudo aplicado [${PILHA[*]}; b19 --partes $B19P]: $(md5s_txt "$(md5s_agora)")"; AP=1; else AP=0; fi
  desfazer_cadeia; conferir_md5_fim; F=$?
  if [ $AP = 1 ] && [ $F = 0 ] && [ $PEND = 0 ]; then log "ENSAIO OK: cadeia aplicada e desfeita; md5 final = md5 do começo"; exit 0; fi
  log "ENSAIO FALHOU: aplicou tudo=$AP, md5 final igual ao começo=$( [ $F = 0 ] && echo sim || echo NÃO)$RESUMO"; exit 1
fi

# ---------------------------------------------------------------- conferências antes de mexer em qualquer coisa
log "== RODADA_b25 início (só MEDIDA da fita: lote \"$LOTE\", teste $TAG; teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
log "estimativa (tempos medidos em 24/11): aplicar 5 s + abrir/compilar 60 s + entrar no Play 99 s + play leve/Vila 25 s + custo das molduras ~30 s (chamada 3 s + setores até 6 s + 4 fases de 5,4 s; não medido no Unity) + teste dos 16 casos M até 75 s + sair/fechar/desfazer 20 s = ~315 s (5 min 15 s) de 480 s"
falta=""
grep -q "RODADA_b25\|T26" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(head -1 "$T/.trava_unity/dono.txt" 2>/dev/null); tem de conter RODADA_b25 ou T26);"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_ABRIR" && falta="$falta livre $l0 GB <= $LIVRE_ABRIR;"
for f in b19/aplicar.py b19_corpo/aplicar.py b20/lote.py b23_fotos/fotos.py b25_fita/aplicar.py rodar.sh b20/t26_play_leve.cs; do [ -f "$PP/$f" ] || falta="$falta falta $f;"; done
for f in b25_fita/t26_molduras_custo.cs b25_fita/t26_molduras_religar.cs; do [ -f "$PP/$f" ] || log "AVISO (não bloqueia): falta $f — o custo das molduras não será medido"; done
[ ${#INI[@]} = 4 ] || falta="$falta não li o md5 dos 4 arquivos (Pipa.cs, CaudaFisica.cs, PipaParede.cs, t26_teste.cs);"
log "md5 do COMEÇO: $(md5s_txt "${INI[*]}")"
[ "${INI[*]}" = "${ORIG[*]}" ] && log "ponto de partida: os 4 arquivos são os ORIGINAIS" || log "ponto de partida: DIFERENTE dos originais (outra rodada deixou algo aplicado): aplico só o que falta e devolvo a ESTES md5"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA E SEM APLICAR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB"; fi
if [ $SECO = 1 ]; then echo "    + cp (os 4 arquivos do começo) rodada_b25_resultados/inicio_HHMMSS/   (cópia de segurança; só leitura do projeto)"; else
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
  [ $SECO = 1 ] || log "tudo aplicado [${PILHA[*]}; b19 --partes $B19P]: $(md5s_txt "$(md5s_agora)")"
  # log de rodada anterior não pode valer como o desta (a espera abaixo procura RESUMO no arquivo)
  if [ $SECO = 1 ]; then echo "    + mv medidas/${TAG}_log.txt medidas/${TAG}_casos.csv -> rodada_b25_resultados/*_anterior_HHMMSS (se existirem)"
    echo "    + (guarda o conteúdo atual de tools/.t26_lote.txt) ; echo \"$LOTE\" > tools/.t26_lote.txt"; else
    for f in ${TAG}_log.txt ${TAG}_casos.csv; do [ -f "$PP/medidas/$f" ] && mv "$PP/medidas/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done
    [ -f "$T/.t26_lote.txt" ] && { LOTE_TINHA=1; cp "$T/.t26_lote.txt" "$RES/lote_antes_$$.txt"; }
    echo "$LOTE" > "$T/.t26_lote.txt"; LOTE_POSTO=1; fi
  if abrir_unity && entrar_play; then
    play_leve; ir_vila
    custo_molduras
    x timeout 100 bash "$PP/rodar.sh" $TAG 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + timeout 100 bash t26_pipa_parede/rodar.sh $TAG 60 ; o teste espera os setores (3 a 30 s) e começa sozinho; espera RESUMO em medidas/${TAG}_log.txt (até $ESPERA_RESUMO s)"
    if [ $SECO = 1 ]; then echo "    + cp medidas/${TAG}_log.txt medidas/${TAG}_casos.csv rodada_b25_resultados/ ; conta as linhas \"b25 osso c\" e soma as classes das linhas \"b25 ossos:\""; else
      local i; for i in $(seq 1 $(( ESPERA_RESUMO / 3 ))); do grep -q RESUMO "$PP/medidas/${TAG}_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done
      cp "$PP/medidas/${TAG}_log.txt" "$RES/${TAG}_log.txt" 2>/dev/null; cp "$PP/medidas/${TAG}_casos.csv" "$RES/${TAG}_casos.csv" 2>/dev/null
      contar
    fi
  fi
}
# contagem: uma linha "b25 osso c<caso> k<osso> ... => CLASSE" por osso por caso M; uma linha "b25 ossos: DENTRO n | ..." por caso M
contar() {
  local L="$RES/${TAG}_log.txt" c
  [ -f "$L" ] || { nota "SEM LOG: medidas/${TAG}_log.txt não existe (o teste não gravou nada)"; return 0; }
  MEDIU=1; N_OSSO=$(grep -c "b25 osso c" "$L"); local ncont ncsv; ncont=$(grep -c "b25 ossos: " "$L"); ncsv=$(grep -c . "$RES/${TAG}_casos.csv" 2>/dev/null); ncsv=${ncsv:-0}
  nota "teste $TAG: $(grep -c . "$L") linhas no log; RESUMO $(grep -q RESUMO "$L" && echo sim || echo "NÃO (resta $(resta_play)s de Play, $(resta)s de total)"); linhas no csv (com o cabeçalho): $ncsv; fotos pedidas $(grep -c "^  foto b21_" "$L"), gravadas $(grep -c ": gravada" "$L")"
  nota "LINHAS POR OSSO (\"b25 osso c\"): $N_OSSO em $ncont casos M com contagem (esperado pelo PROVA: 28 por caso; 16 casos = 448); sem pontos: $(grep -c "b25 osso c.*cadeia sem pontos" "$L")"
  c=""; local k; for k in "DENTRO" "ASSENTADO" "VAO" "PONTE" "DE PE POR REGRA" "LARGO SOBRE PLANO" "DEITADO ALTO"; do c="$c$k $(grep "b25 osso c" "$L" | grep -c " => $k"), "; done
  nota "CLASSES (contadas nas linhas por osso, \" => CLASSE\"): ${c%, }"
  nota "CLASSES (soma das linhas \"b25 ossos:\" do próprio DiagOssos): $(somar_classes "$L")"
  grep "b23 setores:\|^RESUMO\|^fim:" "$L" 2>/dev/null | cut -c1-330 | while read -r l; do log "  $l"; done
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b25 osso\": o DiagOssos não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"
  return 0
}
somar_classes() {
  tr -d '\r' < "$1" | awk -F'b25 ossos: ' '/b25 ossos: /{ n=split($2,a," [|] "); for(i=1;i<=n;i++){ v=a[i]; sub(/ +$/,"",v); k=v; sub(/ [0-9]+$/,"",k); x=v; sub(/^.* /,"",x); if(!(k in s)) ord[++m]=k; s[k]+=x } }
    END{ if(m==0) printf "nenhuma linha"; for(i=1;i<=m;i++) printf "%s%s %d", (i>1?" | ":""), ord[i], s[ord[i]] }'
}
LOTE_POSTO=0
medir

# ---------------------------------------------------------------- fechar (sempre): sai do Play, fecha o Unity, desfaz, confere
EM_F=1; MUDO=0
log "== FECHAR$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela"; fechar_unity; }
if [ $SECO = 0 ] && unity_aberto && [ ${#PILHA[@]} -gt 0 ]; then PEND=1
  nota "PENDENTE GRAVE: o Unity não fechou — NÃO desfaço com ele aberto. Ficaram aplicados: [${PILHA[*]}] (b19 = --partes $B19P). Com ele fechado, --desfazer na ordem inversa: b25_fita/aplicar.py, b23_fotos/fotos.py, b20/lote.py, b19_corpo/aplicar.py, b19/aplicar.py --partes $B19P (só os da lista)."
else desfazer_cadeia; fi
if [ $SECO = 1 ]; then echo "    + (devolve tools/.t26_lote.txt ao conteúdo do começo; se não existia, esvazia)"
  echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum dos 4 arquivos = os do COMEÇO desta chamada"
else
  if [ $LOTE_POSTO = 1 ]; then if [ $LOTE_TINHA = 1 ]; then cp "$RES/lote_antes_$$.txt" "$T/.t26_lote.txt" && rm -f "$RES/lote_antes_$$.txt"; else : > "$T/.t26_lote.txt"; fi; log "tools/.t26_lote.txt devolvido ($(wc -c < "$T/.t26_lote.txt" | tr -d ' ') bytes)"; fi
  unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || { PEND=1; nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""; }
  conferir_md5_fim
  log "== RESUMO RODADA_b25: total $(agora)s, Play ${PLAY_USADO}s | mediu: $( [ $MEDIU = 1 ] && echo "sim ($N_OSSO linhas por osso)" || echo NÃO) | custo das molduras: $( [ $CUSTO_MEDIU = 1 ] && echo "tem a linha (molduras_custo.txt)" || echo "NÃO MEDIDO") | ponto de partida: $( [ "${INI[*]}" = "${ORIG[*]}" ] && echo originais || echo 'já com algo aplicado') | b19 desta chamada: --partes ${B19P:-nenhuma} | pendência: $( [ $PEND = 1 ] && echo SIM || echo não) | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (${TAG}_log.txt, ${TAG}_casos.csv, inicio_*/ = os 4 arquivos do começo, vigia_durante.txt); fotos em production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/"
  rm -f "$FLAG_E" "$FLAG_T"
fi
[ $PEND = 1 ] && exit 1
exit 0
