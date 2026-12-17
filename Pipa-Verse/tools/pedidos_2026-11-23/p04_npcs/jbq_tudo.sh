#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — COMANDO ÚNICO da MEDIDA do deslize por ponto fixo da sola (não altera Assets; o pacote já está no jogo, commit e34ae7705):
#   bash tools/pedidos_2026-11-23/p04_npcs/jbq_tudo.sh
# Faz: compila a seco os medidores -> pega a trava (ocupada: SAI) -> confere Temp/UnityLockfile e memória -> abre o editor; se abrir com erro fecha e PARA
# -> UM Play, só o estado do jogo (limitador ligado): Vila (onde o jogador nasce): perto de um "Morador da cidade" e perto da pelada; Campão: perto de um
# empinador — que o roteiro PÕE para correr (jb_correr.cs) antes da medida e antes das fotos — com 8 fotos de câmera parada andando e correndo, do Moço e do Senhor; o jogador fica a 8 m do NPC -> fecha, devolve o
# QualitySettings, solta a trava -> gera medidas/deslize_sola_npcs.txt (deslize por apoio, sola×chão e Biomecanica por NPC).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbq] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jb_fotos.cs ue/rs/jb_correr.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco (medidas/jb_seco_rs.txt) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (medida do deslize pela sola; 1 Play; não altera Assets)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  log "EDITOR ABRIU COM ERRO (lockfile/sem resposta): $(grep -a -i -m2 'UnityLockfile\|another Unity instance\|Multiple Unity instances\|Error!' "$ELOG" | tr '\n' ' ' | cut -c1-240) — fecho e PARO"
  bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "o jogo está com error CS (${ERR:0:300}) — não é desta medida; fecho e PARO"; bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim" jb_chave:1 jb_tp:onde jb_fotos:"t andar" jb_correr:"5 25 Empinador"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto"; bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar; exit 12; }
log "editor sem error CS; 5 scripts de medida compilam"
rm -f "$M"/jbn_Q*_agora.csv "$M"/jbn_Q*_agora.fim "$M"/jbn_Q*_agora_apoios.csv "$M"/sola_jbn_Q*_agora.csv
JBN_SEG=18 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=QCe JBN_FOTOS_NOME=Empinador JBN_CORRER=Empinador JBN_CORRER_EM=QCe JBN_LUGARES="QVm|-|Morador da cidade
QVp|-|Malandro da praça|Pedestre apressado|Adolescente do campinho|Jovem descolado|Moradora alegre|Passeante da praça
QCe|752 1.2 38|Empinador
QCm|-|Moço com o cachorro
QCs|-|Senhor com o cachorro" JBN_PERTOS="QVm=Morador da cidade;QVp=Adolescente do campinho;QCe=Empinador;QCm=Moço com o cachorro;QCs=Senhor com o cachorro" bash "$W/jbn_play.sh" > /dev/null 2>&1
bash "$W/jb_play.sh" fechar > /dev/null 2>&1
[ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jbq_resumo.py" "$M" "$M/deslize_sola_npcs.txt" QVm QVp QCe QCm QCs > /dev/null 2>&1 && log "resumo: medidas/deslize_sola_npcs.txt — $(sed -n 2,3p "$M/deslize_sola_npcs.txt" | tr '\n' ' ' | cut -c1-300)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8)"
