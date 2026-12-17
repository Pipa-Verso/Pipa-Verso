#!/bin/bash
# 24/11/2026 (T26 b21) — A NOSSA VEZ NO UNITY EM UM COMANDO, com relógio e guarda. Rodar em primeiro plano, com a trava já nossa
# (tools/.trava_unity/dono.txt contendo "RODADA_b21"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b21/rodada_b21.sh"
#   opções: --seco (só imprime os comandos, não executa nada)   --so-etapas A,B,C (F sempre roda)   --com-rabiola (liga a etapa D)
#           --com-golpe (liga a etapa E; a trava tem de conter também "T23": dono.txt = "RODADA_b21 T23 T26"; tetos 1380/900 s)
#   rabiola + golpe numa vez de 25 min:  --so-etapas "" --com-rabiola --com-golpe      (sem A/B/C o Unity só abre depois de aplicar)
# Etapas:  A  Play na Vila: memória NORMAL (60 s) -> play leve -> memória LEVE (60 s) -> subida das escadas "antes"; sai do Play
#          B  fora do Play: aplica os colisores das escadas (b20_escada/t26_escada_colisor_aplicar.cs)   [só com o "antes" medido]
#          C  Play leve: subida "depois"; compara com o "antes" (comparar.py). Igual = colisores FICAM; senão F desfaz.
#          D  (só com --com-rabiola, tempo e livre >= LIVRE_RABIOLA) rabiola em lote: b19 -> b19_corpo -> lote -> b23_fotos (fotos por
#             FotoProva + espera dos setores); SEMPRE desfeita no fim, na ordem inversa
#          E  (só com --com-golpe, depois da D, com >= 6 min de total e livre >= LIVRE_GOLPE) 1º golpe do T23: novo5/aplicar.py,
#             teste r18; SEMPRE desfeita. Sem tempo/memória: registra "golpe não coube" e fecha.
#          F  sai do Play; desfaz o que ficou sem prova; fecha o Unity pela janela; QualitySettings; cmp do save; md5; resumo
# Prioridade se o tempo apertar: memória -> escadas -> rabiola. Não mata processo; não apaga pasta; não grava o save.
# 24/11 22:40 — ORDEM NOVA e opções novas:   G -> D -> A,B,C -> E -> F   (cada uma só se estiver ligada)
#   --com-molduras          etapa G (sem Play, logo depois de abrir o Unity, antes de tudo): recoloca os colisores das molduras de janela
#                           (b19/t26_guarnicoes_colisor_aplicar.cs; esperado 0 -> 454 MeshCollider em 16 cenas Perto_*). Antes: copia as 16
#                           cenas + .meta para rodada_b21_resultados/cenas_molduras_antes/ e conta no disco (b20/contar_disco.py); depois:
#                           conta de novo. NÃO é desfeita no fechamento (o resumo traz o comando de desfazer).
#   --partes-rabiola P      P = laco (laço + corpo, SEM a fita: CaudaFisica.cs não é tocado) ou laco,fita (padrão)
#   --sem-memoria           a etapa A não mede a memória (2 x 66 s): só play leve + subida ANTES
#   etapa E (--com-golpe)   teste r19; depois do novo5 aplica também, SE existir e casar (--conferir = código 0), o patch só do teste
#                           t23_chao_unity/novo6/aplicar.py; desfaz na ordem inversa (novo6, novo5); espera o RESUMO até 330 s
#   A etapa D agora vem ANTES das escadas (aplica com o Unity fechado, abre, Play, teste, fecha, desfaz; as escadas reabrem o Unity).
#   Vez completa (até 25 min; trava "RODADA_b21 T23 T26"):
#     --so-etapas A,B,C --com-molduras --com-rabiola --partes-rabiola laco --sem-memoria --com-golpe
#   Tetos: 780/600 s; escadas + rabiola 960/780 s; + molduras 1080/780 s; com --com-golpe 1380/900 s.
TETO_TOTAL=780        # s (13 min) do começo do script até entrar na etapa F
TETO_PLAY=600         # s (10 min) somados de Play
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity, não entra em Play de novo)
LIVRE_RABIOLA=9       # GB livres mínimos para a etapa D
LIVRE_GOLPE=9         # GB livres mínimos para a etapa E
GOLPE_MIN_TOTAL=360   # s de total que têm de restar para a etapa E começar (6 min)
GOLPE_ESPERA=330      # s de espera pelo RESUMO do teste do golpe (24/11 22:45: o teste com o novo6 é mais lento; eram 210)
MOLDURAS_ESPERADO=454 # MeshCollider nossos nas molduras de janela depois da etapa G (16:15 de 24/11: 454 em 16 cenas)
MD5_GOLPE_ANTIGO="89c421f78b384b72990a0040e179d7b1 56e851a62a3f2a7e89644fbd3af60c52 b4d6460f71242480819943ad9d470c2a"   # CorpoLuta.cs ReacaoNpc.cs t23_chao_diag.cs
MD5_GOLPE_NOVO5="4e9849b4f6ad5db93ac764b23569786d d422fc56057b3c658447615ad2375ce0 81842360c42081d1bcaaaffa6343b485"    # os mesmos, com o novo5 aplicado (22:31; revertido às 22:37, commit cf0a6d779)
GOLPE_TAG=r19; GOLPE_NOME="Adolescente no topo da escadaria"   # t23_chao_diag.cs "<tag> <morador>"
ESCADAS="4027,4086"   # ids de Resources/escadas_mao.json
VILA="ir 4.84 52.04"  # ponto parado na Vila (t26_teste.cs "ir x z")
LOTE="* teto=13000"   # 24/11 21:25: TODOS os casos (47 levaram ~2,3 min na rodada b18); teto alto porque a guarda real é a memória LIVRE do PC (shell)
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
T23="$T/pedidos_2026-11-19/t23_chao_unity"; RESU="$RU/tools/pedidos_2026-11-22/rodada_b21_resultados"
B21="$PP/b21"; PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b21_resultados"; AND="$P22/RODADA_b21_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
GERADO="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"; QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SETORES="$GERADO/Cidade/Setores"; LISTA_MOLD="$P22/rodada_b19_resultados/cenas_alteradas_D.txt"
SECO=0; ETAPAS="A,B,C"; RABIOLA=0; GOLPE=0; PARTES="laco,fita"; SEM_MEM=0; MOLDURAS=0
USO="uso: rodada_b21.sh [--seco] [--so-etapas A,B,C] [--sem-memoria] [--com-molduras] [--com-rabiola] [--partes-rabiola laco|laco,fita] [--com-golpe]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;; --com-rabiola) RABIOLA=1;; --com-golpe) GOLPE=1;; --so-etapas) ETAPAS="$2"; shift;;
  --sem-memoria) SEM_MEM=1;; --com-molduras) MOLDURAS=1;;
  --partes-rabiola) PARTES="$2"; shift;;
  *) echo "opção desconhecida: $1 ($USO)"; exit 2;; esac; shift; done
case "$PARTES" in laco|laco,fita) ;; *) echo "--partes-rabiola tem de ser laco ou laco,fita (veio: \"$PARTES\"). $USO"; exit 2;; esac
quer() { case ",$ETAPAS," in *",$1,"*) return 0;; esac; return 1; }
quer_abc() { quer A || quer B || quer C; }
if [ $GOLPE = 1 ]; then TETO_TOTAL=1380; TETO_PLAY=990          # vez de 25 min: 23 min até entrar no fechamento, 15 min de Play
elif [ $RABIOLA = 1 ] && quer_abc; then TETO_TOTAL=960; TETO_PLAY=780; [ $MOLDURAS = 1 ] && TETO_TOTAL=1080   # escadas + rabiola: 16 min (18 com as molduras)
elif [ $MOLDURAS = 1 ]; then TETO_TOTAL=$(( TETO_TOTAL + 120 )); fi

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; APLICADO=0; PROVA_ESCADA=0; RAB=0; GOL=0; N6=0; RSO=""; RESUMO=""
ANTES_OK=0; MEM_OK=0; ABRIU=0; ABERTO=0; EM_F=0; MUDO=0; MOLD_N=""; MOLD_TXT=""   # ABERTO = o Unity está aberto por nós agora; MUDO = chamadas seguidas ao Unity sem resposta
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
  if [ $SECO = 0 ] && unity_aberto; then log "Unity já estava aberto neste projeto: uso o que está (não confirmo -force-d3d11)"
  else log "abrindo o Unity -force-d3d11"; if [ $SECO = 1 ]; then echo "    + \"$UNITY\" -projectPath \"$R/PipaVerse-Unity63\" -force-d3d11 &"; else "$UNITY" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 & fi; fi
  ABRIU=1; local i
  for i in $(seq 1 30); do MUDO=0; dorme 6 || return 1; rs so_play.cs 20; tem "compilando=False" && break; done; MUDO=0
  tem "compilando=False" || { nota "Unity NÃO ficou pronto (30 tentativas) ($RSO)"; return 1; }
  local n=0; [ $SECO = 1 ] || n=$(grep -c "error CS" "$EDLOG" 2>/dev/null); n=${n:-0}
  log "Unity pronto ($RSO), 'error CS' no Editor.log: $n | $(vig)"
  [ "$n" = "0" ] || { nota "há $n 'error CS' no Editor.log: não sigo"; return 1; }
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
medir_mem() {   # $1 = normal | leve   -> $RES/memoria_play_$1.txt (60 s, amostra a cada 2 s)
  local n0=0; [ -f "$PP/b20/memoria_play.txt" ] && n0=$(wc -l < "$PP/b20/memoria_play.txt")
  log "MEMÓRIA $1: início | vigia: $(vig)"
  rs "$PPU/b20/t26_memoria_play.cs" 30; log "  $RSO"
  dorme 66 || { log "MEMÓRIA $1 interrompida"; }
  if [ $SECO = 1 ]; then echo "    + tail -n +N b20/memoria_play.txt > rodada_b21_resultados/memoria_play_$1.txt"; else
    tail -n +$(( n0 + 1 )) "$PP/b20/memoria_play.txt" > "$RES/memoria_play_$1.txt" 2>/dev/null
    echo "vigia no fim da medida ($1): $(vig)" >> "$RES/memoria_play_$1.txt"; fi
  log "MEMÓRIA $1: fim ($( [ $SECO = 1 ] && echo "seco: 0" || wc -l < "$RES/memoria_play_$1.txt") linhas) | vigia: $(vig)"
}
subida() {   # $1 = antes | depois  -> $RES/escada_subida_$1.txt ; devolve 0 se o script terminou (FIM)
  local i ok=1
  if [ $SECO = 1 ]; then echo "    + sed \"s#@ARG@#$1 $ESCADAS#\" b21/t26_escada_subida.cs > b21/_r_escada_subida.cs"; else
    sed "s#@ARG@#$1 $ESCADAS#" "$B21/t26_escada_subida.cs" > "$B21/_r_escada_subida.cs"; : > "$B21/escada_subida_estado.txt"; fi
  rs "$PPU/b21/_r_escada_subida.cs" 60; log "subida $1: $RSO"
  [ $SECO = 1 ] && { echo "    + (espera até 150 s por FIM em b21/escada_subida_estado.txt; copia b21/escada_subida_$1.txt para rodada_b21_resultados/)"; return 0; }
  for i in $(seq 1 50); do grep -q " FIM " "$B21/escada_subida_estado.txt" 2>/dev/null && { ok=0; break; }; parou && break; sleep 3; done
  cp "$B21/escada_subida_$1.txt" "$RES/escada_subida_$1.txt" 2>/dev/null
  log "subida $1: $( [ $ok = 0 ] && echo terminou || echo 'NÃO TERMINOU (sem FIM)') — $(tail -1 "$B21/escada_subida_estado.txt" 2>/dev/null)"
  grep "^escada " "$B21/escada_subida_$1.txt" 2>/dev/null | cut -c1-400 | while read -r l; do log "  $l"; done
  [ $ok = 0 ] && [ "$(grep -c '^DADO;'"$1"';[0-9]' "$B21/escada_subida_$1.txt" 2>/dev/null)" -ge 1 ]
}
caixas_no_disco() { grep -rl --include=*.unity "T26_ColisorEscada" "$GERADO" 2>/dev/null | wc -l | tr -d ' '; }
desfazer_escadas() {
  log "DESFAZENDO os colisores das escadas (fora do Play)"
  rs "$PPU/b20_escada/t26_escada_colisor_desfazer.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"
  local n; n=$( [ $SECO = 1 ] && echo 0 || caixas_no_disco )
  if [ "$n" = "0" ]; then nota "colisores das escadas DESFEITOS: 0 cenas com T26_ColisorEscada no disco"; APLICADO=0
  else nota "PENDENTE: $n cenas ainda têm T26_ColisorEscada no disco (cópias de antes em rodada_b20_resultados/cenas_escada_antes/)"; fi
}
md5_de() { md5sum "$1" 2>/dev/null | cut -c1-32; }
conferir_md5() {
  local ok=1 f m g
  while read -r m f; do [ "$(md5_de "$R/$f")" = "$m" ] || { ok=0; nota "MD5 DIFERENTE: $f = $(md5_de "$R/$f") (esperado $m)"; }; done <<EOF
0ba02eacba5d93877cc348c128f3c556 PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs
f93e3085d8fc8dc0fdf36a1a0d1e83a5 PipaVerse-Unity63/Assets/PipaVerse/Scripts/CaudaFisica.cs
c0c8a6af70e77946194fe64cfb4081a5 PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaParede.cs
f41e98c6263c2edd53b96252012dd7f0 tools/ue/rs/t26_teste.cs
EOF
  # os 3 do golpe: o esperado é o estado em que estavam no começo desta chamada (GOLPE_ESP); com --com-golpe o começo tem de ser "de antes do novo5"
  g=$(golpe_md5_agora)
  [ "$g" = "$GOLPE_ESP" ] || { ok=0; nota "MD5 DIFERENTE nos arquivos do golpe (CorpoLuta.cs ReacaoNpc.cs t23_chao_diag.cs): $g (esperado: $GOLPE_ESP = $(golpe_estado "$GOLPE_ESP"))"; }
  [ $ok = 1 ] && log "md5 conferidos: Pipa.cs, CaudaFisica.cs, PipaParede.cs, t26_teste.cs = os originais; CorpoLuta.cs, ReacaoNpc.cs, t23_chao_diag.cs = $(golpe_estado "$g") (o esperado nesta chamada)"; [ $ok = 1 ]
}
golpe_md5_agora() { echo "$(md5_de "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CorpoLuta.cs") $(md5_de "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/ReacaoNpc.cs") $(md5_de "$T/ue/rs/t23_chao_diag.cs")"; }
golpe_estado() { case "$1" in "$MD5_GOLPE_NOVO5") echo "novo5 APLICADO";; "$MD5_GOLPE_ANTIGO") echo "de antes do novo5";; *) echo "NEM o de antes NEM o novo5";; esac; }
# contar_molduras <antes|depois> <valor no --seco>  -> MOLD_N = MeshCollider nossos nas molduras, contados no disco (só leitura)
contar_molduras() {
  if [ $SECO = 1 ]; then echo "    + python b20/contar_disco.py --saida rodada_b21_resultados/molduras_contagem_$1.txt"; MOLD_N=$2; return 0; fi
  python "$PP/b20/contar_disco.py" --saida "$RES/molduras_contagem_$1.txt" > /dev/null 2>&1
  MOLD_N=$(sed -n 's/^TOTAL:.*MeshCollider NOSSOS \([0-9][0-9]*\);.*/\1/p' "$RES/molduras_contagem_$1.txt" 2>/dev/null | head -1)
  log "molduras $1 (disco): $(grep -m1 '^TOTAL:' "$RES/molduras_contagem_$1.txt" 2>/dev/null | cut -c1-200)"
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
GOLPE_INI=$(golpe_md5_agora); GOLPE_ESP="$GOLPE_INI"
log "== RODADA_b21 início (ordem:$( [ $MOLDURAS = 1 ] && echo ' G')$( [ $RABIOLA = 1 ] && echo " D[$PARTES]") $ETAPAS$( [ $SEM_MEM = 1 ] && echo '(sem memória)')$( [ $GOLPE = 1 ] && echo " E[$GOLPE_TAG]"), teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado')) | vigia: $(vig)"
falta=""
grep -q "RODADA_b21" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null | head -1));"
[ $GOLPE = 1 ] && { grep -q "T23" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta a etapa E precisa de T23 na trava (dono.txt = RODADA_b21 T23 T26);"; }
[ $GOLPE = 1 ] && { [ -f "$T23/novo5/aplicar.py" ] && [ -f "$T/ue/rs/t23_chao_diag.cs" ] || falta="$falta falta o novo5/aplicar.py ou o t23_chao_diag.cs;"; }
[ $GOLPE = 1 ] && [ "$GOLPE_INI" != "$MD5_GOLPE_ANTIGO" ] && falta="$falta a etapa E aplica o novo5, mas CorpoLuta.cs/ReacaoNpc.cs/t23_chao_diag.cs não estão como antes dele ($(golpe_estado "$GOLPE_INI"): $GOLPE_INI);"
[ $MOLDURAS = 1 ] && { [ -f "$PP/b19/t26_guarnicoes_colisor_aplicar.cs" ] && [ -f "$PP/b20/contar_disco.py" ] && [ -f "$LISTA_MOLD" ] || falta="$falta falta o b19/t26_guarnicoes_colisor_aplicar.cs, o b20/contar_disco.py ou a lista cenas_alteradas_D.txt;"; }
[ $RABIOLA = 1 ] && { [ -f "$PP/b23_fotos/fotos.py" ] && [ -f "$PP/b20/lote.py" ] || falta="$falta falta o b23_fotos/fotos.py ou o b20/lote.py;"; }
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_MIN" && falta="$falta livre $l0 GB <= $LIVRE_MIN;"
[ -f "$B21/t26_escada_subida.cs" ] && [ -f "$PP/b20_escada/t26_escada_colisor_aplicar.cs" ] && [ -f "$PP/b20/t26_memoria_play.cs" ] || falta="$falta falta script;"
log "arquivos do golpe no começo: $(golpe_estado "$GOLPE_INI")"
nd=$(caixas_no_disco); [ "$nd" != "0" ] && quer A && falta="$falta já há $nd cenas com T26_ColisorEscada no disco (o 'antes' não seria sem colisor);"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB, 0 colisores de escada no disco"; fi
if [ $SECO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

# 24/11 22:40: cada etapa abre o Unity quando precisa (G abre; D aplica fechado e abre; A/B/C abrem se estiver fechado; E
# fecha, aplica e abre). PRONTO=0 = o Unity não ficou pronto com o projeto limpo: nada mais roda, vai para o fechamento.
PRONTO=1; ABC_OK=0

# ---------------------------------------------------------------- G: colisores das molduras de janela (sem Play; NÃO é desfeita)
etapa_G() {
  [ $MOLDURAS = 1 ] && [ $PRONTO = 1 ] && ! parou || return 0
  log "== ETAPA G: colisores das molduras de janela (abre o Unity; sem Play; não é desfeita no fechamento)"
  local dest="$RES/cenas_molduras_antes" n=0 l b
  contar_molduras antes 0; local antes="$MOLD_N"
  if [ "$antes" = "$MOLDURAS_ESPERADO" ]; then MOLD_TXT="já estavam no disco ($antes): nada aplicado"; nota "MOLDURAS: $MOLD_TXT"; return 0; fi
  if [ "$antes" != "0" ]; then MOLD_TXT="NÃO aplicadas: a contagem de antes deu \"$antes\" (esperado 0 ou $MOLDURAS_ESPERADO)"; nota "MOLDURAS: $MOLD_TXT — ver rodada_b21_resultados/molduras_contagem_antes.txt"; return 0; fi
  if [ $SECO = 1 ]; then echo "    + cp -n (16 cenas Perto_* da lista cenas_alteradas_D.txt + .meta) rodada_b21_resultados/cenas_molduras_antes/   (pasta nova; se já existir, _HHMMSS)"; n=16; else
    [ -e "$dest" ] && dest="${dest}_$(date +%H%M%S)"; mkdir -p "$dest"
    while read -r l; do b=$(basename "$(printf '%s' "$l" | tr -d '\r')"); [ -n "$b" ] || continue
      cp -n "$SETORES/$b" "$SETORES/$b.meta" "$dest/" 2>/dev/null && cmp -s "$SETORES/$b" "$dest/$b" && n=$(( n + 1 )); done < "$LISTA_MOLD"
    log "  cópia de antes: $n cenas (+ .meta) em $dest"; fi
  if [ "$n" != "16" ]; then MOLD_TXT="NÃO aplicadas: só $n das 16 cenas foram copiadas para $dest"; nota "MOLDURAS: $MOLD_TXT"; return 0; fi
  abrir_unity || { PRONTO=0; MOLD_TXT="NÃO aplicadas: o Unity não ficou pronto"; return 0; }
  rs "$PPU/b19/t26_guarnicoes_colisor_aplicar.cs" 240; log "  $(echo "$RSO" | cut -c1-400)"
  contar_molduras depois "$MOLDURAS_ESPERADO"
  MOLD_TXT="$antes -> ${MOLD_N:-?} MeshCollider nas molduras (esperado 0 -> $MOLDURAS_ESPERADO)$( [ "$MOLD_N" = "$MOLDURAS_ESPERADO" ] && echo ': OK' || echo ': DIFERENTE DO ESPERADO')"
  nota "MOLDURAS: $MOLD_TXT. NÃO desfeitas. Cenas de antes em $dest. Para desfazer (Unity aberto, fora do Play, trava nossa): bash tools/rs.sh \"$PPU/b20/t26_guarnicoes_colisor_desfazer.cs\" 240"
}

etapas_ABC() {
quer_abc || return 0
if [ $RAB = 1 ]; then nota "ESCADAS não rodaram: a rabiola ainda está aplicada (o Unity não fechou)"; return 0; fi
if [ $PRONTO = 1 ] && ! parou; then if [ $ABERTO = 1 ]; then ABC_OK=1; elif abrir_unity; then ABC_OK=1; else PRONTO=0; fi; fi
# ---------------------------------------------------------------- A: memória (normal, leve) + subida "antes"
if quer A && [ $ABC_OK = 1 ] && ! parou; then
  log "== ETAPA A: $( [ $SEM_MEM = 1 ] && echo 'play leve (memória pulada: --sem-memoria)' || echo 'memória do Play parado na Vila (normal e leve)') + subida ANTES"
  if entrar_play; then
    ir_vila; log "jogador na Vila ($VILA)"
    if [ $SEM_MEM = 1 ]; then play_leve; else medir_mem normal; parou || play_leve; parou || { medir_mem leve; MEM_OK=1; }; fi
    if ! parou && [ "$(resta_play)" -ge 100 ] && [ "$(resta)" -ge 150 ]; then subida antes && ANTES_OK=1
    else nota "subida ANTES não rodou (resta $(resta)s total, $(resta_play)s de Play, parou=$(parou && echo sim || echo não))"; fi
  fi
  sair_play
fi
[ $SECO = 1 ] && ANTES_OK=1
if quer B && ! quer A && [ -s "$RES/escada_subida_antes.txt" ]; then ANTES_OK=1; log "usando o ANTES já medido em rodada_b21_resultados/escada_subida_antes.txt"; fi

# ---------------------------------------------------------------- B: aplica os colisores (só com o ANTES medido e tempo para o DEPOIS)
if quer B && [ $ABC_OK = 1 ] && ! parou; then
  if [ $ANTES_OK = 1 ] && [ "$(resta)" -ge 300 ] && [ "$(resta_play)" -ge 190 ]; then
    log "== ETAPA B: aplicar os colisores das escadas (fora do Play)"
    rs "$PPU/b20_escada/t26_escada_colisor_aplicar.cs" 240; APLICADO=1
    log "  $(echo "$RSO" | cut -c1-500)"; log "  cenas com T26_ColisorEscada no disco: $( [ $SECO = 1 ] && echo '(seco)' || caixas_no_disco)"
  else nota "ETAPA B não rodou: antes medido=$ANTES_OK, resta $(resta)s total e $(resta_play)s de Play (precisa 300/190). Nada aplicado."; fi
fi

# ---------------------------------------------------------------- C: subida "depois" e comparação
if quer C && [ $APLICADO = 1 ] && ! parou; then
  log "== ETAPA C: subida DEPOIS (Play leve) e comparação"
  if entrar_play; then
    play_leve
    if ! parou && subida depois; then
      if [ $SECO = 1 ]; then echo "    + python b21/comparar.py rodada_b21_resultados/escada_subida_antes.txt rodada_b21_resultados/escada_subida_depois.txt"; PROVA_ESCADA=1
      else c=$(python "$B21/comparar.py" "$RES/escada_subida_antes.txt" "$RES/escada_subida_depois.txt" 2>&1); cr=$?; echo "$c" > "$RES/escada_comparacao.txt"
        echo "$c" | cut -c1-500 | while read -r l; do log "  $l"; done
        [ $cr = 0 ] && PROVA_ESCADA=1; fi
    fi
  fi
  sair_play
  [ $PROVA_ESCADA = 1 ] && nota "ESCADAS: depois = antes e PASSOU — colisores FICAM aplicados (decisão final do coordenador)" || nota "ESCADAS: sem prova (diferente, não passou ou não mediu) — desfazer na etapa F"
fi
}

# ---------------------------------------------------------------- D: rabiola em lote (opcional; sempre desfeita)
rab_desfazer() {
  [ $RAB = 1 ] || return 0; log "desfazendo a rabiola (ordem inversa), Unity fechado"
  x python "$PP/b23_fotos/fotos.py" --desfazer || nota "b23_fotos/fotos.py --desfazer FALHOU: o lote e o b19 não desfazem por cima (ver md5 no fim)"
  x python "$PP/b20/lote.py" --desfazer; x python "$PP/b19_corpo/aplicar.py" --desfazer; x python "$PP/b19/aplicar.py" --desfazer --partes "$PARTES"
  [ $SECO = 1 ] && echo "    + : > tools/.t26_lote.txt (esvazia)" || : > "$T/.t26_lote.txt"; RAB=0
}
etapa_D() {
if [ $RABIOLA = 1 ] && [ $PRONTO = 1 ] && ! parou; then
  lv=$(livre)
  if [ "$(resta)" -ge 400 ] && [ "$(resta_play)" -ge 240 ] && ! menor_igual "$lv" "$LIVRE_RABIOLA" || [ $SECO = 1 ]; then
    log "== ETAPA D: rabiola em lote, partes $PARTES + corpo (fecha o Unity, aplica, abre para compilar)"
    fechar_unity
    if [ $SECO = 0 ] && unity_aberto; then nota "ETAPA D não rodou: o Unity não fechou (nada da rabiola foi aplicado)"; return 0; fi
    RAB=1
    x python "$PP/b19/aplicar.py" --aplicar --partes "$PARTES"; x python "$PP/b19_corpo/aplicar.py" --aplicar; x python "$PP/b20/lote.py" --aplicar
    x python "$PP/b23_fotos/fotos.py" --aplicar || nota "b23_fotos/fotos.py --aplicar FALHOU: a rabiola roda SEM as fotos novas e SEM a espera dos setores"
    # log de rodada anterior não pode valer como o desta (a espera abaixo procura RESUMO no arquivo)
    if [ $SECO = 1 ]; then echo "    + mv medidas/b21_log.txt medidas/b21_casos.csv -> rodada_b21_resultados/*_anterior_HHMMSS (se existirem)"; else
      for f in b21_log.txt b21_casos.csv; do [ -f "$PP/medidas/$f" ] && mv "$PP/medidas/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done; fi
    [ $SECO = 1 ] && echo "    + echo \"$LOTE\" > tools/.t26_lote.txt" || echo "$LOTE" > "$T/.t26_lote.txt"
    if abrir_unity && entrar_play; then
      play_leve; ir_vila
      x timeout 100 bash "$PP/rodar.sh" b21 60 > /dev/null 2>&1; [ $SECO = 1 ] && echo "    + timeout 100 bash t26_pipa_parede/rodar.sh b21 60 ; o teste espera os setores (3 a 30 s) e começa sozinho; espera RESUMO em medidas/b21_log.txt (até 240 s)"
      if [ $SECO = 0 ]; then for i in $(seq 1 140); do grep -q RESUMO "$PP/medidas/b21_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done
        cp "$PP/medidas/b21_log.txt" "$RES/b21_log.txt" 2>/dev/null; cp "$PP/medidas/b21_casos.csv" "$RES/b21_casos.csv" 2>/dev/null
        nota "rabiola [$PARTES + corpo]: $(grep -c . "$RES/b21_log.txt" 2>/dev/null) linhas no log; RESUMO $(grep -q RESUMO "$RES/b21_log.txt" 2>/dev/null && echo sim || echo NÃO); fotos pedidas $(grep -c "^  foto b21_" "$RES/b21_log.txt" 2>/dev/null), gravadas $(grep -c ": gravada" "$RES/b21_log.txt" 2>/dev/null)"
        grep "b23 setores:\|^RESUMO\|^fim:" "$RES/b21_log.txt" 2>/dev/null | cut -c1-330 | while read -r l; do log "  $l"; done
        [ "$PARTES" = "laco" ] && log "  (partes laco: a linha 'RESUMO b19 fita: folga no pouso por trecho' NÃO existe — ela e o FolgaPorTrecho() vêm da parte fita; a FITA do jogo atual aparece só em 'RESUMO b19 penetração: FITA')"
        grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$RES/b21_log.txt" 2>/dev/null && nota "rabiola: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$RES/b21_log.txt" | cut -c1-300)"; fi
    fi
    sair_play; fechar_unity
    if [ $SECO = 0 ] && unity_aberto; then nota "ETAPA D: o Unity não fechou — a rabiola fica para ser desfeita no fechamento"; else rab_desfazer; fi
  else nota "ETAPA D (rabiola) não rodou: resta $(resta)s total, $(resta_play)s de Play, livre $lv GB (precisa 400/240/> $LIVRE_RABIOLA)"; fi
fi
}

# ---------------------------------------------------------------- E: 1º golpe do T23 (opcional; sempre desfeita)
# Modelo: tools/pedidos_2026-11-19/t23_chao_unity/rodada.sh <tag> <morador>. O "save de teste" de lá é uma cópia byte a byte do save do
# Eduardo (5e2f), que aqui já está no lugar e é conferido no começo e no fim: não troco o save. Entrada/saída do Play pelas funções
# daqui (guarda de memória, tetos, timeout em cada chamada). O teste leva o jogador sozinho até o morador (t23_chao_diag.cs).
golpe_desfazer() {
  [ $GOL = 1 ] || return 0; log "desfazendo o golpe ($( [ $N6 = 1 ] && echo 'novo6, depois ')novo5), Unity fechado"
  if [ $N6 = 1 ]; then x python "$T23/novo6/aplicar.py" --desfazer && N6=0 || nota "PENDENTE: novo6/aplicar.py --desfazer FALHOU — o novo5 não desfaz por cima (ver md5 no fim). Repetir, com o Unity fechado: python tools/pedidos_2026-11-19/t23_chao_unity/novo6/aplicar.py --desfazer e depois o do novo5"; fi
  x python "$T23/novo5/aplicar.py" --desfazer || nota "PENDENTE: novo5/aplicar.py --desfazer FALHOU (ver md5 no fim). Repetir: python tools/pedidos_2026-11-19/t23_chao_unity/novo5/aplicar.py --desfazer"
  GOL=0
}
golpe_log_velho() {
  if [ $SECO = 1 ]; then echo "    + mv t23_chao_unity/medidas/${GOLPE_TAG}_log.txt -> rodada_b21_resultados/${GOLPE_TAG}_log_anterior_HHMMSS.txt (se existir)"
  else [ -f "$T23/medidas/${GOLPE_TAG}_log.txt" ] && mv "$T23/medidas/${GOLPE_TAG}_log.txt" "$RES/${GOLPE_TAG}_log_anterior_$(date +%H%M%S).txt"; fi; return 0
}
golpe_teste() {   # já em Play: roda o t23_chao_diag.cs "<tag> <morador>" e espera o RESUMO
  if [ $SECO = 1 ]; then echo "    + sed \"s#@ARG@#$GOLPE_TAG $GOLPE_NOME#g\" tools/ue/rs/t23_chao_diag.cs > rodada_b21_resultados/_r_t23_chao_diag.cs"
  else sed "s#@ARG@#$GOLPE_TAG $GOLPE_NOME#g" "$T/ue/rs/t23_chao_diag.cs" > "$RES/_r_t23_chao_diag.cs"; fi
  rs "$RESU/_r_t23_chao_diag.cs" 60; log "golpe $GOLPE_TAG: $(echo "$RSO" | cut -c1-300)"
  if [ $SECO = 1 ]; then echo "    + (espera até $GOLPE_ESPERA s por RESUMO em t23_chao_unity/medidas/${GOLPE_TAG}_log.txt; copia para rodada_b21_resultados/)"; return 0; fi
  local i
  for i in $(seq 1 $(( GOLPE_ESPERA / 3 ))); do grep -q RESUMO "$T23/medidas/${GOLPE_TAG}_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done
  cp "$T23/medidas/${GOLPE_TAG}_log.txt" "$RES/${GOLPE_TAG}_log.txt" 2>/dev/null
  nota "golpe $GOLPE_TAG (novo5$( [ $N6 = 1 ] && echo ' + novo6' || echo ', SEM o novo6')): $(grep -c . "$RES/${GOLPE_TAG}_log.txt" 2>/dev/null) linhas no log; RESUMO $(grep -q RESUMO "$RES/${GOLPE_TAG}_log.txt" 2>/dev/null && echo sim || echo "NÃO (resta $(resta_play)s de Play, $(resta)s de total)")$(grep -q "CLIQUE TARDIO" "$RES/${GOLPE_TAG}_log.txt" 2>/dev/null && echo "; CLIQUE TARDIO: a rodada NÃO vale (repetir)")"
  grep "1º clique aos\|golpe REAL\|reação final\|reacao_levantar" "$RES/${GOLPE_TAG}_log.txt" 2>/dev/null | cut -c1-300 | head -12 | while read -r l; do log "  $l"; done
}
etapa_E() {
if [ $GOLPE = 1 ] && [ $PRONTO = 1 ] && ! parou; then
  lv=$(livre)
  if [ "$(resta)" -ge "$GOLPE_MIN_TOTAL" ] && [ "$(resta_play)" -ge 200 ] && ! menor_igual "$lv" "$LIVRE_GOLPE" || [ $SECO = 1 ]; then
    log "== ETAPA E: 1º golpe do T23 (fecha o Unity, aplica o novo5, reabre para compilar; teste $GOLPE_TAG, morador $GOLPE_NOME)"
    fechar_unity; GOL=1
    if x python "$T23/novo5/aplicar.py" --aplicar; then
      G5=$(golpe_md5_agora)   # os 3 arquivos só com o novo5 (para saber se o novo6 gravou alguma coisa)
      # novo6 = patch SÓ DO TESTE, por cima do novo5: entra se existir e casar (--conferir = código 0); senão a etapa segue sem ele
      if [ $SECO = 1 ]; then echo "    + python t23_chao_unity/novo6/aplicar.py --conferir  -> código 0: python novo6/aplicar.py --aplicar ; ausente ou não casa: segue só com o novo5 e registra"
      elif [ ! -f "$T23/novo6/aplicar.py" ]; then nota "golpe: novo6/aplicar.py NÃO EXISTE — o teste roda só com o novo5"
      else python "$T23/novo6/aplicar.py" --conferir > "$RES/novo6_conferir.txt" 2>&1; c6=$?
        if [ $c6 != 0 ]; then nota "golpe: novo6 NÃO CASA (--conferir = código $c6: $(tail -1 "$RES/novo6_conferir.txt" | cut -c1-160)) — o teste roda só com o novo5"
        elif python "$T23/novo6/aplicar.py" --aplicar >> "$RES/novo6_conferir.txt" 2>&1; then N6=1; log "golpe: novo6 aplicado por cima do novo5"
        elif [ "$(golpe_md5_agora)" = "$G5" ]; then nota "golpe: novo6 --aplicar FALHOU sem gravar nada ($(tail -1 "$RES/novo6_conferir.txt" | cut -c1-160)) — o teste roda só com o novo5"
        else N6=1; nota "golpe: novo6 --aplicar FALHOU e os arquivos MUDARAM ($(tail -1 "$RES/novo6_conferir.txt" | cut -c1-160)) — desfaço o novo6 e o novo5 no fim"; fi
      fi
      golpe_log_velho
      if abrir_unity && entrar_play; then golpe_teste; fi
    else nota "ETAPA E: novo5/aplicar.py --aplicar FALHOU (nada do golpe foi testado)"; fi
    sair_play; fechar_unity
    if [ $SECO = 0 ] && unity_aberto; then nota "ETAPA E: o Unity não fechou — o golpe fica para ser desfeito no fechamento"; else golpe_desfazer; fi
  else nota "GOLPE NÃO COUBE: resta $(resta)s de total e $(resta_play)s de Play, livre $lv GB (precisa $GOLPE_MIN_TOTAL s / 200 s / > $LIVRE_GOLPE GB). Nada do golpe foi aplicado."; fi
fi
}

# ---------------------------------------------------------------- ORDEM (24/11 22:40): G -> D -> A,B,C -> E
etapa_G; etapa_D; etapas_ABC; etapa_E

# ---------------------------------------------------------------- F: fechar (sempre)
EM_F=1; MUDO=0
log "== ETAPA F: fechar$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
if [ $APLICADO = 1 ] && [ $PROVA_ESCADA != 1 ]; then
  if [ $SECO = 0 ] && ! unity_aberto; then   # a guarda fechou o Unity: só reabre (sem Play) se a memória deixar
    if [ ! -e "$T/.PARAR_MEMORIA" ] && ! menor_igual "$(livre)" "$LIVRE_MIN"; then abrir_unity && desfazer_escadas
    else nota "PENDENTE GRAVE: colisores das escadas APLICADOS SEM PROVA e sem memória para reabrir o Unity. Desfazer depois, com o Unity aberto e fora do Play: bash tools/rs.sh \"$PPU/b20_escada/t26_escada_colisor_desfazer.cs\" 240"; fi
  else desfazer_escadas; fi
fi
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela"; fechar_unity; }
if [ $SECO = 0 ] && unity_aberto && { [ $RAB = 1 ] || [ $GOL = 1 ]; }; then nota "PENDENTE GRAVE: o Unity não fechou — NÃO desfaço a rabiola/o golpe com ele aberto. Com ele fechado, --desfazer nesta ordem: b23_fotos/fotos.py, b20/lote.py, b19_corpo/aplicar.py, b19/aplicar.py (--partes $PARTES)$( [ $GOL = 1 ] && echo ", $( [ $N6 = 1 ] && echo 'novo6/aplicar.py, ')novo5/aplicar.py")"
else rab_desfazer; golpe_desfazer; fi
if [ $SECO = 1 ]; then echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum: 4 da rabiola = os originais; CorpoLuta.cs, ReacaoNpc.cs, t23_chao_diag.cs = os do começo desta chamada"
else
  unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""
  conferir_md5
  nd=$(caixas_no_disco)
  log "== RESUMO RODADA_b21: total $(agora)s, Play ${PLAY_USADO}s | memória medida: $( [ $MEM_OK = 1 ] && echo sim || { [ $SEM_MEM = 1 ] && echo 'pulada (--sem-memoria)' || echo NÃO; }) |$( [ $MOLDURAS = 1 ] && echo " molduras: ${MOLD_TXT:-não rodou} |") subida antes: $( [ $ANTES_OK = 1 ] && echo sim || echo NÃO) | colisores de escada no disco: $nd cenas ($( [ $PROVA_ESCADA = 1 ] && echo 'COM prova' || echo 'sem prova')) | menor livre: $(cat "$RES/vigia_pico.txt" 2>/dev/null) | estouro: $(estouro && echo SIM || echo não)$RESUMO"
  log "resultados em $RES (memoria_play_normal.txt, memoria_play_leve.txt, escada_subida_antes/depois.txt, escada_comparacao.txt, b21_log.txt, b21_casos.csv, ${GOLPE_TAG}_log.txt, molduras_contagem_antes/depois.txt, cenas_molduras_antes/, vigia_durante.txt)"
  rm -f "$FLAG_E" "$FLAG_T"
fi
exit 0
