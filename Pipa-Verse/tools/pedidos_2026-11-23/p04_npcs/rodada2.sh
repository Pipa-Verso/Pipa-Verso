#!/bin/bash
# 24/11/2026 (P04, ordem 17:20) — RODADA À PROVA DE QUEDA, um setor por vez. Uso: bash rodada2.sh <setor> [passo]
#   setores: campao | praca | vila | laje      (ordem sugerida; cada um ≤ 10 min de Play)
#   passos (cada um grava em disco e cria medidas/feito/<setor>_<passo>; ao rodar de novo, o que já tem marca é PULADO = retomada):
#     antes      censo + pisadas + velocidade natural + desempenho (só no campão) + fotos, com o código de hoje
#     aplicar    (fora do Play) patches 2, 3 (com a velocidade natural medida) e 4, compila e confere 0 erros   — só uma vez, no campão
#     depois     o mesmo do "antes" com o código novo
#   Quem chama pega as travas (.trava_unity + .trava_codigo) e confere a fila. Commit por caminho ao fim de cada setor (sem push).
# Ao começar: devolve o save do Eduardo (md5 5e2f9d40…) e o QualitySettings, caso uma rodada anterior tenha morrido no meio.
# GUARDA: a cada 5 s mede a memória LIVRE do PC; abaixo de 6,5 GB (ou com tools/.PARAR_MEMORIA) sai do Play e para o passo.
# MODO LEVE (25/11, corrigido pelo CQ): só o trânsito (TrafegoCidade) é desligado; nível do streaming e multidão ficam como no jogo.
#   Moradores, empinadores, animais e assentos NÃO são desligados (são o objeto do teste). A multidão VAT já é desligada no jogo.
set -u
SETOR="${1:?setor}"; SO="${2:-}"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; F="$M/feito"
EV="D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"; MD5_OK=5e2f9d401ff689a8586e90df1911060b
mkdir -p "$F" "$EV"; cd "$T"
log() { echo "$(date +%H:%M:%S) [$SETOR] $*" | tee -a "$M/rodada2.log"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
censo() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" "${3:-60}"; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
guarda_ok() { [ ! -e "$T/.PARAR_MEMORIA" ] && awk -v l="$(livre)" 'BEGIN{exit !(l >= 6.5)}'; }
feito() { [ -e "$F/${SETOR}_$1" ]; }
marca() { date +%H:%M:%S > "$F/${SETOR}_$1"; }
esperar() { local s=$1; while [ $s -gt 0 ]; do guarda_ok || { log "GUARDA: livre $(livre) GB ou .PARAR_MEMORIA -> saindo do Play"; rs parar_play.cs 30; exit 3; }; sleep 5; s=$((s-5)); done; }

# --- 0) restauro de segurança (rodada anterior pode ter morrido no meio)
if [ "$(md5sum "$SAVE" | cut -d' ' -f1)" != "$MD5_OK" ]; then cp "$SAVE_OK" "$SAVE"; log "save devolvido (md5 $(md5sum "$SAVE" | cut -d' ' -f1))"; fi
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null)
guarda_ok || { log "livre $(livre) GB < 6,5 ou .PARAR_MEMORIA: não começo"; exit 3; }

case "$SETOR" in
  campao) TP="752 1.2 38"; OLHAR="764 40 6";;     # Praça do Vento: piquenique 2/3, empinadores, cão do dono (vídeo do Eduardo)
  praca)  TP="680 0.6 76"; OLHAR="671 70 6";;     # praça da pista: Banco_025/026/027, passeio_012–015, moradores 11/01/Malandro
  vila)   TP="-8 6.5 -20"; OLHAR="-8 -27 5";;     # Vila: "Morador sentado" na cadeira, gatos, galinhas, cães
  laje)   TP="0 0.6 330"; OLHAR="10 340 8";;      # Laje Nova: empinadores e moradores
  *) echo "setor?"; exit 1;;
esac

entrar() {
  log "entrar no Play (livre $(livre) GB)"; cp "$SAVE" "$W/save/jogador_$(date +%H%M%S).json"
  L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")   # medida "0 exceções no Console durante o Play" (conta só do Play para frente)
  r=$(rs so_play.cs 20)
  if ! echo "$r" | grep -q "play=True"; then
    rs sem_gravar.cs 30; rs play_on.cs 30; esperar 25
    for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; esperar 5; done
    rs fundo_on.cs 30; esperar 3
    for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; esperar 8; done
    esperar 15; rs continuar_sem_gravar.cs 40; esperar 20; rs fundo_on.cs 30; rs db_modo_livre.cs 40; esperar 8; rs db_modo_livre.cs 40
  fi
  rs p04_dlg.cs 30                                                         # câmera de conversa presa do Cap. 1 (só no teste)
  rs p04_leve.cs 30        # leve: só o trânsito desligado (multidão, moradores e streaming como no jogo)
  censo "tp $TP" 30; esperar 20                                            # nasce na Vila: espera a Vila descarregar antes de medir
  X0=${TP%% *}; Z0=${TP##* }
  for i in $(seq 1 18); do s=$(rs p04_setor.cs 20); jx=$(echo "$s" | grep -o 'jogador=[-0-9]*' | cut -d= -f2); jz=$(echo "$s" | grep -o ',[-0-9]*"$' | tr -d ',"')
    if [ -z "$jx" ] || [ $(( (jx-(${X0%.*}))*(jx-(${X0%.*})) + (jz-(${Z0%.*}))*(jz-(${Z0%.*})) )) -gt 100 ]; then log "jogador fora do setor ($jx,$jz): tp de novo"; censo "tp $TP" 30; esperar 10; continue; fi   # 25/11: o 1º tp às vezes não pega
    log "setor: $s"; echo "$s" | grep -q "pronto=True" && echo "$s" | grep -qv "moradores80=0 " && break; esperar 5; done   # Play por setores: só mede com Perto_/Medio_ carregados e moradores lá
  echo "$s" >> "$M/setor_${SETOR}.txt"
  censo "olhar $OLHAR" 30; censo "trava" 30; rs p04_sem_quebra.cs 30; esperar 10
}
sair() { local X="$M/excecoes_${SETOR}_$(date +%H%M).txt"; tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -E "^[A-Za-z.]*Exception:" > "$X"; log "exceções no Console durante o Play: $(grep -c "" "$X") (PlayableGraph: $(grep -c PlayableGraph "$X"))"
  rs parar_play.cs 30; esperar 10; cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }; (cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null); }

medir() {   # $1 = antes | depois
  local fase=$1
  feito "${fase}_censo"   || { censo "medir ${SETOR}_${fase} 40 70" 30; esperar 48; censo ler 30 > "$M/censo_${SETOR}_${fase}.txt"; marca "${fase}_censo"; }
  feito "${fase}_pisadas" || { arg p04_passeio "6 30 todos" 30; esperar 36; arg p04_passeio ler 30 > "$M/pisadas_${SETOR}_${fase}.txt"; marca "${fase}_pisadas"; }
  if [ "$SETOR" = campao ]; then
    feito "${fase}_natural" || { N=$(censo "perto 40" 30 | grep -o 'morador [^@]*' | head -1 | sed 's/morador //; s/ d=.*//'); arg p04_natural "$N andar 6" 30; esperar 8; arg p04_natural "$N correr 6" 30; esperar 8; arg p04_natural ler 30 > "$M/natural_${fase}.txt"; marca "${fase}_natural"; }
    feito "${fase}_perf" || { for m in novo semlod congelado; do arg p04_perf "modo $m" 30; esperar 5; arg p04_perf "medir ${fase}_$m 20" 30; esperar 24; done; arg p04_perf "modo novo" 30; marca "${fase}_perf"; }
  fi
  if [ "$SETOR" = praca ]; then
    feito "${fase}_t29" || { sed "s#@ARG@#p04_${fase}#g" "$RS/t29_banco5.cs" > "$RS/p04tmp_t29.cs"; rs p04tmp_t29.cs 60; esperar 120; sed "s#@ARG@#ler#g" "$RS/t29_banco5.cs" > "$RS/p04tmp_t29.cs"; rs p04tmp_t29.cs 30 > "$M/t29_${fase}.txt"; marca "${fase}_t29"; }
  fi
  feito "${fase}_fotos" || { censo "foto ${SETOR}_${fase}_como_jogador_ve" 30; censo "fov 14" 30; esperar 3; censo "foto ${SETOR}_${fase}_zoom" 30; censo "fov 40" 30; marca "${fase}_fotos"; }
}

commit_setor() {
  cd "D:/Pipa Verse/Pipa-Verse"
  git add -- "tools/pedidos_2026-11-23/p04_npcs/medidas" "production/qa/evidence/pedidos_2026-11-23/p04_npcs" "production/pedidos-2026-11-23/p04_npcs/RELATORIO.md" 2>/dev/null
  git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(p04): medidas e fotos do setor $SETOR ($(date +%d/%m\ %H:%M))

Task: production/pedidos-2026-11-23/p04_npcs (P04)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" && log "commit $(git log --oneline -1 | cut -c1-9)"; cd "$T"
}

if [ "${SO#v[0-9]}" != "$SO" ]; then   # v3, v3p6, v4, ...: fase = $SO   # 25/11 V3: uma medida do estado atual (revertido) por setor, com retomada e commit do setor
  case "$SETOR" in   # casos do vídeo/foto do Eduardo, um retrato de perto por caso
    campao) CASOS="Empinador|Mãe no piquenique|Cachorro|Cao_Praca";;
    praca)  CASOS="Moço com o cachorro|Cao_Praca|Morador da cidade 11|Morador da cidade 01|Malandro|Banco";;
    vila)   CASOS="Morador sentado|Gato|Galinha|Cachorro";;
    laje)   CASOS="Empinador|Morador";;
  esac
  if ! feito ${SO}_fotos; then
    entrar
    if [ "$SETOR" = praca ] && [ "$SO" = v4 ]; then   # 25/11 V4: sentados POR COMANDO antes do censo (11, 01, Malandro + 1 por tipo de banco)
      SENT=$(arg p04_sentar x 30 | grep -o '"result":"[^"]*"' | sed 's/"result":"//; s/"$//'); log "sentar por comando: $SENT"
      [ -n "$SENT" ] && CASOS="$SENT|$CASOS"; esperar 35
    fi
    medir $SO
    if [ "$SETOR" = campao ] && [ "$SO" = v4 ]; then   # 25/11 V4: pé de apoio, fase do clipe e raiz por quadro (2 empinadores + 1 morador, 10 s em reta)
      r=$(arg p04_pe_quadro 10 30); log "pe_quadro: $r"; esperar 15; log "pe_quadro: $(arg p04_pe_quadro ler 30)"
    fi
    if [ "$SETOR" = campao ] && [ "$SO" = v4 ]; then   # 25/11 V4: peles Genies (membro × corpo) e A/B do tornozelo dos empinadores
      rs p04_pele_ossos.cs 30 > "$M/pele_ossos_rs.txt"; log "peles: $(head -c 300 "$M/pele_ossos.txt" 2>/dev/null | tr '\n' ' ')"
      arg p04_ab_pes b 30 > /dev/null; esperar 5; censo "medir ${SETOR}_v4_ab 40 70" 30; esperar 48; censo ler 30 > "$M/censo_${SETOR}_v4_ab.txt"; arg p04_ab_pes a 30 > /dev/null
    fi
    IFS='|' read -ra CS <<< "$CASOS"
    for c in "${CS[@]}"; do r=$(arg p04_foto_caso "$c" 30); log "foto caso $c: $r"; esperar 3; censo "foto ${SETOR}_${SO}_perto_$(echo "$c" | tr ' ' '_')" 30; done
    arg p04_foto_caso solta 30; sair
  fi
  commit_setor; log "setor $SETOR ($SO) terminado"; exit 0
fi
if [ "$SO" = fotos ]; then   # 25/11 V4: só as fotos de perto (ferramenta corrigida: parte do ponto do setor e volta), com sentados por comando
  entrar
  SENT=$(arg p04_sentar x 30 | grep -o '"result":"[^"]*"' | sed 's/"result":"//; s/"$//'); log "sentar por comando: $SENT"; esperar 35
  IFS='|' read -ra CS <<< "${SENT}|Moço com o cachorro|Cao_Praca"
  for c in "${CS[@]}"; do [ -z "$c" ] && continue; r=$(arg p04_foto_caso "$c" 30); log "foto caso $c: $r"; esperar 3; censo "foto ${SETOR}_v4f_perto_$(echo "$c" | tr ' ' '_')" 30; censo "fov 40" 30; arg p04_foto_caso solta 30 > /dev/null; esperar 2; censo "foto ${SETOR}_v4f_como_jogador_ve_$(echo "$c" | tr ' ' '_')" 30; done
  sair; commit_setor; log "fotos $SETOR (v4f) terminadas"; exit 0
fi
if [ "$SO" = natural ]; then   # 25/11: diagnóstico + velocidade natural (andar/correr) num NPC Genies de verdade
  entrar; rs p04_lista_pers.cs 30 > "$M/lista_personagens.txt"; log "lista: $(cut -c1-600 "$M/lista_personagens.txt")"
  arg p04_natural "* andar 6" 30 | tee -a "$M/rodada2.log"; esperar 10; arg p04_natural "* correr 6" 30 | tee -a "$M/rodada2.log"; esperar 10
  arg p04_natural ler 30 > "$M/natural_antes.txt"; log "natural: $(cut -c1-400 "$M/natural_antes.txt")"; sair; exit 0
fi
if [ -z "$SO" ] || [ "$SO" = antes ]; then
  if ! feito antes_fotos; then entrar; medir antes; sair; fi
fi
if [ "$SETOR" = campao ] && { [ -z "$SO" ] || [ "$SO" = aplicar ]; } && ! feito aplicar; then
  AND=$(grep -o "andar: [0-9]* amostras de apoio, velocidade natural (mediana do pé de apoio para trás) [0-9.,]*" "$M/natural_antes.txt" | grep -o "[0-9]*[.,][0-9]*$" | tr ',' '.')
  COR=$(grep -o "correr: [0-9]* amostras de apoio, velocidade natural (mediana do pé de apoio para trás) [0-9.,]*" "$M/natural_antes.txt" | grep -o "[0-9]*[.,][0-9]*$" | tr ',' '.')
  log "aplicar patches (andar $AND m/s, correr $COR m/s)"
  ( cd "$W" && PYTHONIOENCODING=utf-8 python -I patch2/aplicar2.py && PYTHONIOENCODING=utf-8 PYTHONIOENCODING=utf-8 python -I patch4/aplicar4.py && PYTHONIOENCODING=utf-8 python -I patch5/aplicar5.py ) > "$M/aplicar.out" 2>&1; rc=$?; cat "$M/aplicar.out" >> "$M/rodada2.log"; [ $rc -eq 0 ] || { log "FALHA NO APLICAR"; exit 4; }
  rs p04_compilar_tudo.cs 90; t0=$(date +%s)
  until [ "$(stat -c %Y "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Library/ScriptAssemblies/Assembly-CSharp.dll")" -gt "$t0" ] || tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; do sleep 10; done
  if tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; then log "ERRO DE COMPILAÇÃO — desfazer"; exit 5; fi
  log "compilou 0 erros"; marca aplicar
fi
if [ -z "$SO" ] || [ "$SO" = depois ]; then
  if ! feito depois_fotos; then entrar; medir depois; sair; fi
fi
commit_setor
log "setor $SETOR terminado"
