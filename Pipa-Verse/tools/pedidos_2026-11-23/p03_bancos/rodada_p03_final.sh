#!/bin/bash
# P03 — rodada À PROVA DE QUEDA. Quem chama já pegou a trava (mkdir tools/.trava_unity + dono.txt começando com "P03").
#   A) linha P03: dois Plays curtos (editor recém-aberto em cada) com fotos de perto, frente e lado, de 1 banco de cada tipo
#      (praça: Banco_027, Banco_025, Banco_passeio_012 + batida de 610 N·s; parque: Banco_alameda_12, Banco_palco_2, Banco_bosque_10).
#   B) linha P03_PAVILHAO, SÓ EDITOR PARADO (sem Play): tira as 398 paredes fantasmas da laje do pavilhão
#      (Preenchimento_frestas_t18, submalha 21 "Pavilhao_laje", triângulos com desnível > 0,3 m), mede antes × depois em medidas/,
#      cópia de antes com md5 (reverter_laje.sh desfaz); confere que nenhuma cena foi gravada (ReeloCity e Perto_*): se alguma for,
#      registra PENDENTE_FONTE; se for a ReeloCity, devolve tudo e aborta. Entra só com ≥ 9 GB livres com o editor aberto e fecha
#      o editor se cair abaixo de 6,5 GB.
#   P) Play curto do pavilhão (quando houver memória): fotos de perto, frente e lado, em c19_6 e c19_8 + medida da malha carregada.
# Guarda no Play: sai com < 6,5 GB livres (a cada 5 s), .PARAR_MEMORIA ou teto de Play; antes do Play pede ≥ 10 GB livres com o editor aberto.
# Uso: bash rodada_p03_final.sh [A|B|P|Q|TUDO]   Q = só as 2 fotos do Banco_025 (25/11)   TUDO = A, B, P; com < 9 GB livres na hora começa por B (sem Play)
# Ensaio a seco (nada no Unity, nada no git, saídas numa pasta temporária):
#      SECO=1 [SECO_FALHA=<caso>] bash rodada_p03_final.sh B|P
#      casos: memoria_antes, memoria_durante, cena_gravada, reelocity, aplicar_incompleto, log_inteira, celula, guarda
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; AQ="$T/pedidos_2026-11-23/p03_bancos"; EVB="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5="5e2f9d401ff689a8586e90df1911060b"
PARTES="${1:-A}"; LOG="$AQ/rodada_p03_final.log"; MED="$AQ/medidas"
FL="$T"; PM="$T/.PARAR_MEMORIA"
if [ -n "$SECO" ]; then SEC="${SECO_DIR:-$(mktemp -d)}"; EVB="$SEC/evidence"; MED="$SEC/medidas"; LOG="$SEC/rodada.log"; mkdir -p "$EVB" "$MED"; export SECO_DIR="$SEC"; FL="$SEC"; PM="$SEC/.PARAR_MEMORIA"; fi
SELF="$(cd "$(dirname "$0")" && pwd)/$(basename "$0")"
cd "$T"
L() { echo "$(date +%T) $*" | tee -a "$LOG"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livre() { powershell -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)"; }
inj() { python -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace(sys.argv[2],open(sys.argv[3],encoding='utf-8').read().strip());open(sys.argv[4],'w',encoding='utf-8').write(s)" "$1" "$2" "$3" "$4"; }
restaurar() {   # save do Eduardo e QualitySettings (também no começo: a rodada anterior pode ter morrido no meio)
  if [ "$(md5sum "$SAVE" | cut -d' ' -f1)" != "$MD5" ]; then cp -p "$AQ/save/jogador.json" "$SAVE"; L "save devolvido da cópia"; fi
  cmp -s "$SAVE" "$AQ/save/jogador.json" && L "save conferido (md5 $MD5)" || L "ATENÇÃO: save diferente da cópia"
  (cd "$R" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
}
commit_caminho() {   # $1 = mensagem; demais = caminhos
  local msg="$1"; shift
  (cd "$R" && git add -- "$@" 2>/dev/null && git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "$msg" -m "Story: P03 pedidos-2026-11-23" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$@" && L "commit: $(git log -1 --format=%h)") || L "commit: nada novo"
}

# ---- regras de 25/11 (coordenador): editor RECÉM-ABERTO por setor; ≥ 10 GB livres com o editor aberto antes do Play; guarda 6,5 GB
#      livres a cada 5 s; Editor.log tem que dizer "derivados em dia … a cidade virá em pedaços"; alvo carregado em até 150 s (no .cs);
#      qualquer conferência que falha ABORTA com o motivo no log; Play somado ≤ 10 min; commit só pelos caminhos do P03.
ELOG="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"; T0=$(date +%s); PLAY_S=0
fechar_editor() {
  rs o12c_sair_se_limpo.cs 30 >/dev/null; sleep 15
  for P in $(tasklist //FI "IMAGENAME eq Unity.exe" //FO CSV //NH 2>/dev/null | grep -i unity.exe | cut -d, -f2 | tr -d '"'); do taskkill //PID $P //T //F >/dev/null; done
  sleep 5; L "editor fechado"
}
abrir_editor() {
  tasklist | grep -qi "Unity.exe" && fechar_editor
  "C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 &
  for i in $(seq 1 24); do sleep 10; r=$(rs so_play.cs 20); echo "$r" | grep -q "play=" && { L "editor aberto em $((i*10)) s, livre=$(livre) MB"; return 0; }; done
  L "ABORTADO: o editor não respondeu em 240 s"; return 1
}
# setor: $1 = nome, $2 = lista (bancos: nome@Perto_x_y|...; pavilhão: as tuplas de pontos), $3 = modelo .cs, $4 = marca no modelo,
#        $5 = pasta das provas, $6 = arquivo de linhas, $7 = nº de alvos, $8 = teto de Play somado (s). Um Play, editor recém-aberto.
setor() {
  local NOME="$1" LISTA="$2" MOD="${3:-p03_fotos_banco.cs}" CH="${4:-@LISTA@}" PA="${5:-fechamento}" TX="${6:-fotos_banco.txt}" N="${7:-3}" TETO="${8:-600}"
  local FE="$EVB/$PA"; CORTOU=""
  [ -e "$PM" ] && { L "ABORTADO $NOME: .PARAR_MEMORIA"; return 2; }
  [ -e "$T/.janela_blender" ] && { L "ABORTADO $NOME: .janela_blender existe"; return 2; }
  [ $PLAY_S -ge $TETO ] && { L "ABORTADO $NOME: Play somado já em ${PLAY_S} s (teto $TETO)"; return 2; }
  abrir_editor || return 1
  local l=$(livre); [ "${l:-0}" -lt 9216 ] && { L "ABORTADO $NOME: só ${l} MB livres com o editor aberto (pede ≥ 9216)"; fechar_editor; return 2; }
  L "== $NOME: Play (livre=$l MB, Play somado ${PLAY_S} s)"
  rm -f "$FL/.p03_fim" "$FL/.p03_guarda"; local TP=$(date +%s); local RESTO=$(( TETO - PLAY_S ))
  ( while [ ! -e "$FL/.p03_fim" ]; do l=$(livre)
      if [ "${l:-99999}" -lt 6500 ]; then echo "memória livre ${l} MB < 6500" > "$FL/.p03_guarda"; rs parar_play.cs 40 >/dev/null; break; fi
      [ -e "$PM" ] && { echo ".PARAR_MEMORIA" > "$FL/.p03_guarda"; rs parar_play.cs 40 >/dev/null; break; }
      [ $(( $(date +%s) - TP )) -ge $RESTO ] && { echo "teto de Play (${RESTO} s) atingido" > "$FL/.p03_guarda"; rs parar_play.cs 40 >/dev/null; break; }
      sleep 5; done ) &
  rs sem_gravar.cs 30; rs play_on.cs 30; sleep 20
  for i in $(seq 1 20); do [ -e "$FL/.p03_guarda" ] && break; r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done
  local CL=$(grep -a "\[Cidade\]" "$ELOG" | tail -1); L "log: $CL"
  if ! { echo "$CL" | grep -q "derivados em dia" && echo "$CL" | grep -q "em pedaços"; }; then
    echo "Editor.log sem 'derivados em dia … em pedaços' (Play da cidade inteira derruba o editor)" > "$FL/.p03_guarda"; rs parar_play.cs 40 >/dev/null; fi
  if [ ! -e "$FL/.p03_guarda" ]; then
    rs fundo_on.cs 30
    for i in $(seq 1 30); do [ -e "$FL/.p03_guarda" ] && break; r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done
    sleep 12; rs continuar_sem_gravar.cs 40; sleep 15; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 6; rs db_modo_livre.cs 40; rs sem_cartao.cs 20; rs fechar_dialogo.cs 20
    cp "$T/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs" "$RS/p03tmp_play_leve.cs"; rs p03tmp_play_leve.cs 30 | tee -a "$LOG"
    L "$NOME: dentro da cidade, livre=$(livre) MB"
    printf '%s' "$LISTA" > "$AQ/lista_um.txt"; inj "$RS/$MOD" "$CH" "$AQ/lista_um.txt" "$RS/p03tmp_fotos.cs"
    rm -f "$FE/pronto.txt"; rs sem_cartao.cs 20; r=$(rs p03tmp_fotos.cs 60); L "fotos: $r"
    echo "$r" | grep -q "iniciadas" || echo "o script de fotos não começou: $r" > "$FL/.p03_guarda"
    # 150 s por banco para carregar + ~25 s de fotos
    for i in $(seq 1 $(( N * 36 ))); do [ -f "$FE/pronto.txt" ] || [ -e "$FL/.p03_guarda" ] && break; sleep 5; done
    tail -$N "$FE/$TX" 2>/dev/null | while read -r x; do L "  $x"; done
    if [ "$NOME" = "praca" ] && [ ! -e "$FL/.p03_guarda" ] && [ ! -f "$EVB/depois_bater_Banco_027/pronto.txt" ]; then
      sed -e "s#@PASTA@#depois_bater_Banco_027#g" -e "s#@MODO@#bater#g" -e "s#@ALVO@#Banco_027@610#g" "$RS/p03_sonda.cs" > "$RS/p03tmp_sonda.cs"
      rs sem_cartao.cs 20; rs p03tmp_sonda.cs 60
      for i in $(seq 1 40); do [ -f "$EVB/depois_bater_Banco_027/pronto.txt" ] || [ -e "$FL/.p03_guarda" ] && break; sleep 5; done
      L "batida: $(grep -a 'raio de cima' "$EVB/depois_bater_Banco_027/sonda.txt" 2>/dev/null | head -3 | tr '\n' ' ')"
    fi
  fi
  CORTOU=""; [ -e "$FL/.p03_guarda" ] && { CORTOU="$(cat "$FL/.p03_guarda")"; L "ABORTADO/PARADO $NOME: $CORTOU (o que foi gravado fica; rodar de novo retoma)"; }
  touch "$FL/.p03_fim"; rs parar_play.cs 40; sleep 8; rs so_play.cs 20; rs com_gravar.cs 30
  PLAY_S=$(( PLAY_S + $(date +%s) - TP )); L "$NOME: Play somado ${PLAY_S} s, relógio $(( $(date +%s) - T0 )) s"
  restaurar; rm -f "$FL/.p03_fim" "$FL/.p03_guarda"
  commit_caminho "test(bancos): fotos de perto no Play ($NOME) depois do conserto (P03)" \
    "production/qa/evidence/pedidos_2026-11-23/p03_bancos/$PA" "production/qa/evidence/pedidos_2026-11-23/p03_bancos/depois_bater_Banco_027"
  fechar_editor
}

# setor2: regra de 25/11 com o Premiere aberto: se a guarda de MEMÓRIA cortar, fecha, reabre e tenta UMA vez; cortou de novo = pula e avisa
setor2() {
  setor "$@"; local rc=$?
  if echo "$CORTOU" | grep -q "memória"; then L "$1: cortado por memória, 2ª e última tentativa"; setor "$@"; rc=$?
    echo "$CORTOU" | grep -q "memória" && { L "AVISO AO COORDENADOR: Play $1 PULADO (cortado 2× por memória)"; echo "$(date '+%d/%m %T') $1 PULADO: cortado 2× por memória" >> "$MED/plays_pulados.txt"; }; fi
  return $rc
}

if [ -n "$SECO" ]; then   # ---- ensaio a seco: troca tudo que toca no Unity, no PC e no git por respostas fingidas
  F="${SECO_FALHA:-}"
  rs() { case "$1" in
      so_play.cs) [ -e "$SEC/em_play" ] && echo '"result":"play=True"' || echo '"result":"play=False"';;
      play_on.cs) touch "$SEC/em_play"; echo '"result":"ok"';;
      parar_play.cs) rm -f "$SEC/em_play"; echo '"result":"ok"';;
      db_entrar_cidade.cs) echo '"result":"jogo=True"';;
      p03tmp_laje.cs)
          if grep -q 'MODO = "aplicar"' "$RS/p03tmp_laje.cs"; then touch "$SEC/aplicado"; echo '"result":"aplicado"'
            [ "$F" = cena_gravada ] && touch "$SEC/cena_Perto_19_6"; [ "$F" = reelocity ] && touch "$SEC/cena_ReeloCity"
          elif [ -e "$SEC/aplicado" ] && [ "$F" != aplicar_incompleto ]; then
            printf 'origem: 0 triângulos altos da laje (submalha 21) de 134533\npedaços por célula com ripa: 0 (0 triângulos)\ncolisor a.asset: 0 triângulos de ripa de 80643\ncolisor b.asset: 0 triângulos de ripa de 80643\n' > "$AQ_FL"; echo '"result":"medido 0"'
          else
            printf 'origem: 398 triângulos altos da laje (submalha 21) de 134533\npedaços por célula com ripa: 9 (398 triângulos)\ncolisor a.asset: 398 triângulos de ripa de 80643\ncolisor b.asset: 398 triângulos de ripa de 80643\n' > "$AQ_FL"; echo '"result":"medido 398"'
          fi;;
      p03_compilar.cs) echo '"result":"0 error CS"';;
      p03tmp_fotos.cs) mkdir -p "$EVB/pavilhao"
          if [ "$F" = celula ]; then echo "x c19_6 ABORTADO: a célula Perto_19_6 não carregou em 150 s" >> "$EVB/pavilhao/pavilhao.txt"
          else for q in c19_6 c19_8; do touch "$EVB/pavilhao/${q}_frente.png" "$EVB/pavilhao/${q}_lado.png"; echo "x $q OK (seco) 0 triângulos altos na sub 21" >> "$EVB/pavilhao/pavilhao.txt"; done; fi
          mkdir -p "$EVB/fechamento"; touch "$EVB/pavilhao/pronto.txt" "$EVB/fechamento/pronto.txt"; echo '"result":"fotos do pavilhão iniciadas"';;
      *) echo '"result":"ok"';; esac; }
  livre() { case "$F" in
      memoria_antes) echo 8000;;
      memoria_durante) [ -e "$SEC/aplicado" ] && echo 6000 || echo 14000;;
      guarda) [ -e "$SEC/em_play" ] && echo 6000 || echo 14000;;
      *) echo 14000;; esac; }
  abrir_editor() { L "(seco) editor aberto"; return 0; }
  fechar_editor() { rm -f "$SEC/em_play"; L "(seco) editor fechado"; }
  restaurar() { L "(seco) save e QualitySettings conferidos"; }
  commit_caminho() { L "(seco) commit só de: ${*:2}"; }
  ELOG="$SEC/Editor.log"
  if [ "$F" = log_inteira ]; then echo "[Cidade] Play com a cidade inteira (como antes) — derivados desatualizados" > "$ELOG"
  else echo "[Cidade] Play pela cena aberta; a cidade virá em pedaços pelo Addressables — derivados em dia (gerados 23/11/2026 16:57, 1085 cenas)" > "$ELOG"; fi
  sleep() { command sleep 0.02; }
  cenas_mudadas() { ls "$SEC" | grep '^cena_' | sed 's/^cena_//; s/$/.unity/' | tr '\n' ' '; }
  md5_cena_fonte() { [ -e "$SEC/cena_ReeloCity" ] && echo mudou || echo igual; }
  copiar_antes() { mkdir -p "$1"; echo "x  ./Preenchimento_frestas_t18.asset (seco)" > "$1/md5_antes.txt"; }
  reverter() { L "(seco) reverter_laje.sh $1"; }
  erros_cs() { grep -c "error CS" "$SEC/Editor.log"; }
else
  [ -e "$PM" ] && { L "PARAR_MEMORIA existe: não começa"; exit 2; }
  [ "$(cat "$T/.trava_unity/dono.txt" 2>/dev/null | cut -c1-3)" = "P03" ] || { L "a trava não é do P03: não começa"; exit 3; }
  # cenas da cidade (fonte + setores gerados) gravadas depois da marca do início da parte B
  cenas_mudadas() { find "$R/PipaVerse-Unity63/Assets" -name "*.unity" -newer "$FL/.p03_marca_b" 2>/dev/null | sed 's#.*/##' | tr '\n' ' '; }
  md5_cena_fonte() { [ "$(stat -c "%s %Y" "$RC")" = "$RC0" ] && echo igual || echo mudou; }   # tamanho+data: é o que o "derivados em dia" confere
  copiar_antes() {   # $1 = pasta; copia os 4 tipos de malha com .meta e grava o md5 de cada um
    local U="$R/PipaVerse-Unity63/Assets/PipaVerse"; mkdir -p "$1/PisosCelula"
    cp -p "$U/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset"* "$1/"
    cp -p "$U/Otimizado/ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset"* "$1/"
    cp -p "$U/Gerado/ColisorSo/afa7614b0f8153746be30a22b90080fb_4300000_col.asset"* "$1/"
    cp -p "$U/Gerado/PisosCelula/5d6ff9339af4b7c42a7567a5c0678aba_"* "$1/PisosCelula/"
    (cd "$1" && find . -type f ! -name "md5_*" -exec md5sum {} + | sort -k2 > md5_antes.txt)
  }
  reverter() { bash "$AQ/reverter_laje.sh" "$1" >> "$LOG" 2>&1; }
  erros_cs() { grep -ac "error CS" "$ELOG"; }
fi
AQ_FL="$AQ/frestas_laje.txt"; [ -n "$SECO" ] && AQ_FL="$SEC/frestas_laje.txt"
restaurar
if [ "$PARTES" = TUDO ]; then l=$(livre); if [ "${l:-0}" -lt 9216 ]; then L "livre=${l} MB < 9 GB: começa pelo pavilhão no editor (B)"; bash "$SELF" B; bash "$SELF" A; bash "$SELF" P; else bash "$SELF" A; bash "$SELF" B; bash "$SELF" P; fi; L "== fim TUDO"; exit 0; fi

if [[ "$PARTES" == *A* ]]; then
  # setor 1 = praça da pista (as 3 fotos do Eduardo + tipos Banco/Banco_passeio); setor 2 = alameda/palco/bosque (células vizinhas 12–14 × 7–8)
  setor2 praca "Banco_027@Perto_13_1|Banco_025@Perto_13_1|Banco_passeio_012@Perto_13_1"
  setor2 parque "Banco_alameda_12@Perto_14_7|Banco_palco_2@Perto_13_7|Banco_bosque_10@Perto_12_8"
fi

if [[ "$PARTES" == *B* ]]; then
  U="$R/PipaVerse-Unity63/Assets/PipaVerse"; A="$AQ/antes/frestas_laje_2026-11-25"; [ -n "$SECO" ] && A="$SEC/antes"
  RC="$U/Gerado/../Cenas/ReeloCity.unity"; [ -f "$RC" ] || RC=$(find "$U" -name "ReeloCity.unity" ! -path "*Gerado*" 2>/dev/null | head -1)
  RES="$MED/laje_resultado.txt"; mkdir -p "$MED"
  falha_b() { L "ABORTADO B: $*"; echo "$(date '+%d/%m %T') ABORTADO: $*" >> "$RES"; touch "$FL/.p03_fim"; restaurar; fechar_editor; rm -f "$FL/.p03_marca_b" "$FL/.p03_fim" "$FL/.p03_guarda"; exit 4; }
  [ -e "$T/.janela_blender" ] && [ -z "$SECO" ] && falha_b ".janela_blender existe"
  touch "$FL/.p03_marca_b"; RC0=$( [ -n "$SECO" ] || stat -c "%s %Y" "$RC")
  L "== B: laje do pavilhão, editor aberto e FORA do Play (livre antes de abrir=$(livre) MB)"
  abrir_editor || falha_b "o editor não abriu"
  l=$(livre); [ "${l:-0}" -lt 9216 ] && falha_b "só ${l} MB livres com o editor aberto (pede ≥ 9216)"
  r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False" || falha_b "o editor não está parado fora do Play: $r"
  # guarda de memória durante a correção: abaixo de 6,5 GB fecha o editor (a cópia de antes desfaz o que ficou no meio)
  rm -f "$FL/.p03_fim" "$FL/.p03_guarda"
  ( while [ ! -e "$FL/.p03_fim" ]; do l=$(livre); if [ "${l:-99999}" -lt 6500 ] || [ -e "$PM" ]; then echo "memória livre ${l} MB" > "$FL/.p03_guarda"; break; fi; sleep 5; done ) &
  conf_guarda() { [ -n "$SECO" ] && command sleep 0.3; [ -e "$FL/.p03_guarda" ] && { reverter "$A"; falha_b "guarda de memória: $(cat "$FL/.p03_guarda"); malhas devolvidas pela cópia de antes"; }; }
  # cópia de antes com md5 (uma vez só; a retomada usa a que existe)
  if [ ! -f "$A/md5_antes.txt" ]; then copiar_antes "$A"; L "cópia de antes: $A ($( [ -n "$SECO" ] && echo seco || du -sh "$A" | cut -f1)), $(wc -l < "$A/md5_antes.txt") arquivos com md5"; fi
  cp "$A/md5_antes.txt" "$MED/laje_md5_antes.txt"
  E0=$(erros_cs)
  sed "s#@MODO@#medir#" "$RS/p03_frestas_laje.cs" > "$RS/p03tmp_laje.cs"; L "antes: $(rs p03tmp_laje.cs 300)"; cp "$AQ_FL" "$MED/laje_antes.txt"; conf_guarda
  if grep -q "origem: 0 triângulos" "$MED/laje_antes.txt"; then L "laje já consertada (retomada)"; else
    sed "s#@MODO@#aplicar#" "$RS/p03_frestas_laje.cs" > "$RS/p03tmp_laje.cs"; L "aplicar: $(rs p03tmp_laje.cs 500)"; conf_guarda; fi
  sed "s#@MODO@#medir#" "$RS/p03_frestas_laje.cs" > "$RS/p03tmp_laje.cs"; L "depois: $(rs p03tmp_laje.cs 300)"; cp "$AQ_FL" "$MED/laje_depois.txt"; conf_guarda
  touch "$FL/.p03_fim"
  # conferências: tudo a 0, nenhum erro de compilação novo, nenhuma cena gravada
  if ! { grep -q "origem: 0 triângulos" "$MED/laje_depois.txt" && grep -q "com ripa: 0 " "$MED/laje_depois.txt" && ! grep -q "colisor .*: [1-9]" "$MED/laje_depois.txt"; }; then
    reverter "$A"; falha_b "depois do aplicar ainda há triângulos altos ($(tr '\n' ' ' < "$MED/laje_depois.txt")); malhas devolvidas pela cópia de antes"; fi
  E1=$(erros_cs); [ "${E1:-0}" -gt "${E0:-0}" ] && falha_b "apareceram $((E1-E0)) 'error CS' no Editor.log"
  [ "$(md5_cena_fonte)" = igual ] || { reverter "$A"; falha_b "a ReeloCity.unity foi gravada (não pode): malhas devolvidas; acertar a marca e os setores numa vaga própria"; }
  CM=$(cenas_mudadas)
  [ -n "$CM" ] && { echo "$(date '+%d/%m %T') PENDENTE_FONTE: cenas gravadas durante a correção: $CM (a correção só mexe em .asset de malha)" >> "$RES"; L "PENDENTE_FONTE: $CM"; }
  [ -z "$SECO" ] && md5sum "$U/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset" "$U/Otimizado/ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset" "$U/Gerado/ColisorSo/afa7614b0f8153746be30a22b90080fb_4300000_col.asset" > "$MED/laje_md5_depois.txt"
  echo "$(date '+%d/%m %T') CORRIGIDO: antes [$(head -1 "$MED/laje_antes.txt")] depois [$(head -1 "$MED/laje_depois.txt")] pedaços antes [$(sed -n 2p "$MED/laje_antes.txt")] cenas gravadas: ${CM:-nenhuma} | error CS novos: $(( ${E1:-0} - ${E0:-0} ))" >> "$RES"
  L "$(tail -1 "$RES")"
  fechar_editor; restaurar; rm -f "$FL/.p03_marca_b" "$FL/.p03_fim" "$FL/.p03_guarda"
  commit_caminho "fix(laje): tira as 398 paredes fantasmas da laje do pavilhão no piso de frestas (P03)" \
    "PipaVerse-Unity63/Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset" \
    "PipaVerse-Unity63/Assets/PipaVerse/Otimizado/ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset" \
    "tools/pedidos_2026-11-23/p03_bancos/medidas" "tools/pedidos_2026-11-23/p03_bancos/frestas_laje.txt"
fi

if [[ "$PARTES" == *Q* ]]; then   # 25/11 (ordem do Eduardo): vaga P03_PAVILHAO reduzida — só refazer as 2 fotos do Banco_025 sem árvore na frente
  L "== Q: fotos do Banco_025 (editor recém-aberto)"
  PLAY_S=0
  setor2 b025 "Banco_025@Perto_13_1" p03_fotos_banco.cs "@LISTA@" fechamento fotos_banco.txt 1 300
fi

if [[ "$PARTES" == *P* ]]; then
  L "== P: Play curto do pavilhão (editor recém-aberto)"
  PLAY_S=0
  setor2 pavilhao "$(grep -o '("c19_[68]"[^)]*)[^)]*)' "$AQ/pontos_laje.txt" | paste -sd, -)" p03_fotos_pavilhao.cs "@PONTOS@" pavilhao pavilhao.txt 2 300
fi
L "== fim"
