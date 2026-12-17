#!/bin/bash
# 25/11/2026 (T26 b29_escada_contato) — CONTATO IMPOSTO DA RABIOLA NA ESCADA DE MÃO, COM e SEM as caixas, NUMA RODADA.
# NUNCA RODOU DE VERDADE: só `bash -n` e `--seco`.
#   bash tools/pedidos_2026-11-22/t26_pipa_parede/b29_escada_contato/rodada_b29.sh [--seco]
#   Etapas C + F; TETO_TOTAL 330 s, TETO_PLAY 270 s. Trava: tools/.trava_unity/dono.txt tem de conter RODADA_b29.
#   Exige: colisores das escadas JÁ no disco (>= 1 cena com T26_ColisorEscada), tools/ue/rs/t26_teste.cs = d35f157f… (o com o
#   laço), save 5e2f, sem .PARAR_MEMORIA/.janela_blender, livre > 6,5 GB.
#   C  por cima do teste: lote (b20) -> fotos (b23) -> contato (b29) — só tools/ue/rs/t26_teste.cs, pelos aplicadores; nada em Assets
#      nem em cena. tools/.t26_contato.txt = id da escada. Play sem gravar, play leve, jogador levado para perto da escada
#      ("ir x z"), teste "b29": o teste espera os setores e roda SOZINHO as duas fases:
#        fase "com": caixas T26_ColisorEscada ligadas, 4 casos (topoA topoB meioA meioB, laço e fita), 7 s, fotos;
#        fase "sem": as caixas DESTA escada com enabled = false só no Play (religadas no fim e no Fim() do teste), os mesmos casos.
#      -> rodada_b29_resultados/b29_log.txt, criterio.txt; fotos b29_contato_<fase>_* em production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/
#   F  sai do Play, desfaz contato -> fotos -> lote, esvazia tools/.t26_contato.txt, confere md5 do teste, QualitySettings e save;
#      fecha o Unity só se foi ela que abriu.
#   VEREDITO (criterio.py): ESCADA PROTEGE | SEM DEFEITO OBSERVADO | CAIXA NÃO RESOLVE (topo/meio) | SEM CONTATO / SEM PROVA.
LIVRE_MIN=6.5         # GB livres (vigia da máquina): <= isto = ESTOURO (sai do Play, fecha o Unity, não entra em Play de novo)
ESCADA_PROVA="4027"   # Casa_G36_EscadaMao_4027 (a da rodada cq12)
VILA="ir -8.5 8.0"    # ponto da rua em frente à escada 4027 (pé em x -13,2 z 5,0, normal +x): setor carregado, LOD 0, rabiola perto da câmera
MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
MD5_TESTE=d35f157f31c65a0fb646fc325f1b2ffa   # tools/ue/rs/t26_teste.cs com o laço (estado de 25/11)
TETO_TOTAL=330; TETO_PLAY=270                # s do começo até a etapa F; s somados de Play

R="D:/Pipa Verse/Pipa-Verse"; RU="/d/Pipa Verse/Pipa-Verse"; T="$R/tools"; P22="$T/pedidos_2026-11-22"; PP="$P22/t26_pipa_parede"
B29="$PP/b29_escada_contato"; PPU="$RU/tools/pedidos_2026-11-22/t26_pipa_parede"
RES="$P22/rodada_b29_resultados"; AND="$P22/RODADA_b29_andamento.txt"; VIG="$T/vigia_maquina/vigia_maquina.log"
SAVE="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/../LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVEC="$P22/save_b19/jogador_eduardo_5e2f.json"
GERADO="$R/PipaVerse-Unity63/Assets/PipaVerse/Gerado"; QS="PipaVerse-Unity63/ProjectSettings/QualitySettings.asset"
SCR="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
TESTE="$T/ue/rs/t26_teste.cs"
EDLOG="$(cygpath -m "$LOCALAPPDATA" 2>/dev/null)/Unity/Editor/Editor.log"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"

SECO=0
USO="uso: rodada_b29.sh [--seco]"
while [ $# -gt 0 ]; do case "$1" in
  --seco) SECO=1;;
  *) echo "opção desconhecida: $1 ($USO)"; exit 2;; esac; shift; done

T0=$(date +%s); PLAY_USADO=0; PLAY_T0=0; EM_PLAY=0; RSO=""; RESUMO=""
ABRIU=0; ABERTO=0; EM_F=0; MUDO=0; RAB=0; CRIT="não rodou"
MUDO_MAX=3            # tantas chamadas seguidas sem resposta = Unity travado: vai para o fechamento
FLAG_E="$RES/estouro_$$.flag"; FLAG_T="$RES/teto_$$.flag"
[ $SECO = 1 ] || mkdir -p "$RES"
# ---------------------------------------------------------------- funções e guarda copiadas (iguais) de b27_escada_topo/rodada_b27.sh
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
rab_desfazer() {   # ordem inversa da aplicação; só mexe em tools/ue/rs/t26_teste.cs (não precisa fechar o Unity)
  [ $RAB = 1 ] || return 0; log "desfazendo os patches do teste (contato -> fotos -> lote)"
  x python "$B29/contato.py" --desfazer || nota "contato.py --desfazer FALHOU: as fotos e o lote não desfazem por cima (ver md5 no fim)"
  x python "$PP/b23_fotos/fotos.py" --desfazer || nota "b23_fotos/fotos.py --desfazer FALHOU: o lote não desfaz por cima (ver md5 no fim)"
  x python "$PP/b20/lote.py" --desfazer || nota "b20/lote.py --desfazer FALHOU (ver md5 no fim)"
  if [ $SECO = 1 ]; then echo "    + : > tools/.t26_contato.txt (esvazia)"; else : > "$T/.t26_contato.txt"; fi; RAB=0
}

# ---------------------------------------------------------------- conferências antes de abrir
log "== RODADA_b29 início (CONTATO IMPOSTO na escada $ESCADA_PROVA, com e sem caixas: etapas C + F), teto ${TETO_TOTAL}s, Play ${TETO_PLAY}s$( [ $SECO = 1 ] && echo ', SECO: nada é executado') | vigia: $(vig)"
falta=""
grep -q "RODADA_b29" "$T/.trava_unity/dono.txt" 2>/dev/null || falta="$falta trava não é nossa (dono.txt: $(cat "$T/.trava_unity/dono.txt" 2>/dev/null | head -1));"
[ -e "$T/.PARAR_MEMORIA" ] && falta="$falta tools/.PARAR_MEMORIA existe;"
[ -e "$T/.janela_blender" ] && falta="$falta tools/.janela_blender existe;"
save_ok || falta="$falta save diferente da cópia 5e2f (md5 $(md5_de "$SAVE"));"
l0=$(livre); menor_igual "$l0" "$LIVRE_MIN" && falta="$falta livre $l0 GB <= $LIVRE_MIN;"
ND0=$(caixas_no_disco)
[ -f "$B29/contato.py" ] && [ -f "$B29/criterio.py" ] && [ -f "$PP/b20/lote.py" ] && [ -f "$PP/b23_fotos/fotos.py" ] && [ -f "$PP/rodar.sh" ] && [ -f "$PP/b20/t26_play_leve.cs" ] || falta="$falta falta script;"
[ "$(md5_de "$TESTE")" = "$MD5_TESTE" ] || falta="$falta tools/ue/rs/t26_teste.cs não é o com o laço (md5 $(md5_de "$TESTE"), esperado $MD5_TESTE);"
[ "$ND0" = "0" ] && falta="$falta NÃO há colisores de escada no disco (0 cenas com T26_ColisorEscada): sem caixas não há fase 'com';"
if [ -n "$falta" ]; then
  if [ $SECO = 1 ]; then echo "  (seco) com o estado de AGORA a rodada pararia aqui:$falta"; else log "PAREI SEM ABRIR NADA:$falta"; exit 1; fi
else log "conferido: trava nossa, sem .PARAR_MEMORIA/.janela_blender, save 5e2f idêntico à cópia, livre ${l0} GB, $ND0 cenas com T26_ColisorEscada"; fi
if [ $SECO = 0 ]; then guarda & GUARDA_PID=$!; trap 'kill $GUARDA_PID 2>/dev/null' EXIT; fi

# ---------------------------------------------------------------- C: contato imposto, com e sem caixas (o teste faz as duas fases sozinho)
etapa_C() {
  log "== ETAPA C: contato imposto na escada $ESCADA_PROVA — patches do teste (lote -> fotos -> contato), Play, jogador em frente à escada ($VILA), teste 'b29'"
  log "  VEREDITO: sem caixas entra > 0 mm e com caixas 0 = ESCADA PROTEGE; nem sem caixas entra = SEM DEFEITO OBSERVADO; com caixas ainda entra = CAIXA NÃO RESOLVE (topo/meio); caso que não chega a 50 mm da malha = SEM CONTATO"
  RAB=1
  x python "$PP/b20/lote.py" --aplicar || { nota "b20/lote.py --aplicar FALHOU: a prova não roda"; return 0; }
  x python "$PP/b23_fotos/fotos.py" --aplicar || { nota "b23_fotos/fotos.py --aplicar FALHOU: sem FotoProva e sem a espera dos setores o contato não entra; a prova não roda"; return 0; }
  x python "$B29/contato.py" --aplicar || { nota "contato.py --aplicar FALHOU: a prova não roda"; return 0; }
  if [ $SECO = 1 ]; then echo "    + mv medidas/b29_log.txt medidas/b29_casos.csv -> rodada_b29_resultados/*_anterior_HHMMSS (se existirem)"
    echo "    + echo \"$ESCADA_PROVA\" > tools/.t26_contato.txt"
  else
    for f in b29_log.txt b29_casos.csv; do [ -f "$PP/medidas/$f" ] && mv "$PP/medidas/$f" "$RES/${f%.*}_anterior_$(date +%H%M%S).${f##*.}"; done
    echo "$ESCADA_PROVA" > "$T/.t26_contato.txt"
    log "  teste com os patches: md5 $(md5_de "$TESTE")"
  fi
  if abrir_unity && entrar_play; then
    play_leve; ir_vila; log "jogador em frente à escada ($VILA)"
    if ! parou && [ "$(resta)" -ge 60 ] && [ "$(resta_play)" -ge 60 ] || [ $SECO = 1 ]; then
      x timeout 100 bash "$PP/rodar.sh" b29 60 > /dev/null 2>&1
      [ $SECO = 1 ] && echo "    + timeout 100 bash t26_pipa_parede/rodar.sh b29 60 ; o teste espera os setores (3 a 30 s), roda a fase 'com' (7 s + 6 fotos), desliga as caixas da $ESCADA_PROVA no Play, roda a fase 'sem' (7 s + 6 fotos), religa ; espera '^fim:' em medidas/b29_log.txt (até o teto)"
      if [ $SECO = 0 ]; then for i in $(seq 1 140); do grep -q "^fim:" "$PP/medidas/b29_log.txt" 2>/dev/null && break; parou && break; [ "$(resta_play)" -le 5 ] && break; sleep 3; done; fi
    else nota "o teste do contato NÃO rodou: resta $(resta)s total e $(resta_play)s de Play (precisa 60/60)"; fi
  fi
  sair_play   # antes de ler o log: se o teto cortou o teste, sair do Play faz o teste gravar o que mediu (Fim "saiu do Play", que religa as caixas)
  [ $SECO = 1 ] || sleep 3
  if [ $SECO = 1 ]; then echo "    + cp medidas/b29_log.txt rodada_b29_resultados/ ; python b29_escada_contato/criterio.py rodada_b29_resultados/b29_log.txt $ESCADA_PROVA > rodada_b29_resultados/criterio.txt"
  else
    cp "$PP/medidas/b29_log.txt" "$RES/b29_log.txt" 2>/dev/null
    if [ -s "$RES/b29_log.txt" ]; then
      grep "b23 setores:\|b29 contato\|^B29\|^fim:" "$RES/b29_log.txt" 2>/dev/null | cut -c1-330 | while read -r l; do log "  $l"; done
      grep -q "TESTE NÃO INICIADO\|TEMPO MÁXIMO\|B29 INCOMPLETO" "$RES/b29_log.txt" 2>/dev/null && nota "contato: $(grep -m1 "TESTE NÃO INICIADO\|TEMPO MÁXIMO\|B29 INCOMPLETO" "$RES/b29_log.txt" | cut -c1-300)"
      grep -q "RELIGADAS" "$RES/b29_log.txt" 2>/dev/null || { grep -q "DESLIGADAS" "$RES/b29_log.txt" 2>/dev/null && nota "ATENÇÃO: o log tem caixas DESLIGADAS e não tem RELIGADAS (era só no Play: sair do Play desfaz; nada foi salvo em cena)"; }
      c=$(PYTHONIOENCODING=utf-8 python "$B29/criterio.py" "$RES/b29_log.txt" "$ESCADA_PROVA" 2>&1); cr=$?; echo "$c" > "$RES/criterio.txt"
      echo "$c" | cut -c1-420 | while read -r l; do log "  $l"; done
      case $cr in 0) CRIT="$(echo "$c" | grep -m1 '^CRITÉRIO' | sed 's/^CRITÉRIO b29: //; s/ — .*//')";; 1) CRIT="CAIXA NÃO RESOLVE";; *) CRIT="SEM PROVA / SEM CONTATO";; esac
      nota "CONTATO NA ESCADA $ESCADA_PROVA: $(echo "$c" | grep -m1 '^CRITÉRIO' | cut -c1-400); fotos pedidas $(grep -c "^  foto " "$RES/b29_log.txt"), gravadas $(grep -c ": gravada" "$RES/b29_log.txt")"
    else CRIT="SEM PROVA"; nota "CONTATO NA ESCADA $ESCADA_PROVA: SEM PROVA — o teste não gravou medidas/b29_log.txt"; fi
  fi
}

parou || etapa_C

# ---------------------------------------------------------------- F: fechar (sempre)
EM_F=1; MUDO=0
log "== ETAPA F: fechar$(estouro && echo ' — houve ESTOURO de memória')$( [ -e "$FLAG_T" ] && echo ' — TETO de tempo')"
sair_play
rab_desfazer
[ $ABRIU = 1 ] && { log "fechando o Unity pela janela (foi esta rodada que abriu)"; fechar_unity; }
if [ $SECO = 1 ]; then echo "    + git -C \"$R\" diff --quiet -- $QS || git -C \"$R\" checkout -- $QS"; echo "    + cmp save x save_b19/jogador_eduardo_5e2f.json ; md5sum tools/ue/rs/t26_teste.cs = $MD5_TESTE ; cenas com T26_ColisorEscada = $ND0 (não muda)"
else
  [ $ABRIU = 1 ] && unity_aberto && nota "ATENÇÃO: o Unity continua aberto (não fechou pela janela em 90 s)"
  git -C "$R" diff --quiet -- "$QS" || { git -C "$R" checkout -- "$QS" && nota "QualitySettings.asset tinha mudado: restaurado com git checkout"; }
  save_ok && log "save: idêntico à cópia 5e2f" || nota "SAVE DIFERENTE da cópia 5e2f (md5 $(md5_de "$SAVE")) — devolver: cp \"$SAVEC\" \"$SAVE\""
  [ "$(md5_de "$TESTE")" = "$MD5_TESTE" ] && log "md5: tools/ue/rs/t26_teste.cs de volta a $MD5_TESTE" || nota "MD5 DIFERENTE: tools/ue/rs/t26_teste.cs = $(md5_de "$TESTE") (esperado $MD5_TESTE). Com a trava: --desfazer nesta ordem: b29_escada_contato/contato.py, b23_fotos/fotos.py, b20/lote.py"
  log "md5 (só leitura): Pipa.cs $(md5_de "$SCR/Pipa.cs") PipaParede.cs $(md5_de "$SCR/PipaParede.cs") CaudaFisica.cs $(md5_de "$SCR/CaudaFisica.cs")"
  nd=$(caixas_no_disco); [ "$nd" = "$ND0" ] || nota "ATENÇÃO: cenas com T26_ColisorEscada no disco eram $ND0 e agora são $nd (esta rodada não grava cena)"
  log "== RESUMO RODADA_b29 (contato imposto, com e sem caixas): total $(agora)s, Play ${PLAY_USADO}s | veredito: $CRIT | cenas com colisores de escada no disco: $nd$RESUMO"
  log "resultados em $RES (b29_log.txt, criterio.txt, vigia_durante.txt)"
  rm -f "$FLAG_E" "$FLAG_T"
fi
exit 0
