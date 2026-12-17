#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — o NPC com as CONSTANTES DO JOGADOR: UMA correção e UM Play.  O roteiro NÃO commita.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbi_tudo.sh
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_constantes_jogador.py (andar do NPC = 2,6 × escala; correr = 2,12 × escala;
# teto do ritmo 2,2 em Morador, NavegacaoNpc e PersonagemMovel; a escala e o piso 0,08 ficam). Se o jogo não compilar no editor, desfaz e para.
# Play (≤ 6 min), UMA variante (o estado corrigido), medidor corrigido, câmera do jogo virada para o alvo, auxiliares AssetImportWorker encerrados
# antes do play_on, 11 GB livres para entrar. TravarAndando fica como está no jogo (false) e não é medida.
#   Ia  = empinador mandado andar a 8 m; no mesmo lugar andam o Moço e o Senhor com o cachorro; RÉGUA: o JOGADOR andando a ~2,5 m/s (16 s; os últimos
#         6 s medidos também pelo medidor do agente da sola, p04_sola.cs -> medidas/sola_jbn_Ia_agora.csv)
#   Ib  = o mesmo, RÉGUA: o JOGADOR andando devagar (direção × 0,35 ≈ 0,9 m/s) (12 s)
#   ILg = um Morador da cidade a 50 m no quadro (10 s)
#   Ic0 = a mesma corrida de Ic com PesNoChaoNpc.TravarCorrendo DESLIGADA pela chave (32 s); Ic = com ela ligada, como o jogo está
#   Ic  = empinador mandado correr 40 m retos pelo jbh_correr.cs (ordem segurada; relatório com a velocidade real), câmera lenta 0,25× só na janela,
#         jogador acompanhando de lado a 6 m (32 s) + 8 fotos andando e 8 correndo com a câmera presa a 4 m do lado oposto ao jogador (jbh_fotos.cs)
# Depois, com o editor FECHADO, a DECISÃO vai escrita no log:
#   - guarda de memória derrubou o Play: "SEM MEDIDA POR MEMÓRIA", desfaz o que aplicou (nada fica em Assets sem prova) e sai;
#   - andar de perto PIOR que o da conferência anterior sem trava (G0a, se os csv existirem): desfaz;
#   - senão FICA em Assets, sem commit; ≤ 0,10 m/s = resolvido; acima disso lista QUAIS NPCs passaram, com o pé÷corpo de cada um
#     (+ = o clipe está lento para o corpo: natural alta demais para ele; − = rápido) e a régua do jogador ao lado.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbi] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
COR="$W/jbn/corrigir_pelo_plato.py"; APL="$W/jbn/const/aplicar_constantes_jogador.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_fotos.cs ue/rs/jb_correr.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbi: NPC com as constantes do jogador; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
APLIQUEI=0
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "as constantes do jogador já estão em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "constantes do jogador: ${R:0:300}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou (outro agente mexeu nas linhas?) — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço as constantes do jogador: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Moço~com~o~cachorro jog=andar jogv=0.35 ts=0.25" jb_chave:1 jb_tp:onde jbh_fotos:"t andar Empinador" jb_correr:"0.9 14 Empinador" jbh_correr:"5 40 Empinador ts=0.25 seg=30 tag=t" jbg_chave:"TravarCorrendo=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 7 scripts de medida compilam no editor"
rm -f "$M"/jbn_I[abLc]*.csv "$M"/jbn_I[abLc]*.fim "$M"/jb_seq_Ic_*.txt "$M"/jbh_correr_I*.txt "$M"/sola_jbn_I*.csv
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=16 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=Ic JBN_FOTOS_NOME=Empinador JBN_FOTOS_SCRIPT=jbh_fotos JBN_FOTOS_CORRER="5 40" JBN_MANDAR_SCRIPT=jbh_correr \
JBN_SOLA_EM=Ia JBN_CORRER=Empinador JBN_CORRER_EM=nenhum JBN_SEGS="Ia=16;Ib=12;ILg=10;Ic0=32;Ic=32" JBN_EXTRAS="Ia=jog=andar;Ib=jog=andar jogv=0.35;Ic0=ts=0.25 segue=6;Ic=ts=0.25 segue=6" \
JBN_PRE="Ic0=jbg_chave TravarCorrendo=0;Ic=jbg_chave TravarCorrendo=1" \
JBN_MANDAR="Ia=0.9 14 Empinador seg=16 tag=Ia;Ib=0.9 14 Empinador seg=12 tag=Ib;Ic0=5 40 Empinador ts=0.25 seg=32 tag=Ic0;Ic=5 40 Empinador ts=0.25 seg=32 tag=Ic" JBN_LUGARES="Ia|752 1.2 38|Empinador|Moço com o cachorro|Senhor com o cachorro
Ib|-|Empinador
ILg|-|Morador da cidade
Ic0|-|Empinador
Ic|-|Empinador" JBN_PERTOS="Ia=Empinador;Ib=Empinador;ILg=longe:Morador da cidade;Ic0=Empinador;Ic=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbi.txt" Ia Ib ILg Ic0 Ic > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbi.txt — $(sed -n 2,3p "$M/deslize_plato_jbi.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
linha() { py "$COR" --perto-ruim $1 2>&1 | grep "^$2:" | cut -c1-160; }
PERTO=$(linha "Ia Ib" npc_andar); LONGE=$(linha ILg npc_andar); CORR=$(linha Ic npc_correr)
log "ANDAR de perto (empinador, Moço, Senhor; pose nova ≥ 95 %): ${PERTO:-sem linha}"
log "ANDAR a 40–60 m: ${LONGE:-sem linha}"
log "CORRER: $([ -e "$M/jbh_correr_Ic.txt" ] && cut -c1-240 "$M/jbh_correr_Ic.txt" || echo 'SEM RELATÓRIO do jbh_correr (ninguém partiu)') | ${CORR:-sem linha de npc_correr}"
# ---------------- TravarCorrendo ligada (como está, Ic) × DESLIGADA (Ic0), pela chave, no mesmo Play
CORR0=$(linha Ic0 npc_correr); F0=$(py "$W/jbq_resumo.py" "$M" "$M/jbi_tmp_Ic0.txt" Ic0 > /dev/null 2>&1 && sed -n 3p "$M/jbi_tmp_Ic0.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); F0=${F0:-?}
log "CORRER com TravarCorrendo DESLIGADA: $([ -e "$M/jbh_correr_Ic0.txt" ] && cut -c1-240 "$M/jbh_correr_Ic0.txt" || echo 'SEM RELATÓRIO do jbh_correr') | ${CORR0:-sem linha de npc_correr} | Biomecanica fora $F0"
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — o jogo em Play não tinha a chave (as duas janelas mediram o mesmo estado)"
elif [ ! -e "$M/jbh_correr_Ic0.txt" ] || grep -a -q "NÃO CORREU" "$M/jbh_correr_Ic0.txt"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — sem a trava o NPC não correu de verdade"
elif [ -z "$CORR0" ] || echo "$CORR0" | grep -q "não decide"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — menos de 10 platôs sem a trava"
elif ! echo "$CORR0" | grep -q "ACIMA DE 0,10" && [ "$F0" = 0 ]; then log "DECISÃO TravarCorrendo: desligar TravarCorrendo — sem a trava o correr dá ≤ 0,10 m/s com Biomecanica 0 fora (o roteiro NÃO mexeu no arquivo)"
else log "DECISÃO TravarCorrendo: NÃO desligar — sem a trava: $CORR0 (Biomecanica fora $F0); com a trava: ${CORR:-sem linha}. Quem correu sem a trava (pé÷corpo: + = clipe lento para o corpo, − = rápido):"
  grep -a " correr " "$M/jbi_tmp_Ic0.txt" 2>/dev/null | cut -c1-230 | head -6 | while IFS= read -r l; do log "   $l"; done; fi
log "RÉGUA — $(py "$W/jbi_jogador.py" Ia 2>&1 | cut -c1-240)"
log "RÉGUA — $(py "$W/jbi_jogador.py" Ib 2>&1 | cut -c1-240) (devagar)"
log "Biomecanica de tudo: $(sed -n 3p "$M/deslize_plato_jbi.txt" 2>/dev/null | cut -c1-80) | sola pelo medidor do agente da sola: $([ -e "$M/sola_jbn_Ia_agora.csv" ] && echo "medidas/sola_jbn_Ia_agora.csv ($(grep -c '' "$M/sola_jbn_Ia_agora.csv") linhas; o juiz dele decide −1…+8 mm)" || echo 'NÃO gravado')"
if [ $APLIQUEI = 1 ] && ls "$M"/jbn_G0a_agora_apoios.csv > /dev/null 2>&1; then X=$(py "$COR" --piorou G0a -- Ia 2>&1); P=$?; log "contra a conferência anterior sem trava (G0a × Ia): $(echo "$X" | grep '^npc_andar' | cut -c1-200)"
  [ "$(echo "$X" | grep '^npc_andar' | grep -c PIOROU)" = 1 ] && { log "DECISÃO: o andar de perto PIOROU com as constantes do jogador"; desfazer_meu; }; fi
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then
  if echo "$PERTO$LONGE" | grep -q "ACIMA DE 0,10"; then log "DECISÃO: as constantes do jogador FICAM em Assets (sem commit), mas NÃO resolvem: ainda acima de 0,10 m/s. Quem passou (pé÷corpo: + = clipe lento para o corpo, − = rápido):"
    grep -a "ACIMA DE 0,10" "$M/deslize_plato_jbi.txt" | grep -a "andar_jogador\| correr " | cut -c1-230 | head -14 | while IFS= read -r l; do log "   $l"; done
  elif echo "$PERTO" | grep -q "não decide" || [ -z "$PERTO" ]; then log "DECISÃO: SEM VEREDITO (menos de 10 platôs de perto); as constantes do jogador ficam em Assets, sem commit, sem prova"
  else log "DECISÃO: as constantes do jogador FICAM — andar de perto e a 40–60 m ≤ 0,10 m/s (sem commit)"; fi
fi
for g in andar correr; do [ -e "$M/jb_seq_Ic_$g.txt" ] && log "fotos $g: $(grep -a RESULTADO "$M/jb_seq_Ic_$g.txt" | cut -c1-220)" || log "fotos $g: SEM SEQUÊNCIA"; done
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); constantes do jogador em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
