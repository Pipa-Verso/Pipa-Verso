#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — ritmo único dos NPCs + corrida medida + fotos com a câmera presa.  UM Play por editor.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbf_tudo.sh            -> aplica a função única do ritmo (editor fechado), abre, 1 Play, fecha, decide
#   bash tools/pedidos_2026-11-23/p04_npcs/jbf_tudo.sh conferir   -> só se o 1º propôs corrigir a velocidade natural: grava (editor fechado), abre OUTRO editor,
#                                                                    1 Play curto (andar + correr), compara e desfaz se piorou
# 1º comando, na ordem:
#   0) compila a seco os medidores (leve) — sem isso nem pega a trava;
#   1) com a trava e o editor FECHADO: jbn/ritmo/aplicar_ritmo.py (Personagem.RitmoParaVelocidade chamada por Morador, NavegacaoNpc, PersonagemMovel,
#      PeladaPES, RecolherNoite e MultidaoGenies); se o jogo não compilar no editor, desfaz e para;
#   2) encerra os Unity auxiliares (AssetImportWorker) antes do play_on e só entra em Play com 11 GB livres;
#   3) Play (≤ 6 min), câmera do jogo virada para o alvo em todos:
#      F1a  = empinador mandado ANDAR a 8 m (12 s)            F1Mo = Moço com o cachorro a 8 m (10 s)
#      F1Lg = Morador da cidade a 50 m, pose todo quadro (16 s) — grava também jbn_F1Lg_agora_corpos.csv (escala, velocidade natural e ritmo de cada um)
#      F1c  = empinador mandado CORRER 40 m retos em câmera lenta 0,15× SÓ nesta janela, o jogador acompanhando de lado a 6 m (56 s)
#      fotos = 8 andando + 8 correndo com a câmera PRESA ao NPC (5 m de lado, sem HUD), só salvas com quadril, pés e cabeça no quadro (jbf_fotos.cs);
#   4) fecha o editor e decide com ele FECHADO:
#      - guarda de memória derrubou o Play: "SEM MEDIDA POR MEMÓRIA", desfaz o ritmo único (nada fica em Assets sem prova) e sai;
#      - andar de perto pior que o da conferência anterior (E1a/E1Mo, se os csv existirem): desfaz o ritmo único;
#      - senão o ritmo único FICA em Assets, sem commit, para o coordenador conferir;
#      - correr/andar acima de 0,10 m/s com 10 platôs ou mais: só PROPÕE o número (ensaio do corretor) — gravar é o comando "conferir".
set -u
MODO="${1:-medir}"
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbf] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
COR="$W/jbn/corrigir_pelo_plato.py"; RIT="$W/jbn/ritmo/aplicar_ritmo.py"
fim_fechado() { fechar; if [ -z "$(unity)" ]; then return 0; else log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado"; exit 15; fi; }
caiu_memoria() { [ "$1" = 3 ] || [ "$1" = 8 ] || tail -n +"$(($2+1))" "$M/jb.log" | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbf_fotos.cs ue/rs/jb_correr.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbf $MODO: ritmo único dos NPCs, corrida e fotos; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA ($MODO)"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
GRAVEI=""   # o que este comando gravou em Assets (para desfazer se não compilar ou ficar sem prova)
desfazer_meu() { [ "$GRAVEI" = ritmo ] && py "$RIT" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; [ "$GRAVEI" = natural ] && py "$COR" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; GRAVEI=""; }
if [ "$MODO" = conferir ]; then
  G=$(py "$COR" --so-npc F1a F1c F1Mo 2>&1); log "corrigir_pelo_plato (só NPC): $(echo "$G" | tr '\n' '|' | cut -c1-700)"
  echo "$G" | grep -q "^GRAVADO" && GRAVEI=natural || { log "nada a gravar — nada feito"; soltar; exit 0; }
else
  if [ "$(py "$RIT" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "o ritmo único já está em Assets — meço como está"
  else R=$(py "$RIT" 2>&1 | tail -1); log "ritmo único: $R"; echo "$R" | grep -q "^APLICADO" && GRAVEI=ritmo || { log "o patch do ritmo NÃO entrou (outro agente mexeu nas linhas?) — PARO sem abrir o editor"; soltar; exit 7; }; fi
fi
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que gravei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3)
[ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que gravei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Moço~com~o~cachorro segue=6 ts=0.25" jb_chave:1 jb_tp:onde jbf_fotos:"t andar Empinador" jb_correr:"5 40 Empinador ts=0.15"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que gravei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor"
L0=$(grep -a -c "" "$M/jb.log")
if [ "$MODO" = conferir ]; then P=G; rm -f "$M"/jbn_G1*.csv "$M"/jbn_G1*.fim
  JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="G1a=12;G1c=56" JBN_EXTRAS="G1c=ts=0.15 segue=6" \
  JBN_MANDAR="G1a=0.9 14 Empinador;G1c=5 40 Empinador ts=0.15" JBN_LUGARES="G1a|752 1.2 38|Empinador
G1c|-|Empinador" JBN_PERTOS="G1a=Empinador;G1c=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
else rm -f "$M"/jbn_F1*.csv "$M"/jbn_F1*.fim "$M"/jb_seq_F1c_*.txt
  JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=F1c JBN_FOTOS_NOME=Empinador JBN_FOTOS_SCRIPT=jbf_fotos JBN_FOTOS_CORRER="5 40" \
  JBN_CORRER=Empinador JBN_CORRER_EM=nenhum JBN_SEGS="F1a=12;F1Mo=10;F1Lg=16;F1c=56" JBN_EXTRAS="F1c=ts=0.15 segue=6" \
  JBN_MANDAR="F1a=0.9 14 Empinador;F1c=5 40 Empinador ts=0.15" JBN_OLHAR="F1Mo=Moço com o cachorro" JBN_LUGARES="F1a|752 1.2 38|Empinador
F1Mo|-|Moço com o cachorro
F1Lg|-|Morador da cidade
F1c|-|Empinador" JBN_PERTOS="F1a=Empinador;F1Mo=Moço com o cachorro;F1Lg=longe:Morador da cidade;F1c=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fi
fim_fechado   # daqui em diante o editor está FECHADO: tudo o que se grava ou desfaz em Assets é com ele fechado
if caiu_memoria $RC $L0; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; [ -n "$GRAVEI" ] && { log "o que gravei ficou sem prova: desfaço"; desfazer_meu; }; soltar; exit 3; fi
if [ "$MODO" = conferir ]; then
  X=$(py "$COR" --piorou F1a F1c -- G1a G1c 2>&1); RC2=$?; log "antes × depois da correção: $(echo "$X" | tr '\n' '|' | cut -c1-400)"
  if [ $RC2 = 1 ]; then desfazer_meu; log "PIOROU: correção das velocidades naturais DESFEITA"; else log "não piorou: a correção das velocidades naturais FICA em Assets, sem commit"; fi
  py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbf_conferir.txt" G1a G1c > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbf_conferir.txt — $(sed -n 2,3p "$M/deslize_plato_jbf_conferir.txt" | tr '\n' ' ' | cut -c1-320)"
else
  if [ "$GRAVEI" = ritmo ] && ls "$M"/jbn_E1a_agora_apoios.csv > /dev/null 2>&1; then
    X=$(py "$COR" --piorou E1a E1Mo -- F1a F1Mo 2>&1); RC2=$?; log "andar de perto, antes (E1) × com o ritmo único (F1): $(echo "$X" | tr '\n' '|' | cut -c1-400)"
    if [ $RC2 = 1 ]; then desfazer_meu; log "PIOROU: ritmo único DESFEITO"; else log "não piorou: o ritmo único FICA em Assets, sem commit"; fi
  else log "sem os csv E1a da conferência anterior para comparar: o ritmo único fica como está (${GRAVEI:-já estava}) — decidir pelo resumo"; fi
  log "de perto (pose nova ≥ 95 %): $(py "$COR" --perto-ruim F1a F1c F1Mo 2>&1 | tr '\n' '|' | cut -c1-300)"
  log "PROPOSTA do corretor (ensaio, nada gravado; gravar = jbf_tudo.sh conferir): $(py "$COR" --ensaio --so-npc F1a F1c F1Mo 2>&1 | tr '\n' '|' | cut -c1-700)"
  [ -e "$M/jbn_F1Lg_agora_corpos.csv" ] && log "longe, corpo a corpo (escala; natural; ritmo): $(sed -n 2,9p "$M/jbn_F1Lg_agora_corpos.csv" | tr '\n' '|' | cut -c1-600)"
  py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbf.txt" F1a F1Mo F1Lg F1c > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbf.txt — $(sed -n 2,3p "$M/deslize_plato_jbf.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
  for g in andar correr; do [ -e "$M/jb_seq_F1c_$g.txt" ] && log "fotos $g: $(grep -a RESULTADO "$M/jb_seq_F1c_$g.txt" | cut -c1-220)" || log "fotos $g: SEM SEQUÊNCIA"; done
fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); ritmo único em Assets: $(py "$RIT" --conferir 2>&1 | tail -1); correção das velocidades gravada: $([ -e "$W/antes/corrigir_pelo_plato_desfazer.json" ] && echo sim || echo não)"
