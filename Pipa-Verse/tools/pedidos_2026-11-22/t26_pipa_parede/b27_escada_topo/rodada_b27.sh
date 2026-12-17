#!/bin/bash
# 25/11/2026 (T26 b27_escada_topo) — DUAS RODADAS NUM SCRIPT. NUNCA RODOU DE VERDADE: só `bash -n` e `--seco`.
#   bash tools/pedidos_2026-11-22/t26_pipa_parede/b27_escada_topo/rodada_b27.sh [--seco] [--lote "w1 teto=13000"] [--sem-mirado]
#        PADRÃO = PROVA DA RABIOLA NA ESCADA 4027 (etapa R + F; teto 300 s, Play 240 s). Exige os colisores das escadas JÁ no disco
#        (do b26 ou da variante abaixo) e o t26_teste.cs com o laço (md5 d35f157f…). Por cima do teste: lote (b20) -> fotos (b23) ->
#        mirado (b27); no fim desfaz os três e confere o md5. Só grava em tools/ue/rs/t26_teste.cs (pelos aplicadores), nunca em Assets.
#        R  entra no Play, vai à Vila, roda o teste "b27" só no lote (padrão: parede w1 = Casa_G88_Laje, a do caso w1_V-45 que
#           entrou 11 mm na Casa_G36_EscadaMao_4027) + 4 casos MIRADOS nas mãos-francesas de cima e do meio da 4027
#           -> rodada_b27_resultados/b27_log.txt, b27_casos.csv, criterio.txt; fotos em production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/
#        CRITÉRIO (criterio.py): rabiola/pipa 0 mm no COLISOR e 0 mm na MALHA DESENHADA da escada 4027 = PASSA; senão diz quanto e onde.
#   bash .../rodada_b27.sh --topo-inteiro [--seco]
#        VARIANTE DO TOPO (etapa T + F; teto 600 s, Play 330 s) — NÃO É O DESENHO APROVADO, só roda com esta opção. Exige o Unity FECHADO.
#        T  aplicar_ignorar.py --aplicar (IgnorarJogador.cs NOVO em Assets) -> abre o Unity (compila) -> tira as caixas que houver
#           (t26_escada_topo_desfazer.cs) -> põe as caixas até laje - 0,05 com o componente (t26_escada_topo_aplicar.cs) -> Play leve +
#           subida DEPOIS (t26_escada_subida.cs desta pasta, regra da variante) + comparar_topo.py com o "antes" já medido.
#        F  SEM prova: tira as caixas da variante, REPÕE as do b26 se havia (b26_escada/t26_escada_colisor_aplicar.cs), fecha o
#           Unity e apaga o IgnorarJogador.cs. COM prova: ficam as caixas da variante e o .cs (decisão final do coordenador).
#        A prova da rabiola com a variante aplicada é a chamada PADRÃO, depois (outra entrada em Play).
#   Trava: tools/.trava_unity/dono.txt tem de conter RODADA_b27 (os aplicadores aceitam T26 ou RODADA).
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity, não entra em Play de novo)
ESCADAS="4027,4086"   # ids de Resources/escadas_mao.json (subida da variante)
ESCADA_PROVA="4027"   # escada do critério da rabiola e dos casos mirados
LOTE="w1 teto=13000"  # tools/.t26_lote.txt: w1 = Casa_G88_Laje (rodada_b21_resultados/b21_log.txt, linhas 6 e 9)
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z")
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
MD5_TESTE=d35f157f31c65a0fb646fc325f1b2ffa   # tools/ue/rs/t26_teste.cs com o laço (estado de 25/11)

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
B27="$PP/b27_escada_topo"; B26="$PP/b26_escada"; PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b27_resultados"; AND="$P22/RODADA_b27_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
GERADO="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"; QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
SCR="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; IGN_DEST="$SCR/Mundo/IgnorarJogador.cs"; IGN_GUID=70ef49fc614cc94a6b10e15316f46cfe
TESTE="$T/ue/rs/t26_teste.cs"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SECO=0; TOPO=0; MIRADO=1
USO="uso: rodada_b27.sh [--seco] [--lote \"w1 teto=13000\"] [--sem-mirado] | --topo-inteiro [--seco]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;; --topo-inteiro) TOPO=1;; --sem-mirado) MIRADO=0;; --lote) LOTE="$2"; shift;;
  *) echo "opção desconhecida: $1 ($USO)"; exit 2;; esac; shift; done
if [ $TOPO = 1 ]; then TETO_TOTAL=600; TETO_PLAY=330; else TETO_TOTAL=300; TETO_PLAY=240; fi   # s do começo até a etapa F; s somados de Play

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; APLICADO=0; PROVA_ESCADA=0; RSO=""; RESUMO=""
ABRIU=0; ABERTO=0; EM_F=0; MUDO=0; RAB=0; IGN=0; TIROU_B26=0; CRIT="não rodou"
MUDO_MAX=3            # tantas chamadas seguidas sem resposta = Unity travado: vai para o fechamento
FLAG_E="$RES/estouro_$$.flag"; FLAG_T="$RES/teto_$$.flag"
[ $SECO = 1 ] || mkdir -p "$RES"
# ---------------------------------------------------------------- funções copiadas de b26_escada/rodada_b26.sh (que as copiou do b21/rodada_b21.sh)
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
  if [ $SECO = 1 ]; then echo "    + sed \"s#@ARG@#$1 $ESCADAS#\" b27_escada_topo/t26_escada_subida.cs > b27_escada_topo/_r_escada_subida.cs"; else
    sed "s#@ARG@#$1 $ESCADAS#" "$B27/t26_escada_subida.cs" > "$B27/_r_escada_subida.cs"; : > "$B27/escada_subida_estado.txt"; fi
  rs "$PPU/b27_escada_topo/_r_escada_subida.cs" 60; log "subida $1: $RSO"
  [ $SECO = 1 ] && { echo "    + (espera até 150 s por FIM em b27_escada_topo/escada_subida_estado.txt; copia b27_escada_topo/escada_subida_$1.txt e escada_subida_$1_amostras.csv para rodada_b27_resultados/)"; return 0; }
  for i in $(seq 1 50); do grep -q " FIM " "$B27/escada_subida_estado.txt" 2>/dev/null && { ok=0; break; }; parou && break; sleep 3; done
  cp "$B27/escada_subida_$1.txt" "$RES/escada_subida_$1.txt" 2>/dev/null
  cp "$B27/escada_subida_$1_amostras.csv" "$RES/escada_subida_$1_amostras.csv" 2>/dev/null
  log "subida $1: $( [ $ok = 0 ] && echo terminou || echo 'NÃO TERMINOU (sem FIM)') — $(tail -1 "$B27/escada_subida_estado.txt" 2>/dev/null)"
  grep "^escada " "$B27/escada_subida_$1.txt" 2>/dev/null | cut -c1-900 | while read -r l; do log "  $l"; done
  [ $ok = 0 ] && [ "$(grep -c '^DADO;'"$1"';[0-9]' "$B27/escada_subida_$1.txt" 2>/dev/null)" -ge 1 ]
}
caixas_no_disco() { grep -rl --include=*.unity "T26_ColisorEscada" "$GERADO" 2>/dev/null | wc -l | tr -d ' '; }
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
cenas_com_guid() { grep -rl --include=*.unity "$IGN_GUID" "$GERADO" 2>/dev/null | wc -l | tr -d ' '; }
desfazer_escadas() {
  log "DESFAZENDO os colisores das escadas (fora do Play)"
  rs "$PPU/b27_escada_topo/t26_escada_topo_desfazer.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"
  local n; n=$( [ $SECO = 1 ] && echo 0 || caixas_no_disco )
  if [ "$n" = "0" ]; then nota "colisores das escadas DESFEITOS: 0 cenas com T26_ColisorEscada no disco"; APLICADO=0
  else nota "PENDENTE: $n cenas ainda têm T26_ColisorEscada no disco (cópias de antes em rodada_b27_resultados/cenas_escada_antes/)"; fi
}
rab_desfazer() {   # ordem inversa da aplicação; só mexe em tools/ue/rs/t26_teste.cs (não precisa fechar o Unity)
  [ $RAB = 1 ] || return 0; log "desfazendo os patches do teste (mirado -> fotos -> lote)"
  x python "$B27/mirado.py" --desfazer || nota "mirado.py --desfazer FALHOU: as fotos e o lote não desfazem por cima (ver md5 no fim)"
  x python "$PP/b23_fotos/fotos.py" --desfazer || nota "b23_fotos/fotos.py --desfazer FALHOU: o lote não desfaz por cima (ver md5 no fim)"
  x python "$PP/b20/lote.py" --desfazer || nota "b20/lote.py --desfazer FALHOU (ver md5 no fim)"
  if [ $SECO = 1 ]; then echo "    + : > tools/.t26_lote.txt ; : > tools/.t26_mirado.txt (esvazia)"; else : > "$T/.t26_lote.txt"; : > "$T/.t26_mirado.txt"; fi; RAB=0
}

# ---------------------------------------------------------------- conferências antes de abrir
log "== RODADA_b27 início ($( [ $TOPO = 1 ] && echo 'VARIANTE TOPO INTEIRO: etapas T + F' || echo "PROVA DA RABIOLA NA ESCADA $ESCADA_PROVA: etapas R + F, lote [$LOTE]$( [ $MIRADO = 1 ] && echo ' + mirados' )"), teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
falta=""
grep -q "RODADA_b27" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null | head -1));"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_MIN" && falta="$falta livre $l0 GB <= $LIVRE_MIN;"
ND0=$(caixas_no_disco); NG0=$(cenas_com_guid)
if [ $TOPO = 0 ]; then
  [ -f "$B27/mirado.py" ] && [ -f "$B27/criterio.py" ] && [ -f "$PP/b20/lote.py" ] && [ -f "$PP/b23_fotos/fotos.py" ] && [ -f "$PP/rodar.sh" ] && [ -f "$PP/b20/t26_play_leve.cs" ] || falta="$falta falta script;"
  [ "$(md5_de "$TESTE")" = "$MD5_TESTE" ] || falta="$falta tools/ue/rs/t26_teste.cs não é o com o laço (md5 $(md5_de "$TESTE"), esperado $MD5_TESTE);"
  [ "$ND0" = "0" ] && falta="$falta NÃO há colisores de escada no disco (0 cenas com T26_ColisorEscada): rodar antes o b26_escada/rodada_b26.sh ou esta com --topo-inteiro;"
  [ "$NG0" != "0" ] && [ ! -f "$IGN_DEST" ] && falta="$falta $NG0 cenas usam o IgnorarJogador mas o .cs não está em Assets;"
else
  [ -f "$B27/aplicar_ignorar.py" ] && [ -f "$B27/IgnorarJogador.cs" ] && [ -f "$B27/t26_escada_topo_aplicar.cs" ] && [ -f "$B27/t26_escada_topo_desfazer.cs" ] && [ -f "$B27/t26_escada_subida.cs" ] && [ -f "$B27/comparar_topo.py" ] && [ -f "$B27/comparar.py" ] && [ -f "$PP/b20/t26_play_leve.cs" ] || falta="$falta falta script (python montar_topo.py gera os .cs);"
  [ $SECO = 0 ] && unity_aberto && falta="$falta --topo-inteiro exige o Unity FECHADO (o .cs novo entra em Assets com ele fechado);"
  [ -e "$IGN_DEST" ] || [ "$NG0" != "0" ] && falta="$falta a variante já está (em parte) aplicada: IgnorarJogador.cs $( [ -e "$IGN_DEST" ] && echo existe || echo 'não existe'), $NG0 cenas com o componente;"
  for a in "$RES/escada_subida_antes.txt" "$P22/rodada_b26_resultados/escada_subida_antes.txt" "$P22/rodada_b21_resultados/escada_subida_antes.txt"; do [ -s "$a" ] && { ANTES="$a"; break; }; done
  [ -n "$ANTES" ] || falta="$falta sem a subida 'antes' medida (rodada_b27/b26/b21_resultados/escada_subida_antes.txt);"
fi
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB, $ND0 cenas com T26_ColisorEscada ($NG0 com IgnorarJogador = $( [ "$NG0" = "0" ] && echo 'desenho do b26' || echo 'variante topo inteiro'))"; fi
if [ $SECO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

# ---------------------------------------------------------------- R: prova da rabiola na escada (padrão)
etapa_R() {
  log "== ETAPA R: rabiola na escada $ESCADA_PROVA — patches do teste (lote -> fotos$( [ $MIRADO = 1 ] && echo ' -> mirado')), Play na Vila, teste 'b27' no lote [$LOTE]"
  log "  CRITÉRIO: 0 mm no colisor E 0 mm na malha desenhada da escada $ESCADA_PROVA em todos os casos medidos (w1_V-45 obrigatório) = PASSA; senão diz quanto e onde"
  RAB=1
  x python "$PP/b20/lote.py" --aplicar || { nota "b20/lote.py --aplicar FALHOU: a prova não roda (sem o lote o teste rodaria os 48 casos)"; return 0; }
  x python "$PP/b23_fotos/fotos.py" --aplicar || nota "b23_fotos/fotos.py --aplicar FALHOU: a rabiola roda SEM as fotos novas e SEM a espera dos setores"
  if [ $MIRADO = 1 ]; then x python "$B27/mirado.py" --aplicar || { nota "mirado.py --aplicar FALHOU: a prova fica só com a parede w1"; MIRADO=0; }; fi
  if [ $SECO = 1 ]; then echo "    + mv medidas/b27_log.txt medidas/b27_casos.csv -> rodada_b27_resultados/*_anterior_HHMMSS (se existirem)"
    echo "    + echo \"$LOTE\" > tools/.t26_lote.txt ; echo \"$( [ $MIRADO = 1 ] && echo "$ESCADA_PROVA" )\" > tools/.t26_mirado.txt"
  else
    for f in b27_log.txt b27_casos.csv; do [ -f "$PP/medidas/$f" ] && mv "$PP/medidas/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done
    echo "$LOTE" > "$T/.t26_lote.txt"; if [ $MIRADO = 1 ]; then echo "$ESCADA_PROVA" > "$T/.t26_mirado.txt"; else : > "$T/.t26_mirado.txt"; fi
    log "  teste com os patches: md5 $(md5_de "$TESTE")"
  fi
  if abrir_unity && entrar_play; then
    play_leve; ir_vila; log "jogador na Vila ($VILA)"
    if ! parou && [ "$(resta)" -ge 40 ] && [ "$(resta_play)" -ge 40 ] || [ $SECO = 1 ]; then
      x timeout 100 bash "$PP/rodar.sh" b27 60 > /dev/null 2>&1
      [ $SECO = 1 ] && echo "    + timeout 100 bash t26_pipa_parede/rodar.sh b27 60 ; o teste espera os setores (3 a 30 s) e começa sozinho; espera RESUMO em medidas/b27_log.txt (até o teto)"
      if [ $SECO = 0 ]; then for i in $(seq 1 140); do grep -q RESUMO "$PP/medidas/b27_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done; fi
    else nota "o teste da rabiola NÃO rodou: resta $(resta)s total e $(resta_play)s de Play (precisa 40/40)"; fi
  fi
  sair_play   # antes de ler o log: se o teto cortou o teste, sair do Play faz o teste gravar o que mediu (Fim "saiu do Play")
  [ $SECO = 1 ] || sleep 3
  if [ $SECO = 1 ]; then echo "    + cp medidas/b27_log.txt medidas/b27_casos.csv rodada_b27_resultados/ ; python b27_escada_topo/criterio.py rodada_b27_resultados/b27_log.txt $ESCADA_PROVA$( [ $MIRADO = 1 ] && echo ' --mirado') > rodada_b27_resultados/criterio.txt"
  else
    cp "$PP/medidas/b27_log.txt" "$RES/b27_log.txt" 2>/dev/null; cp "$PP/medidas/b27_casos.csv" "$RES/b27_casos.csv" 2>/dev/null
    if [ -s "$RES/b27_log.txt" ]; then
      grep "b23 setores:\|b20 lote:\|b27 mirado\|^RESUMO\|^fim:" "$RES/b27_log.txt" 2>/dev/null | cut -c1-330 | while read -r l; do log "  $l"; done
      grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$RES/b27_log.txt" 2>/dev/null && nota "rabiola: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$RES/b27_log.txt" | cut -c1-300)"
      c=$(PYTHONIOENCODING=utf-8 python "$B27/criterio.py" "$RES/b27_log.txt" "$ESCADA_PROVA" $( [ $MIRADO = 1 ] && echo --mirado ) 2>&1); cr=$?; echo "$c" > "$RES/criterio.txt"
      echo "$c" | cut -c1-420 | while read -r l; do log "  $l"; done
      case $cr in 0) CRIT="PASSA";; 1) CRIT="NÃO PASSA";; *) CRIT="SEM PROVA";; esac
      nota "RABIOLA NA ESCADA $ESCADA_PROVA ($( [ "$NG0" = "0" ] && echo 'caixas do b26, topo em laje-0,60' || echo 'variante topo inteiro, laje-0,05')): $(echo "$c" | grep -m1 '^CRITÉRIO' | cut -c1-400); fotos pedidas $(grep -c "^  foto " "$RES/b27_log.txt"), gravadas $(grep -c ": gravada" "$RES/b27_log.txt")"
    else CRIT="SEM PROVA"; nota "RABIOLA NA ESCADA $ESCADA_PROVA: SEM PROVA — o teste não gravou medidas/b27_log.txt"; fi
  fi
}

# ---------------------------------------------------------------- T: variante topo inteiro (só com --topo-inteiro)
etapa_T() {
  log "== ETAPA T: VARIANTE TOPO INTEIRO — IgnorarJogador.cs em Assets, caixas até laje-0,05 com o componente, subida DEPOIS"
  x python "$B27/aplicar_ignorar.py" --aplicar || { nota "aplicar_ignorar.py --aplicar FALHOU: nada da variante foi aplicado"; return 0; }
  IGN=1
  abrir_unity || return 0
  if [ "$ND0" != "0" ]; then
    log "  tirando as $ND0 cenas de caixas que já existem (do b26) para pôr as da variante"
    rs "$PPU/b27_escada_topo/t26_escada_topo_desfazer.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"; TIROU_B26=1
    if [ $SECO = 0 ] && [ "$(caixas_no_disco)" != "0" ]; then nota "as caixas do b26 NÃO saíram todas ($(caixas_no_disco) cenas): a variante não foi aplicada"; return 0; fi
  fi
  parou && return 0
  if [ "$(resta)" -lt 330 ] || [ "$(resta_play)" -lt 280 ]; then nota "ETAPA T: sem tempo para aplicar e provar (resta $(resta)s total, $(resta_play)s de Play; precisa 330/280). Nada aplicado."; return 0; fi
  rs "$PPU/b27_escada_topo/t26_escada_topo_aplicar.cs" 240; APLICADO=1
  log "  $(echo "$RSO" | cut -c1-500)"; log "  cenas com T26_ColisorEscada: $( [ $SECO = 1 ] && echo '(seco)' || caixas_no_disco); com IgnorarJogador: $( [ $SECO = 1 ] && echo '(seco)' || cenas_com_guid)"
  if [ $SECO = 0 ] && [ "$(cenas_com_guid)" = "0" ]; then nota "nenhuma cena ficou com o componente IgnorarJogador: sem variante para provar"; return 0; fi
  if entrar_play; then
    ir_vila; log "jogador na Vila ($VILA)"; play_leve
    if ! parou && subida depois; then
      if [ $SECO = 1 ]; then echo "    + python b27_escada_topo/comparar_topo.py <antes medido> rodada_b27_resultados/escada_subida_depois.txt"; PROVA_ESCADA=1
      else c=$(PYTHONIOENCODING=utf-8 python "$B27/comparar_topo.py" "$ANTES" "$RES/escada_subida_depois.txt" 2>&1); cr=$?; echo "$c" > "$RES/escada_comparacao.txt"
        echo "$c" | cut -c1-500 | while read -r l; do log "  $l"; done
        [ $cr = 0 ] && PROVA_ESCADA=1; fi
    fi
  fi
  sair_play
  [ $PROVA_ESCADA = 1 ] && nota "VARIANTE TOPO INTEIRO: subida/descida = antes (alturas, tempos, posição na laje) e PASSOU pela regra da variante — caixas e IgnorarJogador.cs FICAM (decisão final do coordenador; falta a prova da rabiola: rodar de novo sem --topo-inteiro)" || nota "VARIANTE TOPO INTEIRO: sem prova (diferente, não passou ou não mediu) — desfazer na etapa F"
}

ANTES="${ANTES:-}"
if ! parou; then if [ $TOPO = 1 ]; then etapa_T; else etapa_R; fi; fi

# ---------------------------------------------------------------- F: fechar (sempre)
EM_F=1; MUDO=0
log "== ETAPA F: fechar$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
rab_desfazer
if [ $TOPO = 1 ] && [ $PROVA_ESCADA != 1 ] && { [ $APLICADO = 1 ] || [ $TIROU_B26 = 1 ]; }; then
  if [ $SECO = 0 ] && ! unity_aberto; then   # a guarda fechou o Unity: só reabre (sem Play) se a memória deixar
    if [ ! -e "$T/.PARAR_MEMORIA" ] && ! menor_igual "$(livre)" "$LIVRE_MIN"; then abrir_unity
    else nota "PENDENTE GRAVE: variante aplicada SEM PROVA (ou caixas do b26 tiradas) e sem memória para reabrir o Unity. Depois, com o Unity aberto e fora do Play: bash tools/rs.sh \"$PPU/b27_escada_topo/t26_escada_topo_desfazer.cs\" 240 ; bash tools/rs.sh \"$PPU/b26_escada/t26_escada_colisor_aplicar.cs\" 240 ; fechar o Unity ; python b27_escada_topo/aplicar_ignorar.py --desfazer"; fi
  fi
  if [ $SECO = 1 ] || unity_aberto; then
    [ $APLICADO = 1 ] && desfazer_escadas
    if [ $TIROU_B26 = 1 ] && { [ $SECO = 1 ] || [ "$(caixas_no_disco)" = "0" ]; }; then
      log "REPONDO as caixas do b26 (b26_escada/t26_escada_colisor_aplicar.cs; saídas dele em rodada_b26_resultados/)"
      rs "$PPU/b26_escada/t26_escada_colisor_aplicar.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"
      n=$( [ $SECO = 1 ] && echo "$ND0" || caixas_no_disco ); [ "$n" != "0" ] && nota "caixas do b26 REPOSTAS: $n cenas com T26_ColisorEscada (eram $ND0)" || nota "PENDENTE: as caixas do b26 NÃO voltaram (0 cenas). Repor: bash tools/rs.sh \"$PPU/b26_escada/t26_escada_colisor_aplicar.cs\" 240"
    fi
  fi
fi
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela (foi esta rodada que abriu)"; fechar_unity; }
if [ $TOPO = 1 ] && [ $IGN = 1 ] && [ $PROVA_ESCADA != 1 ]; then
  if [ $SECO = 0 ] && unity_aberto; then nota "PENDENTE: o Unity não fechou — IgnorarJogador.cs continua em Assets. Com ele fechado: python tools/pedidos_2026-11-22/t26_pipa_parede/b27_escada_topo/aplicar_ignorar.py --desfazer"
  else x python "$B27/aplicar_ignorar.py" --desfazer && { [ $SECO = 1 ] || nota "IgnorarJogador.cs e o .meta APAGADOS de Assets (variante sem prova)"; } || nota "PENDENTE: aplicar_ignorar.py --desfazer FALHOU (alguma cena ainda usa o componente?) — ver a saída acima"; fi
fi
if [ $SECO = 1 ]; then echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum tools/ue/rs/t26_teste.cs = $MD5_TESTE"
else
  [ $ABRIU = 1 ] && unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""
  if [ $TOPO = 0 ]; then
    [ "$(md5_de "$TESTE")" = "$MD5_TESTE" ] && log "md5: tools/ue/rs/t26_teste.cs de volta a $MD5_TESTE" || nota "MD5 DIFERENTE: tools/ue/rs/t26_teste.cs = $(md5_de "$TESTE") (esperado $MD5_TESTE). Com a trava: --desfazer nesta ordem: b27_escada_topo/mirado.py, b23_fotos/fotos.py, b20/lote.py"
  fi
  log "md5 (só leitura): Pipa.cs $(md5_de "$SCR/Pipa.cs") PipaParede.cs $(md5_de "$SCR/PipaParede.cs") CaudaFisica.cs $(md5_de "$SCR/CaudaFisica.cs")"
  nd=$(caixas_no_disco)
  log "== RESUMO RODADA_b27 ($( [ $TOPO = 1 ] && echo 'variante topo inteiro' || echo 'prova da rabiola na escada')): total $(agora)s, Play ${PLAY_USADO}s | $( [ $TOPO = 1 ] && echo "variante $( [ $PROVA_ESCADA = 1 ] && echo 'COM prova (fica)' || echo 'sem prova (desfeita)')" || echo "critério: $CRIT") | colisores de escada no disco: $nd cenas, $(cenas_com_guid) com IgnorarJogador; IgnorarJogador.cs em Assets: $( [ -e "$IGN_DEST" ] && echo sim || echo não) | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (b27_log.txt, b27_casos.csv, criterio.txt | escada_subida_depois.txt, escada_subida_depois_amostras.csv, escada_comparacao.txt, cenas_escada_antes/, vigia_durante.txt)"
  rm -f "$FLAG_E" "$FLAG_T"
fi
exit 0
