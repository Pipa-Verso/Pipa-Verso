#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — COMANDO ÚNICO da CALIBRAÇÃO do deslize pela sola com o JOGADOR + TORNOZELO_JOGADOR (não altera Assets):
#   bash tools/pedidos_2026-11-23/p04_npcs/jbc_tudo.sh
# Faz: compila a seco os medidores -> pega a trava (ocupada: SAI) -> confere Temp/UnityLockfile e memória -> abre o editor; se abrir com erro fecha e PARA
# -> UM Play, só o estado do jogo, no Campão:
#   QJa/QJc = o JOGADOR andando (andar_jogador, aprovado pelo dono) e correndo em linha reta, medido pelo MESMO medidor dos NPCs (ponto fixo da sola,
#             trecho central do apoio) — é a régua: o alvo dos NPCs é "igual ao jogador ± 0,05 m/s" e ≤ 0,10 m/s;
#   QCe = empinador que o roteiro PÕE para correr e andar (medida + 8 fotos de câmera parada de cada, do NPC que foi mandado ir); QCm = Moço com o cachorro;
#   terreno = o jogador andando e correndo em RAMPA e ESCADA (jb_terreno.cs) para a Biomecanica e o tornozelo.
# -> fecha, devolve o QualitySettings, solta a trava -> medidas/deslize_sola_calibrado.txt e medidas/tornozelo_jogador_terreno.txt.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbc] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
SCRIPTS="jb_npcs jb_chave jb_tp jb_fotos jb_correr jb_terreno"
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_seco_rs.py" $(for f in $SCRIPTS; do echo "ue/rs/$f.cs"; done) > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco (medidas/jb_seco_rs.txt) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (calibração do deslize com o jogador + tornozelo em rampa/escada; 1 Play; não altera Assets)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then
  log "EDITOR ABRIU COM ERRO (lockfile/sem resposta): $(grep -a -i -m2 'UnityLockfile\|another Unity instance\|Multiple Unity instances\|Error!' "$ELOG" | tr '\n' ' ' | cut -c1-240) — fecho e PARO"
  fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "o jogo está com error CS (${ERR:0:300}) — não é desta medida; fecho e PARO"; fechar; [ -z "$(unity)" ] && soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim jog=andar" jb_chave:1 jb_tp:onde jb_fotos:"t andar" jb_correr:"5 25 Empinador" jb_terreno:t; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto"; fechar; [ -z "$(unity)" ] && soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam"
rm -f "$M"/jbn_Q*_agora.csv "$M"/jbn_Q*_antes.csv "$M"/jbn_Q*.fim "$M"/jbn_Q*_apoios.csv "$M"/jb_seq_Q*.txt "$M"/jb_terreno.csv "$M"/jb_terreno.fim
JBN_SEG=14 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=QCe JBN_FOTOS_NOME=Empinador JBN_CORRER=Empinador JBN_CORRER_EM=QCe JBN_TERRENO=terreno JBN_EXTRAS="QJa=jog=andar;QJc=jog=correr" JBN_LUGARES="QJa|752 1.2 38|Jogador
QJc|-|Jogador
QCe|-|Empinador
QCm|-|Moço com o cachorro" JBN_PERTOS="QCe=Empinador;QCm=Moço com o cachorro" bash "$W/jbn_play.sh" > /dev/null 2>&1
fechar
[ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jbq_resumo.py" "$M" "$M/deslize_sola_calibrado.txt" QJa QJc QCe QCm > /dev/null 2>&1 && log "resumo: medidas/deslize_sola_calibrado.txt — $(grep -a '^JOGADOR' "$M/deslize_sola_calibrado.txt" | cut -c1-260 | tr '\n' ' ')" || log "o resumo do deslize falhou (rodar jbq_resumo.py à mão)"
[ -e "$M/jb_terreno.csv" ] && { PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_analisar.py" "$M/jb_terreno.csv" "$M/tornozelo_jogador_terreno.txt" > /dev/null 2>&1 && log "terreno: medidas/tornozelo_jogador_terreno.txt — $(sed -n 3p "$M/tornozelo_jogador_terreno.txt" | cut -c1-160); tornozelo (classe: −20…+35 = jogo −35…+20): $(grep -a -o '[A-Za-z]*_tornozelo [-+0-9.]*…[-+0-9.]*' "$M/tornozelo_jogador_terreno.txt" | sort -u | head -8 | tr '\n' ' ' | cut -c1-300)"; } || log "terreno SEM csv (ver medidas/jb_terreno.fim)"
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8)"
