#!/bin/bash
# Vaga P04_PELE_BRACO_5 (25/11, depois da B14). Mudanças sobre a _4: critério do braço do coordenador (CRU/BASE ≥ 90 quadros, PUX = 2
# puxadas por criança, só juntas do braço; braco_tabela5.py); o medidor mede a abdução do ombro como o biomecanica.py (asin; antes o
# atan2 dava a volta em ±180° com o braço erguido); item que não cabe no teto NÃO é montado (laço/fora/pegada) e sai "NÃO RODOU",
# sem "repete"; a pegada mede crianças que não passaram pelo laço/fora (na B14 a Samuel saiu do fora com a pipa presa = carretel inativo);
# arquivos da vaga anterior vão para medidas/rodada_<hora>/ (o b11_log não acumula mais vagas).
# Vaga P04_PELE_BRACO_5 (teto de relógio TETO_ATE). Ordem: CONFERÊNCIA → braço → laço → fora da malha → pegada.
# Cada item: aplica antes do Unity abrir; mede; imprime "MEDIU n quadros"; 0 medida = "SEM MEDIDA" (repete 1 vez; se ainda 0, o item
# não é julgado — a correção sai do jogo por não estar provada, com o motivo "sem medida", não "reprovado").
#   braço  = aplicar9 (fica se pele 0 / 0 junta fora)     laço + fora da malha = aplicar10 + aplicar12 (ficam se os DOIS passarem)
#   pegada = aplicar11 (fica se folga 1–8 mm, 0 dentro)
# CONFERÊNCIA (primeiros ~60 s de Play): jogador na Pracinha; p07_corpos; 2 crianças de cada corpo, voando, corpo montado, a ≤ 45 m;
# a criança do laço (Arthur, ou a 1ª escolhida) achada; medida de 10 s com ≥ 1 quadro. Falhou qualquer uma → ABORTA na hora (desfaz,
# fecha, commit "ABORTADA na conferência: motivo").
# SIMULA=1: roda o roteiro inteiro SEM Unity, com as respostas gravadas das vagas B8/B9/B10 (sim_unity.sh); SIM_FALHA=nome_vazio|
# corpo|voando|zero|laco_sem_crianca|braco_zero testa os caminhos de falha. No simulador nada é gravado em Assets, nem commit, nem trava.
# 25/11 ~10:10 (coordenador): a vaga foi DIVIDIDA em duas de 20 min. PARTE=braco (padrão, linha P04_PELE_BRACO_5): conferência → braço.
# PARTE=resto (vaga_P04_PELE_BRACO_6.sh, linha P04_PELE_BRACO_6): conferência → laço → fora da malha → pegada. Cada vaga só aplica
# e só decide as correções da sua parte (braço = aplicar9; resto = aplicar10 + aplicar12 [laço e fora estão no MESMO patch: ficam só se
# os dois passarem] e aplicar11 [pegada, sozinha]).
PARTE="${PARTE:-braco}"; VAGA="${VAGA:-P04_PELE_BRACO_5}"; export PARTE
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; cd "$T" || exit 1
M="$P/medidas"; [ "$SIMULA" = 1 ] && { M="$P/medidas/sim_saida"; rm -rf "$M"; mkdir -p "$M"; }
log() { echo "$*" | tee -a "$M/b11_log.txt"; }
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
if [ "$SIMULA" = 1 ]; then rs() { bash "$P/sim_unity.sh" "$@"; }; else rs() { bash rs.sh "$@"; }; fi
py() { if [ "$SIMULA" = 1 ]; then (cd "$P" && PYTHONIOENCODING=utf-8 python "$@" --seco) | tee -a "$M/b11_md5.txt"; else (cd "$P" && PYTHONIOENCODING=utf-8 python "$@") | tee -a "$M/b11_md5.txt"; fi; }
MINHA_COD=0
trava_cod() { [ "$SIMULA" = 1 ] && { MINHA_COD=1; return; }; MINHA_COD=0; for i in $(seq 1 60); do mkdir .trava_codigo 2>/dev/null && { MINHA_COD=1; break; }; sleep 3; done
  [ $MINHA_COD = 1 ] && echo "P07 $1 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt || log "ERRO: trava do código ocupada por outro há 3 min — não edito ($1)"; }
solta_cod() { [ "$SIMULA" = 1 ] && return; [ $MINHA_COD = 1 ] && { rm -f .trava_codigo/dono.txt; rmdir .trava_codigo 2>/dev/null; }; MINHA_COD=0; }
if [ "$SIMULA" != 1 ] && [ "$JA_ABERTO" = 1 ]; then
  # 25/11 08:35: o roteiro abortou por defeito MEU (a medida da conferência no modo errado) com o Unity aberto e a trava minha:
  # retoma aqui (sem abrir o Unity de novo, sem pegar a trava de novo)
  [ -d .trava_unity ] && grep -q "P07" .trava_unity/dono.txt || { echo "trava não é minha"; exit 1; }
elif [ "$SIMULA" != 1 ]; then
  [ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
  head -1 .fila_unity.txt | grep -q "^$VAGA" || { echo "$VAGA não é o 1º da fila"; exit 1; }
  powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto: não mexo"; exit 1; }
  if [ "$TRAVA_MINHA" = 1 ]; then grep -q "P07" .trava_unity/dono.txt || { echo "a trava não é minha"; exit 1; }   # já peguei (restauração antes)
  else mkdir .trava_unity || exit 1; echo "P07 — $VAGA — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt; fi
  RODADA="$M/rodada_$(date +%m%d_%H%M)"; mkdir -p "$RODADA"; for p in b11_ CRU9 BASE9 PUX9 FOTO9 LACO9 FORA9 TP9 CONF9; do mv "$M"/${p}* "$RODADA/" 2>/dev/null; done
fi
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse"
ORIG=("$U6/Resources/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/Resources/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/Resources/pose_empinar_lados.json" "$U6/Scripts/Jogador.cs" "$U6/Scripts/Avatar/DigoNovoVisual.cs")
{ echo "originais antes:"; md5sum "${ORIG[@]}"; } > "$M/b11_md5.txt"
CODIGO=("$U6/Scripts/Personagem.cs" "$U6/Scripts/PoseCalculadaGenies.cs" "$U6/Scripts/Demo/Missao.cs" "$U6/Scripts/Rival.cs" "$U6/Scripts/Demo/PersonagemMovel.cs" "$U6/Scripts/CarretelNaMao.cs")
md5sum "${CODIGO[@]}" > "$M/b11_codigo_antes.md5"
# estado sujo = sobra de aplicar DA MINHA PARTE (na _6 o braço pode ter ficado aprovado pela _5: não é sujeira)
sujo() { if [ "$PARTE" = braco ]; then grep -q "ClipesPipaNpc" "${CODIGO[@]}" || ls "$U6/Scripts/ClipesPipaNpc.cs" >/dev/null 2>&1
         else grep -q "PodeLancarAqui\|AjustePegadaNpc\|VOLTA_MAX" "${CODIGO[@]}"; fi; }
if [ "$SIMULA" != 1 ] && sujo; then
  log "ESTADO SUJO na partida (sobra de aplicar no código): não começo"; rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1; fi
trava_cod aplicar; if [ "$PARTE" = braco ]; then py aplicar9.py --x=14 --y=4; else py aplicar10.py; py aplicar11.py; py aplicar12.py; fi; solta_cod
{ echo "originais depois (têm de ser iguais):"; md5sum "${ORIG[@]}"; } >> "$M/b11_md5.txt"
[ "$SIMULA" != 1 ] && [ "$JA_ABERTO" != 1 ] && powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
compilar() { for i in $(seq 1 40); do rs p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; rs p07_compilar.cs 30 | res; }
[ "$SIMULA" != 1 ] && sleep 5; compilar | tee "$M/b11_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + ${TETO_S:-1200})); [ -n "$TETO_ATE" ] && TETO=$(( $(date -d "$TETO_ATE" +%s) - 150 )); resta() { echo $((TETO - $(date +%s))); }   # TETO_ATE=hh:mm: teto DURO de relógio (150 s para fechar)
gerar_medir() { sed "s#@ARG@#$1#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"; }
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0), $5 extra do medidor ("-|vigiar")
  [ "$(resta)" -lt $(( $2 + 40 )) ] && { log "NÃO RODOU $1: não cabe no teto (faltam $(resta) s, precisa $(( $2 + 40 )) s)"; return 2; }   # não começa medida que não cabe inteira
  case "$3$1" in *$'\r'*|*$'\n'*) log "ERRO DE ROTEIRO: nome com quebra de linha em '$1'"; return 3;; esac
  [ -z "$3" ] && { log "ERRO DE ROTEIRO: nome vazio em '$1'"; return 3; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  gerar_medir "$1|$2|baixa|-56,-28|$3${5:+|$5}"
  for i in $(seq 1 8); do o=$(rs p07_medir_r.cs 60 | res); echo "$o" | head -2; echo "$o" | grep -q rodando && break
    [ -z "$o" ] && { log "ERRO: o medidor não respondeu/não compilou em '$1'"; return 4; }; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; rs p07_provocar_r.cs 60 | res | tee -a "$M/b11_provocar.txt"; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep "${SIM_SLEEP:-3}"; done
}
nq() { local c; c=$(grep -c "PELE voltas:" "$M/$1_resumo.txt" 2>/dev/null); echo "${c:-0}"; }
# laço e fora da malha medem o jogo (não a pose): quadros observados = "em N quadros (editor)" do resumo
nqv() { local c; c=$(grep -ao "em [0-9]* quadros (editor)" "$M/$1_resumo.txt" 2>/dev/null | grep -o "[0-9]*" | head -1); echo "${c:-0}"; }
# medir_item rótulo segundos nome provocar extra: mede; 0 quadros → repete 1 vez
medir_item() { local f=nq; case "$1" in LACO9*|FORA9*) f=nqv;; esac
  medir "$@"; local r=$? n; [ $r = 2 ] && return 2   # não coube: já disse "NÃO RODOU"; não repete
  n=$($f "$1"); [ "$n" -eq 0 ] && { log "$1: MEDIU 0 quadros — repete 1 vez"; medir "$@"; [ $? = 2 ] && return 2; n=$($f "$1"); }; log "$1: MEDIU $n quadros"; }
cabe() { [ "$(resta)" -ge "$2" ] && return 0; log "NÃO RODOU $1: não cabe no teto (faltam $(resta) s, precisa $2 s) — não montado"; return 1; }
npc() { sed "s#@ARG@#$1#" "$R/p07_npc_clipes.cs" > "$R/p07_npc_clipes_r.cs"; rs p07_npc_clipes_r.cs 30 | res | tee -a "$M/b11_md5.txt"; }
EL="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
ABORTA=""
OK=0; grep -q "falhou=False" "$M/b11_compilar.txt" && ! grep -q "erros_console=[1-9]" "$M/b11_compilar.txt" && OK=1
[ $OK = 0 ] && ABORTA="não compilou ou há erro no console ao abrir"
[ "$SIMULA" != 1 ] && grep -aq "ReeloCity inteira" "$EL" && { OK=0; ABORTA="Editor.log diz ReeloCity inteira"; }
# 25/11 08:30 (coordenador): Play só com ≥ 10 GB livres com o editor recém-aberto (corrigido 08:47)
if [ "$SIMULA" != 1 ] && [ $OK = 1 ]; then LIV=$(powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r\n' | tr ',' '.'); log "memória livre antes do Play: $LIV GB"
  awk -v l="$LIV" 'BEGIN{exit !(l+0 >= 10)}' || { OK=0; ABORTA="só $LIV GB livres (precisa ≥ 10 com o editor recém-aberto)"; }; fi
if [ $OK = 1 ]; then
  [ "$SIMULA" != 1 ] && { (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" & }
  rs play_on.cs 30 | res
  for i in $(seq 1 30); do rs so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do rs db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do rs p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  rs db_modo_livre.cs 30 | res; rs p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(rs p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  # ===================== CONFERÊNCIA (aborta cedo) =====================
  CONF0=$(date +%s)
  medir "CONF9_tp" 4 "-" 0 >/dev/null                  # leva o jogador à Pracinha (as distâncias saem dali)
  rs p07_corpos.cs 30 | res | tee "$M/b11_corpos.txt"
  # nomes: UTF-8, sem CR (tr com o CR de verdade, conferido no simulador), 2 por corpo, voando, corpo montado, ≤ 45 m
  mapfile -t KIDS < <(PYTHONIOENCODING=utf-8 python "$P/escolher_criancas.py" "$M/corpos.txt" | tr -d '\r')
  log "conferência: crianças escolhidas: [${KIDS[*]}]"
  [ ${#KIDS[@]} -lt 4 ] && ABORTA="só ${#KIDS[@]} criança(s) voando, com corpo montado e a ≤ 45 m (precisa 2 de cada corpo): $(cut -d'|' -f1-4 "$M/corpos.txt" 2>/dev/null | head -20 | tr '\n' ';')"
  if [ -z "$ABORTA" ]; then
    for N in "${KIDS[@]}"; do grep -q "^$N|" "$M/corpos.txt" || ABORTA="criança '$N' não está na lista do jogo"; done
    KL="Arthur"; grep -q "^Arthur|[^|]*|Voando|" "$M/corpos.txt" || KL="${KIDS[0]}"
    medir "BASE9C_${KIDS[0]}" 10 "${KIDS[0]}" 0; n=$(nq "BASE9C_${KIDS[0]}"); log "conferência: medida de 10 s em ${KIDS[0]}: MEDIU $n quadros"
    [ "$n" -eq 0 ] && ABORTA="o medidor devolveu 0 quadros em 10 s com ${KIDS[0]} (rs: $(head -c 200 "$M/BASE9C_${KIDS[0]}_erro.txt" 2>/dev/null))"
  fi
  if [ -n "$ABORTA" ]; then log "conferência: $(( $(date +%s) - CONF0 )) s; ABORTA: $ABORTA"; else log "conferência: $(( $(date +%s) - CONF0 )) s; ok"; fi
  if [ -z "$ABORTA" ]; then
    K1="${KIDS[0]}"; K3="${KIDS[2]}"
    if [ "$PARTE" = braco ]; then
    # ===================== (1) BRAÇO =====================
    npc 0; medir "BASE9A_$K1" 26 "$K1" 0; npc 1
    for N in "${KIDS[@]}"; do
      medir_item "CRU9_$N" 22 "$N" 0; [ "$(nq CRU9_$N)" -lt 90 ] && [ "$(nq CRU9_$N)" -gt 0 ] && medir "CRU9_${N}_b" 15 "$N" 0
      medir_item "BASE9_$N" 24 "$N" 0; [ "$(nq BASE9_$N)" -lt 90 ] && [ "$(nq BASE9_$N)" -gt 0 ] && medir "BASE9_${N}_b" 15 "$N" 0
    done
    # PUX: 2 puxadas por criança = 2 janelas, cada uma com 1 provocação (a puxada dura poucos segundos; Vitor voltou em 76 s na B14)
    for N in "$K1" "$K3"; do medir_item "PUX9_$N" 80 "$N" 1; medir_item "PUX9_${N}_b" 80 "$N" 1; done
    fi
    if [ "$PARTE" = resto ]; then
    # ===================== (2) LAÇO =====================
    if cabe "LACO9_$KL" 380; then   # 30 s de montagem + 300 s + 40 s de folga; não cabe = nem monta (na B14 montou e não mediu)
      sed "s#@ARG@#$KL|-9.9,13,5|6#" "$R/p07_laco.cs" > "$R/p07_laco_r.cs"; rs p07_laco_r.cs 30 | res | tee -a "$M/b11_laco.txt"
      grep -q "não achada\|sem malha" "$M/b11_laco.txt" && log "laço: $(tail -1 "$M/b11_laco.txt")"
      medir_item "LACO9_$KL" 300 "$KL" 0 "-|$KL"; fi
    # ===================== (3) FORA DA MALHA =====================
    if cabe "FORA9_$K1" 260; then
      sed "s#@ARG@#$K1#" "$R/p07_fora_malha.cs" > "$R/p07_fora_malha_r.cs"; rs p07_fora_malha_r.cs 30 | res | tee -a "$M/b11_fora.txt"
      medir_item "FORA9_$K1" 180 "$K1" 0 "-|$K1"; fi
    # ===================== (4) PEGADA =====================
    # crianças que NÃO passaram pelo laço/fora (na B14 a Samuel veio do fora com a pipa presa: carretel inativo, 0 quadros), 1 de cada corpo
    PG1="${KIDS[1]}"; PG2="${KIDS[3]}"
    if cabe "CRU9P_$PG1" 200; then
      rs p07_corpos.cs 30 | res > /dev/null; for N in "$PG1" "$PG2"; do grep -q "^$N|[^|]*|Voando|" "$M/corpos.txt" || log "pegada: $N não está Voando agora ($(grep "^$N|" "$M/corpos.txt" | cut -d'|' -f3))"; done
      medir_item "CRU9P_$PG1" 15 "$PG1" 0
      AJ=$(grep -o "AJUSTE=[-0-9.|]*" "$M/CRU9P_${PG1}_resumo.txt" 2>/dev/null | head -1 | cut -d= -f2)
      log "pegada: ajuste medido em $PG1: ${AJ:-SEM MEDIDA}"
      if [ -n "$AJ" ]; then sed "s#@ARG@#$AJ#" "$R/p07_pegada.cs" > "$R/p07_pegada_r.cs"; rs p07_pegada_r.cs 30 | res | tee -a "$M/b11_md5.txt"
        medir_item "CRU9P2_$PG1" 15 "$PG1" 0; medir_item "CRU9P2_$PG2" 15 "$PG2" 0; fi; fi
    fi
  fi
  [ "$SIMULA" != 1 ] && touch "$P/guarda_fim"; rs parar_play.cs 30 | res
  for i in $(seq 1 30); do rs so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  [ "$SIMULA" != 1 ] && (cd "$P" && bash save.sh devolver)
fi
{ [ -n "$ABORTA" ] && echo "VAGA ABORTADA: $ABORTA"; PYTHONIOENCODING=utf-8 python "$P/braco_tabela5.py" "$M"; } | tee "$M/b11_tabela.txt"
# ===================== decisão por item =====================
trava_cod desfaz
if [ "$PARTE" != braco ]; then :; elif [ -z "$ABORTA" ] && grep -q "^BRACO PASSOU" "$M/b11_tabela.txt"; then log "braço: FICA (aplicar9)"; else py aplicar9.py --desfazer; log "braço: desfeito ($(grep -m1 -E '^BRACO (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
if [ "$PARTE" != resto ]; then :; elif [ -z "$ABORTA" ] && grep -q "^LACO PASSOU" "$M/b11_tabela.txt" && grep -q "^FORA PASSOU" "$M/b11_tabela.txt"; then log "laço + fora da malha: FICAM (aplicar12 + aplicar10)"
else py aplicar12.py --desfazer; py aplicar10.py --desfazer; log "laço + fora: desfeitos ($(grep -m1 -E '^LACO (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"); $(grep -m1 -E '^FORA (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
if [ "$PARTE" != resto ]; then :; elif [ -z "$ABORTA" ] && grep -q "^PEGADA PASSOU" "$M/b11_tabela.txt" && [ -n "$AJ" ]; then V=$(echo "$AJ" | awk -F'|' '{printf "%sf, %sf, %sf", $1, $2, $3}'); py aplicar11.py --valor="$V"; log "pegada: FICA ($V)"
else py aplicar11.py --desfazer; log "pegada: desfeita ($(grep -m1 -E '^PEGADA (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
solta_cod
compilar | tee -a "$M/b11_tabela.txt"
{ echo "originais no fim:"; md5sum "${ORIG[@]}"; } >> "$M/b11_md5.txt"
if ! grep -q "FICA" <(grep -h "^braço:\|^laço + fora\|^pegada:" "$M/b11_log.txt" | tail -3); then
  md5sum -c --quiet "$M/b11_codigo_antes.md5" >/dev/null 2>&1 && log "estado final: código idêntico ao da partida (tudo desfeito)" || log "ERRO: ESTADO FINAL SUJO — o código não voltou ao da partida"; fi
if [ "$SIMULA" = 1 ]; then log "SIMULADO: fim (nada gravado em Assets, sem commit)"; exit 0; fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
# commit SÓ dos caminhos do P07 (nunca o índice inteiro: o 4803e70e9 levou arquivos de outra sessão) — commit_meus.sh = git commit -- <caminhos>
A6=PipaVerse-Unity63/Assets/PipaVerse; MEUS=()
for f in Resources/AnimacoesJogadorGenies/pipa_parado_npc.anim Resources/AnimacoesJogadorGenies/puxar_linha_npc.anim Resources/pose_empinar_lados_npc.json Scripts/ClipesPipaNpc.cs Scripts/Personagem.cs Scripts/PoseCalculadaGenies.cs Scripts/Demo/Missao.cs Scripts/Demo/PersonagemMovel.cs Scripts/Rival.cs Scripts/CarretelNaMao.cs; do
  MEUS+=("$A6/$f" "$A6/$f.meta"); done
MEUS+=("$M" "$P/antes" "$P/vaga_P04_PELE_BRACO_5.sh" "$P/vaga_P04_PELE_BRACO_6.sh" "$P/braco_tabela5.py" "$P/sim_unity.sh" "$P/commit_meus.sh" tools/ue/rs/p07_medir.cs production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio)
RES=$(grep -h "^braço:\|^laço + fora\|^pegada:" "$M/b11_log.txt" | tr '
' ' ')
printf '%s

Task: P04_PELE_BRACO / P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
' "test(npc): vaga $VAGA ($PARTE) — o que aconteceu: ${ABORTA:+ABORTADA na conferência: $ABORTA; }$RES" > "$M/b11_msg.txt"
bash "$P/commit_meus.sh" "$M/b11_msg.txt" "${MEUS[@]}" || echo "COMMIT FALHOU"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('"$VAGA"')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "FIM_B11 tempo $(( $(date +%s) - INICIO )) s"
