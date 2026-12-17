#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — CORRIDA com 10 platôs ou mais + JOGADOR andando devagar + o de longe.  UM Play.  O roteiro NÃO commita.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbj_tudo.sh
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_piso_jogador.py (Jogador.cs:771: andando, o piso do ritmo passa de 0,6 a 0,08;
# o correr mantém 0,6…2,2). Se o jogo não compilar no editor, desfaz e para.
# Por que a corrida dava 1–2 platôs: correndo a 5 m/s (ritmo 2,2) o mesmo vértice da sola fica a ≤ 15 mm do chão só ~0,02–0,04 s DE JOGO; o medidor
# jogava fora apoio com menos de 0,04 s e platô com menos de 0,03 s (limites do andar; a câmera lenta dá mais amostras, não mais tempo de jogo):
# 64 toques da Lívia viraram 3 apoios. Agora, só para o clipe "correr" (opção plc): apoio ≥ 0,015 s e platô ≥ 0,012 s, com os MESMOS ≤ 8 mm,
# |vy| < 0,05 m/s e 3 amostras; câmera lenta 0,1× (≈ 4,5 ms de jogo por quadro) e 3 corredores lado a lado (jbh_correr n=3).
# Play (≤ 6 min), medidor corrigido, auxiliares AssetImportWorker encerrados antes do play_on, 11 GB livres. Corrida PRIMEIRO:
#   Jc0 = 3 empinadores correndo 30 m retos, TravarCorrendo DESLIGADA pela chave (30 s reais a 0,1×)     Jc = o mesmo com ela LIGADA (como o jogo está)
#   Ja / Jb / Jd = RÉGUA DO JOGADOR depois do piso novo: andando com a direção × 0,35 (~0,8 m/s), × 0,65 (~1,5 m/s) e inteira (12 s, 14 s, 14 s)
#   JLg = um Morador da cidade a 50 m no quadro (20 s) — se o teto de 6 min chegar antes, esta é a janela que fica de fora (o log diz)
# Depois, com o editor FECHADO, a DECISÃO vai escrita no log:
#   - TravarCorrendo: "desligar" se sem ela o correr der ≤ 0,10 m/s com 10 platôs ou mais, corrida confirmada (> 3 m/s) e Biomecanica 0 fora;
#     senão os números dos dois estados e quem correu com o pé÷corpo (o roteiro não mexe no arquivo);
#   - JOGADOR devagar: ANTES = 0,640 m/s (23 platôs, jbi 04:41). FICA se agora der ≤ 0,10 m/s a ~0,8 m/s com 10 platôs ou mais e Biomecanica 0 fora;
#     DESFAZ se ficar pior que 0,640, se houver junta fora ou se a memória derrubar o Play; entre os dois, fica e o log diz o número;
#   - longe: o número e os platôs.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbj] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
COR="$W/jbn/corrigir_pelo_plato.py"; APL="$W/jbn/const/aplicar_piso_jogador.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbj: corrida com 3 corredores, jogador devagar, longe; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
APLIQUEI=0
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "o piso novo do andar do jogador já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "piso do andar do jogador: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou (outro agente mexeu na linha?) — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço o piso do jogador: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=andar jogv=0.35 segue=6 plc socorre ts=0.1" jb_chave:1 jb_tp:onde jbh_correr:"5 30 Empinador ts=0.1 seg=30 tag=t n=3" jbg_chave:"TravarCorrendo=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor"
rm -f "$M"/jbn_J[abdLc]*.csv "$M"/jbn_J[abdLc]*.fim "$M"/jbh_correr_J*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="Jc0=30;Jc=30;Ja=12;Jb=14;Jd=14;JLg=20" \
JBN_EXTRAS="Jc0=ts=0.1 segue=6 plc socorre;Jc=ts=0.1 segue=6 plc socorre;Ja=jog=andar jogv=0.35;Jb=jog=andar jogv=0.65;Jd=jog=andar" \
JBN_PRE="Jc0=jbg_chave TravarCorrendo=0;Jc=jbg_chave TravarCorrendo=1" \
JBN_MANDAR="Jc0=5 30 Empinador ts=0.1 seg=30 tag=Jc0 n=3;Jc=5 30 Empinador ts=0.1 seg=30 tag=Jc n=3" JBN_LUGARES="Jc0|752 1.2 38|Empinador
Jc|-|Empinador
Ja|-|Empinador
Jb|-|Empinador
Jd|-|Empinador
JLg|-|Morador da cidade" JBN_PERTOS="Jc0=Empinador;Jc=Empinador;JLg=longe:Morador da cidade" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbj.txt" Jc0 Jc Ja Jb Jd JLg > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbj.txt — $(sed -n 2,3p "$M/deslize_plato_jbj.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
linha() { py "$COR" --perto-ruim $1 2>&1 | grep "^$2:" | cut -c1-160; }
fora_de() { py "$W/jbq_resumo.py" "$M" "$M/jbj_tmp_$1.txt" "$@" > /dev/null 2>&1 && sed -n 3p "$M/jbj_tmp_$1.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'; }
# ---------------- CORRIDA: TravarCorrendo ligada (Jc) × DESLIGADA (Jc0)
C0=$(linha Jc0 npc_correr); C1=$(linha Jc npc_correr); F0=$(fora_de Jc0); F0=${F0:-?}; F1=$(fora_de Jc); F1=${F1:-?}
for t in Jc0 Jc; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(tr '\n' '|' < "$M/jbh_correr_$t.txt" | cut -c1-420)" || log "corrida $t: SEM RELATÓRIO do jbh_correr (ninguém partiu)"; done
log "CORRER sem a trava: ${C0:-sem linha} | Biomecanica fora $F0 || com a trava: ${C1:-sem linha} | Biomecanica fora $F1"
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — o jogo em Play não tinha a chave (as duas janelas mediram o mesmo estado)"
elif ! grep -a -q "^CORRERAM [1-9]" "$M/jbh_correr_Jc0.txt" 2>/dev/null; then log "DECISÃO TravarCorrendo: SEM VEREDITO — sem a trava ninguém correu de verdade (> 3 m/s por 2 s de jogo)"
elif [ -z "$C0" ] || echo "$C0" | grep -q "não decide"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — menos de 10 platôs sem a trava, mesmo com o platô da corrida (0,012 s de jogo) e 3 corredores"
elif ! echo "$C0" | grep -q "ACIMA DE 0,10" && [ "$F0" = 0 ]; then log "DECISÃO TravarCorrendo: desligar TravarCorrendo — sem a trava o correr dá ≤ 0,10 m/s com Biomecanica 0 fora (o roteiro NÃO mexeu no arquivo)"
else log "DECISÃO TravarCorrendo: NÃO desligar — os números estão na linha acima. Quem correu sem a trava (pé÷corpo: + = clipe lento para o corpo, − = rápido):"
  grep -a " correr " "$M/jbj_tmp_Jc0.txt" 2>/dev/null | cut -c1-230 | head -6 | while IFS= read -r l; do log "   $l"; done; fi
# ---------------- JOGADOR: régua depois do piso novo (ANTES = 0,640 m/s em 23 platôs a 0,81 m/s, jbi 04:41)
JA=$(py "$W/jbi_jogador.py" Ja 2>&1 | cut -c1-240); JB=$(py "$W/jbi_jogador.py" Jb 2>&1 | cut -c1-240); JD=$(py "$W/jbi_jogador.py" Jd 2>&1 | cut -c1-240)
FJ=$(fora_de Ja Jb Jd); FJ=${FJ:-?}
log "RÉGUA devagar — $JA"; log "RÉGUA média — $JB"; log "RÉGUA inteira — $JD"
log "Biomecanica de Ja+Jb+Jd (jogador e NPCs que andavam): fora $FJ | $(py "$W/jbg_sola.py" Ja Ja JOGADOR 2>&1 | cut -c1-200)"
V=$(echo "$JA" | sed -n 's/.*corpo \([0-9.]*\) m\/s; ritmo \([0-9.]*\); deslize no platô \([0-9.]*\) m\/s (\([0-9]*\) platôs).*/\1 \2 \3 \4/p')
if [ -z "$V" ]; then log "DECISÃO JOGADOR: SEM VEREDITO — sem platôs do jogador devagar; o piso novo fica em Assets sem prova (sem commit)"
else read -r jv jr jd jn <<< "$V"
  case "$(awk -v v="$jv" -v d="$jd" -v n="$jn" -v f="$FJ" 'BEGIN{ if (f != "0") print "fora"; else if (d > 0.640) print "pior"; else if (v > 1.2) print "rapido"; else if (n < 10) print "poucos"; else if (d <= 0.10) print "ok"; else print "meio" }')" in
    fora) log "DECISÃO JOGADOR: Biomecanica com junta fora ($FJ) — DESFAÇO o piso novo"; desfazer_meu;;
    pior) log "DECISÃO JOGADOR: devagar ficou PIOR ($jd m/s contra 0,640) — DESFAÇO o piso novo"; desfazer_meu;;
    rapido) log "DECISÃO JOGADOR: SEM VEREDITO — o jogador não andou devagar ($jv m/s); o piso novo fica em Assets sem prova (sem commit)";;
    poucos) log "DECISÃO JOGADOR: SEM VEREDITO — só $jn platôs a $jv m/s (deslize $jd m/s); o piso novo fica em Assets sem prova (sem commit)";;
    ok) log "DECISÃO JOGADOR: o piso novo FICA — a $jv m/s (ritmo $jr) o pé desliza $jd m/s em $jn platôs (era 0,640), Biomecanica 0 fora. Conferir nas réguas média e inteira que não mudou (o piso só age abaixo de 1,56 m/s). Sem commit";;
    meio) log "DECISÃO JOGADOR: o piso novo FICA mas NÃO chega ao alvo — a $jv m/s (ritmo $jr) o pé desliza $jd m/s em $jn platôs (era 0,640; alvo 0,10). Sem commit";;
  esac; fi
# ---------------- LONGE
LG=$(linha JLg npc_andar); log "ANDAR a 40–60 m: ${LG:-NÃO MEDIDO (o teto de 6 min chegou antes desta janela)}"
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); piso do andar do jogador em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
