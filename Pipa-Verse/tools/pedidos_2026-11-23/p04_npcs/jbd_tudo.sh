#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — DESLIZE PELO PLATÔ, em DOIS Plays (não cabe em um de 6 min). ORDEM: primeiro o 1, depois o 2.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbd_tudo.sh 1   -> calibração: JOGADOR andando e correndo em câmera lenta (0,25×: o Play do editor dá ~21 quadros/s e o
#        apoio do jogador dura 0,14 s), 3 empinadores postos para correr, e um NPC andando a 50 m com a chave do LOD desligada × ligada.
#        Aplica jbn/lod/aplicar_lod.py só para essa medida e DESFAZ no fim (Assets volta ao que era).
#        JBD_MANTER_LOD=auto (padrão): o patch do LOD FICA se o NPC a 50 m melhorar 0,05 m/s ou mais no platô e o fps não cair mais de 1 quadro/s
#        (corrigir_pelo_plato.py --lod P1Lg); senão é desfeito. JBD_MANTER_LOD=nao desfaz sempre; =sim mantém sempre.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbd_tudo.sh 3   -> CONFERÊNCIA depois de python -I jbn/corrigir_pelo_plato.py (que grava as velocidades naturais medidas):
#        o roteiro do 1 + 2 encurtado (jogador andando e correndo, 3 corredores, Morador 94 e Moço a 8 m). Se o jogo não compilar ou algum caso PIORAR
#        mais de 0,03 m/s no platô contra o Play 1/2, desfaz a correção (corrigir_pelo_plato.py --desfazer) com o editor fechado.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbd_tudo.sh 2   -> Moradores da cidade 94, 33 e 96 a 8 m (22 s cada, alvo ≥ 20 apoios) e o jogador em rampa e escada
#        com o andar/correr de fato tocando (≥ 70 quadros válidos por fase). Não altera Assets.
# Os dois: compilam a seco os medidores -> pegam a trava (ocupada: SAEM) -> conferem Temp/UnityLockfile e memória -> abrem o editor (erro: fecham e PARAM)
# -> UM Play -> fecham, devolvem o QualitySettings, soltam a trava -> resumo em medidas/deslize_plato_<1|2>.txt (e tornozelo_jogador_terreno.txt no 2).
set -u
QUAL="${1:?1, 2 ou 3}"; T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbd$QUAL] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
APLIQUEI=0; desfazer_lod() { [ $APLIQUEI = 1 ] && { python -I "$W/jbn/lod/aplicar_lod.py" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; APLIQUEI=0; }; }
SCRIPTS="jb_npcs jb_chave jb_tp jb_fotos jb_correr jb_terreno"
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_seco_rs.py" $(for f in $SCRIPTS; do echo "ue/rs/$f.cs"; done) > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco (medidas/jb_seco_rs.txt) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (deslize pelo platô, Play $QUAL de 2)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
if [ "$QUAL" = 1 ] && ! grep -q "AndandoSemprePose" "$S/Mundo/LodPersonagens.cs"; then python -I "$W/jbn/lod/aplicar_lod.py" 2>&1 | tail -1 | tee -a "$M/jb.log"; grep -q "AndandoSemprePose" "$S/Mundo/LodPersonagens.cs" && APLIQUEI=1 || log "patch do LOD NÃO aplicado (âncora mudou?) — a medida de longe sai sem a chave"; fi
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  log "EDITOR ABRIU COM ERRO (lockfile/sem resposta): $(grep -a -i -m2 'UnityLockfile\|another Unity instance\|Multiple Unity instances\|Error!' "$ELOG" | tr '\n' ' ' | cut -c1-240) — fecho e PARO"
  fechar; [ -z "$(unity)" ] && { desfazer_lod; soltar; } || log "EDITOR AINDA ABERTO — trava mantida (o patch do LOD ficou aplicado: $APLIQUEI)"; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:300}) — fecho e PARO"; fechar; [ -z "$(unity)" ] && { desfazer_lod; [ "$QUAL" = 3 ] && [ -e "$W/antes/corrigir_pelo_plato_desfazer.json" ] && python -I "$W/jbn/corrigir_pelo_plato.py" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; soltar; }; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim jog=andar ts=0.25" jb_chave:1 jb_tp:onde jb_fotos:"t andar" jb_correr:"5 25 Empinador #2" jb_terreno:t; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto"; fechar; [ -z "$(unity)" ] && { desfazer_lod; soltar; }; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam"
rm -f "$M"/jbn_P${QUAL}*.csv "$M"/jbn_P${QUAL}*.fim; [ "$QUAL" = 1 ] || [ "$QUAL" = 2 ] || [ "$QUAL" = 3 ] || { log "uso: 1, 2 ou 3"; fechar; [ -z "$(unity)" ] && soltar; exit 1; }
if [ "$QUAL" = 1 ]; then
  JBN_SEG=14 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_ANTES_EM=P1Lg JBN_LOD_EM=P1Lg JBN_CORRER=Empinador JBN_CORRER_EM=P1Cr JBN_CORRER_N=3 \
  JBN_SEGS="P1Ja=24;P1Jc=14;P1Cr=22;P1Lg=14" JBN_EXTRAS="P1Ja=jog=andar ts=0.25;P1Jc=jog=correr ts=0.25;P1Cr=ts=0.25" JBN_LUGARES="P1Ja|752 1.2 38|Jogador
P1Jc|-|Jogador
P1Cr|-|Empinador
P1Lg|-|Morador da cidade" JBN_PERTOS="P1Lg=longe:Morador da cidade" bash "$W/jbn_play.sh" > /dev/null 2>&1
  LOCAIS="P1Ja P1Jc P1Cr P1Lg:antes P1Lg"
elif [ "$QUAL" = 3 ]; then
  JBN_SEG=14 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_CORRER=Empinador JBN_CORRER_EM=P3Cr JBN_CORRER_N=3   JBN_SEGS="P3Ja=18;P3Jc=12;P3Cr=18;P3Ma=16;P3Mo=14" JBN_EXTRAS="P3Ja=jog=andar ts=0.25;P3Jc=jog=correr ts=0.25;P3Cr=ts=0.25" JBN_LUGARES="P3Ja|752 1.2 38|Jogador
P3Jc|-|Jogador
P3Cr|-|Empinador
P3Ma|-|Morador da cidade 94
P3Mo|-|Moço com o cachorro" JBN_PERTOS="P3Ma=Morador da cidade 94;P3Mo=Moço com o cachorro" bash "$W/jbn_play.sh" > /dev/null 2>&1
  LOCAIS="P3Ja P3Jc P3Cr P3Ma P3Mo"
else
  rm -f "$M"/jb_terreno.csv "$M"/jb_terreno.fim
  JBN_SEG=22 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_TERRENO=terreno JBN_LUGARES="P2Ma|752 1.2 38|Morador da cidade 94
P2Mb|-|Morador da cidade 33
P2Mc|-|Morador da cidade 96" JBN_PERTOS="P2Ma=Morador da cidade 94;P2Mb=Morador da cidade 33;P2Mc=Morador da cidade 96" bash "$W/jbn_play.sh" > /dev/null 2>&1
  LOCAIS="P2Ma P2Mb P2Mc"
fi
fechar
if [ -z "$(unity)" ]; then
  if [ "$QUAL" = 1 ] && [ $APLIQUEI = 1 ]; then   # LOD: fica só se o NPC a 50 m melhorou no platô e o fps não caiu mais de 1 quadro/s
    V=$(PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jbn/corrigir_pelo_plato.py" --lod P1Lg 2>&1 | tail -1); log "$V"
    case "${JBD_MANTER_LOD:-auto}" in sim) MANTER=1;; nao) MANTER=0;; *) echo "$V" | grep -q "=> MANTER" && MANTER=1 || MANTER=0;; esac
    if [ $MANTER = 1 ]; then log "patch do LOD MANTIDO em Assets (sem commit: quem commita é o coordenador; desfazer: python -I jbn/lod/aplicar_lod.py --desfazer)"; APLIQUEI=0; else desfazer_lod; fi
  else desfazer_lod; fi
  if [ "$QUAL" = 3 ] && [ -e "$W/antes/corrigir_pelo_plato_desfazer.json" ]; then   # conferência: piorou contra o Play 1/2 -> desfaz a correção
    V=$(PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jbn/corrigir_pelo_plato.py" --piorou P1Ja P1Jc P1Cr P2Ma -- P3Ja P3Jc P3Cr P3Ma 2>&1); RC=$?; log "antes × depois da correção: $(echo "$V" | tr '
' '|' | cut -c1-500)"
    if [ $RC = 1 ]; then python -I "$W/jbn/corrigir_pelo_plato.py" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; log "PIOROU: correção DESFEITA"; else log "não piorou: a correção FICA (sem commit: quem commita é o coordenador)"; fi
  fi
  soltar
else log "EDITOR AINDA ABERTO — trava mantida (o patch do LOD ficou aplicado: $APLIQUEI)"; fi
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jbq_resumo.py" "$M" "$M/deslize_plato_$QUAL.txt" $LOCAIS > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_$QUAL.txt — $(grep -a '^JOGADOR' "$M/deslize_plato_$QUAL.txt" | cut -c1-300 | tr '\n' ' ')$(sed -n 2p "$M/deslize_plato_$QUAL.txt" | cut -c1-200)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
if [ "$QUAL" = 2 ]; then [ -e "$M/jb_terreno.csv" ] && { PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_analisar.py" "$M/jb_terreno.csv" "$M/tornozelo_jogador_terreno.txt" > /dev/null 2>&1; log "terreno: $(cut -c1-500 "$M/jb_terreno.fim") | $(sed -n 3p "$M/tornozelo_jogador_terreno.txt" | cut -c1-140)"; } || log "terreno SEM csv (ver medidas/jb_terreno.fim)"; fi
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); LodPersonagens com o patch: $(grep -c AndandoSemprePose "$S/Mundo/LodPersonagens.cs")"
