#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — ÚLTIMA do andar. COMANDO ÚNICO:   bash tools/pedidos_2026-11-23/p04_npcs/jbe_tudo.sh
# O LOD de quem anda na tela JÁ ESTÁ NO JOGO (commit 5a1b1f696, LodPersonagens.AndandoSemprePose = true): este roteiro NÃO aplica nem desfaz o patch — só
# alterna a chave estática para medir desligada × ligada e a deixa LIGADA no fim. A "decisão" do LOD aqui é só um AVISO.
# A câmera do jogo é virada para o NPC medido (CameraRig.yaw) e o apoio só conta com a pose nova em 95 % ou mais dos quadros dele.
# 1 Play ≤ 6 min no Campão, 4 casos (alvo: 10 platôs ou mais em cada):
#   E1a = empinador mandado ANDAR, a 8 m; E1c = empinador mandado CORRER em câmera lenta (+ 8 fotos de câmera parada andando e correndo);
#   E1Mo = Moço com o cachorro a 8 m; E1Lg = um Morador da cidade a 50 m NO QUADRO com a chave alternando desligada/ligada 3 vezes (fps = mediana de 3 janelas).
# MEMÓRIA: só entra em Play com 11 GB livres ou mais com o editor de pé (JBN_LIVRE_MIN). Se a guarda derrubar o Play (6,5 GB) NÃO se conclui nada:
#   o log diz "SEM MEDIDA POR MEMÓRIA" e o roteiro sai sem alterar nem desfazer nada.
# 2º Play curto, no mesmo editor, só se precisar:
#   - npc_andar ou npc_correr acima de 0,10 m/s no platô com 10 platôs ou mais: jbn/corrigir_pelo_plato.py --so-npc --sem-teto (só a velocidade natural dos
#     NPCs, a mesma conta do jogador — velocidade ÷ natural, mesmo teto 2,2×), compila e mede de novo (E2a, E2c); se piorar ou não compilar, desfaz;
#   - fps caiu mais de 1 com a chave ligada (mediana de 3 janelas): repete a janela de longe com LodPersonagens.Medio = 60 m (E2Lm) para dizer se o custo some.
# Nada é commitado aqui: o que mudar em Assets (só a correção das velocidades naturais, se houver) fica sem commit para o coordenador conferir.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbe] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
COR="$W/jbn/corrigir_pelo_plato.py"
grep -q "AndandoSemprePose" "$S/Mundo/LodPersonagens.cs" || { log "o LOD (AndandoSemprePose) NÃO está em Assets: este roteiro não aplica o patch — nada feito"; exit 6; }
# compilação a seco dos 6 scripts de medida ANTES de pegar a trava (leve: um arquivo por vez; não é a compilação do jogo): nenhum Play é gasto com medidor quebrado
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jb_fotos.cs ue/rs/jb_correr.cs ue/rs/jb_medio.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (deslize pelo platô com a câmera no NPC + LOD desligado × ligado; 1 Play, 2 se precisar)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  log "EDITOR ABRIU COM ERRO (lockfile/sem resposta): $(grep -a -i -m2 'UnityLockfile\|another Unity instance\|Multiple Unity instances\|Error!' "$ELOG" | tr '\n' ' ' | cut -c1-240) — fecho e PARO"
  fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:300}) — não é desta medida; fecho e PARO sem mexer em nada"; fechar; [ -z "$(unity)" ] && soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Moço~com~o~cachorro alt=7 ts=0.25" jb_chave:1 jb_tp:onde jb_fotos:"t andar" jb_correr:"5 30 Empinador ts=0.25" jb_medio:60; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; fechar; [ -z "$(unity)" ] && soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam no editor"
sem_memoria() { log "SEM MEDIDA POR MEMÓRIA ($1): a guarda tirou o jogo do Play ou não havia 11 GB livres. NADA é concluído, nada foi alterado nem desfeito."; fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit 3; }
rm -f "$M"/jbn_E[12]*.csv "$M"/jbn_E[12]*.fim "$M"/jb_seq_E1*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_LIVRE_MIN=11 JBN_SEG=16 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=E1c JBN_FOTOS_NOME=Empinador JBN_CORRER=Empinador JBN_CORRER_EM=nenhum \
JBN_SEGS="E1a=16;E1c=18;E1Mo=16;E1Lg=42" JBN_EXTRAS="E1c=ts=0.25;E1Lg=alt=7" JBN_MANDAR="E1a=0.9 14 Empinador;E1c=5 30 Empinador ts=0.25" JBN_OLHAR="E1Mo=Moço com o cachorro" JBN_LUGARES="E1a|752 1.2 38|Empinador
E1c|-|Empinador
E1Mo|-|Moço com o cachorro
E1Lg|-|Morador da cidade" JBN_PERTOS="E1a=Empinador;E1c=Empinador;E1Mo=Moço com o cachorro;E1Lg=longe:Morador da cidade" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
{ [ $RC = 3 ] || [ $RC = 8 ] || tail -n +"$((L0+1))" "$M/jb.log" | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; } && sem_memoria "Play 1, saída $RC"
# ---------------- LOD: só AVISO (o patch fica como está no jogo; a chave termina LIGADA)
V=$(py "$COR" --lod E1Lg 2>&1 | tail -1); log "AVISO do LOD (não muda nada): $V"
QUEDA=$(echo "$V" | sed -n 's/.*fps (mediana de 3 janelas) \([0-9.]*\) -> \([0-9.]*\).*/\1 \2/p' | awk '{print ($1 - $2 > 1.0) ? 1 : 0}'); QUEDA=${QUEDA:-0}
[ "$QUEDA" = 1 ] && log "AVISO: o fps caiu mais de 1 com a chave ligada — vou medir de novo com Medio = 60 m no 2º Play"
# ---------------- o andar/correr de perto passou de 0,10 m/s no platô?
P=$(py "$COR" --perto-ruim E1a E1c E1Mo 2>&1); RUIM=$?; log "de perto (pose nova ≥ 95 %): $(echo "$P" | tr '\n' '|' | cut -c1-300)"
GRAVOU=0
if [ $RUIM = 1 ] && bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  G=$(py "$COR" --so-npc --sem-teto --editor-aberto E1a E1c E1Mo 2>&1); log "corrigir_pelo_plato (só NPC, mesmo teto do jogador): $(echo "$G" | tr '\n' '|' | cut -c1-700)"
  if echo "$G" | grep -q "^GRAVADO"; then
    if bash "$W/jb_play.sh" compilar "$S/Personagem.cs" > /dev/null 2>&1; then GRAVOU=1
    else log "o jogo não compilou com a correção (ou a dll não ficou mais nova) — desfaço"; py "$COR" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; bash "$W/jb_play.sh" compilar "$S/Personagem.cs" > /dev/null 2>&1; fi
  fi
fi
if [ $GRAVOU = 1 ] || [ "$QUEDA" = 1 ]; then   # 2º Play curto no mesmo editor
  LUG2=""; PER2=""; SEG2=""; EXT2=""; MAN2=""; PRE2=""
  [ $GRAVOU = 1 ] && { LUG2="E2a|752 1.2 38|Empinador
E2c|-|Empinador"; PER2="E2a=Empinador;E2c=Empinador"; SEG2="E2a=16;E2c=18"; EXT2="E2c=ts=0.25"; MAN2="E2a=0.9 14 Empinador;E2c=5 30 Empinador ts=0.25"; }
  [ "$QUEDA" = 1 ] && { LUG2="${LUG2:+$LUG2
}E2Lm|$([ -z "$LUG2" ] && echo '752 1.2 38' || echo '-')|Morador da cidade"; PER2="${PER2:+$PER2;}E2Lm=longe:Morador da cidade"; SEG2="${SEG2:+$SEG2;}E2Lm=42"; EXT2="${EXT2:+$EXT2;}E2Lm=alt=7"; PRE2="E2Lm=jb_medio 60"; }
  L0=$(grep -a -c "" "$M/jb.log")
  JBN_LIVRE_MIN=11 JBN_SEG=16 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="$SEG2" JBN_EXTRAS="$EXT2" JBN_MANDAR="$MAN2" JBN_PRE="$PRE2" JBN_LUGARES="$LUG2" JBN_PERTOS="$PER2" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
  if [ $RC = 3 ] || [ $RC = 8 ] || tail -n +"$((L0+1))" "$M/jb.log" | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then
    log "2º Play SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído sobre ele"
    [ $GRAVOU = 1 ] && { log "a correção das velocidades naturais ficou SEM conferência: desfaço (não fica nada sem prova)"; bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False" && py "$COR" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; }
  else
    if [ $GRAVOU = 1 ]; then X=$(py "$COR" --piorou E1a E1c -- E2a E2c 2>&1); RC2=$?; log "antes × depois da correção: $(echo "$X" | tr '\n' '|' | cut -c1-400)"
      if [ $RC2 = 1 ]; then bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False" && { py "$COR" --desfazer 2>&1 | tail -1 | tee -a "$M/jb.log"; log "PIOROU: correção das velocidades naturais DESFEITA"; }; else log "não piorou: a correção das velocidades naturais FICA em Assets, sem commit"; fi; fi
    [ "$QUEDA" = 1 ] && log "AVISO do LOD com Medio = 60 m: $(py "$COR" --lod E2Lm 2>&1 | tail -1)"
  fi
fi
fechar
[ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_final.txt" E1a E1c E1Mo E1Lg E2a E2c E2Lm > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_final.txt — $(sed -n 2,3p "$M/deslize_plato_final.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
for g in andar correr; do [ -e "$M/jb_seq_E1c_$g.txt" ] && log "fotos $g: $(grep -a RESULTADO "$M/jb_seq_E1c_$g.txt" | cut -c1-160)"; done
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); chave do LOD no arquivo: $(grep -o 'public static bool AndandoSemprePose = [a-z]*' "$S/Mundo/LodPersonagens.cs"); correção das velocidades gravada: $([ -e "$W/antes/corrigir_pelo_plato_desfazer.json" ] && echo sim || echo não)"
