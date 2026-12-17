#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — QUADRIL DO MORADOR PELA RAIZ (chave desligada × ligada) + corrida com e sem a trava, com PROVA por fotos de marcador.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbm_tudo.sh          UM Play.  O roteiro NÃO commita.
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_quadril_raiz.py (PesNoChaoNpc.QuadrilSegueRaizNpc, padrão true: no plano X/Z o
# avatar visível do morador segue a RAIZ do motor, não o osso Hips animado dele). Se o jogo não compilar no editor, desfaz e para.
# Prova direta: ue/rs/jbm_pe.cs — passo de jogo fixo; vareta vermelha fincada onde o tornozelo toca; câmera do jogo parada de lado a 1,6 m, sem HUD;
# 8 fotos; por contato, a velocidade horizontal mínima do tornozelo ÷ velocidade do corpo; e qual é o vértice mais baixo do avatar (renderer, pesos).
# Nos moradores mede o esqueleto VISÍVEL (o que tem malha), não o motor do Personagem.
# (1) JOGADOR na direção inteira: o ritmo já usa a velocidade REAL (Jogador.cs:651 speed = deslocamento ÷ dt; :770–771 ritmo = speed ÷ natural) —
#     não há correção a medir por esse caminho.
# Janelas (Play ≤ 6 min, auxiliares AssetImportWorker encerrados antes do play_on, 11 GB livres), 1/60 s andando e para o JOGADOR correndo (o jogo move o jogador em passos fixos de 1/60 s: Jogo.cs:15 e :459–462), 1/240 s para o NPC correndo:
#   Q0a / Q1a = Moço com o cachorro, chave DESLIGADA / LIGADA      Q0b / Q1b = Senhor com o cachorro   (Morador 91 e moradores comuns não couberam nos 6 min)
#   M4 = JOGADOR correndo     M5 = empinador correndo com TravarCorrendo LIGADA     M6 = com ela DESLIGADA
# Arquivos: medidas/jbm_pe_<janela>.txt e production/qa/evidence/pedidos_2026-11-23/p04_npcs/jbm_<janela>_<n>.png (8 por janela).
# DECISÃO no log, com o editor FECHADO:
#   QuadrilSegueRaizNpc FICA (e o log manda commitar) se, LIGADA, o tornozelo no contato do Moço E do Senhor for ≤ 10 % da velocidade do corpo
#   (≈ 0,10 m/s a 1 m/s), com Biomecanica 0 fora nas janelas ligadas e a sola de quem anda sem piorar
#   (jbg_sola.py, por nome). Senão DESFAZ sozinho pela própria linha. Memória derrubou o Play: desfaz e não conclui.
#   TravarCorrendo: NPC sem a trava igual ao jogador ± 5 pontos (tornozelo no contato) -> o roteiro troca o padrão para false (cópia em antes/).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; PES="$D/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbm] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_quadril_raiz.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs ue/rs/jbm_pe.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbm: quadril do morador pela raiz, chave desligada × ligada, e corrida com e sem a trava; fotos com marcador; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
APLIQUEI=0
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "QuadrilSegueRaizNpc já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "quadril pela raiz: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou (o arquivo mudou nas minhas âncoras?) — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço o quadril pela raiz: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=correr" jb_chave:1 jb_tp:onde jbh_correr:"5 30 Empinador seg=22 tag=t" jbg_chave:"QuadrilSegueRaizNpc=1 TravarCorrendo=1" jbm_pe:"t correr 240 20 JOGADOR"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam no editor"
rm -f "$M"/jbn_Q[01][abc]_*.csv "$M"/jbn_Q[01][abc]_*.fim "$M"/jbn_M[456]_*.csv "$M"/jbn_M[456]_*.fim "$M"/jbh_correr_M*.txt "$M"/jbm_pe_Q*.txt "$M"/jbm_pe_M*.txt
L0=$(grep -a -c "" "$M/jb.log")
NA="Moço com o cachorro"; NB="Senhor com o cachorro"; NC="Morador da cidade 94"
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=10 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="Q0a=10;Q1a=10;Q0b=10;Q1b=10;M4=20;M5=22;M6=22" \
JBN_EXTRAS="M4=jog=correr" JBN_OLHAR="Q0a=$NA;Q1a=$NA;Q0b=$NB;Q1b=$NB" \
JBN_PRE="Q0a=jbg_chave QuadrilSegueRaizNpc=0;Q1a=jbg_chave QuadrilSegueRaizNpc=1;Q0b=jbg_chave QuadrilSegueRaizNpc=0;Q1b=jbg_chave QuadrilSegueRaizNpc=1;M5=jbg_chave QuadrilSegueRaizNpc=1 TravarCorrendo=1;M6=jbg_chave QuadrilSegueRaizNpc=1 TravarCorrendo=0" \
JBN_MANDAR="M5=5 30 Empinador seg=22 tag=M5;M6=5 30 Empinador seg=22 tag=M6" \
JBN_POS="Q0a=jbm_pe Q0a andar 60 9 $NA;Q1a=jbm_pe Q1a andar 60 9 $NA;Q0b=jbm_pe Q0b andar 60 9 $NB;Q1b=jbm_pe Q1b andar 60 9 $NB;M4=jbm_pe M4 correr 60 19 JOGADOR;M5=jbm_pe M5 correr 240 21 @ALVO@;M6=jbm_pe M6 correr 240 21 @ALVO@" \
JBN_LUGARES="Q0a|752 1.2 38|$NA
Q1a|-|$NA
Q0b|-|$NB
Q1b|-|$NB
M4|-|Empinador
M5|-|Empinador
M6|-|Empinador" JBN_PERTOS="Q0a=$NA;Q0b=$NB;M4=Empinador;M5=Empinador;M6=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
log "(1) JOGADOR na direção inteira: o ritmo já usa a velocidade REAL (Jogador.cs:651; :770–771) — nada a trocar no código por esse caminho"
razao() { sed -n 's/^RESULTADO: .*razão \([0-9]*\)$/\1/p' "$M/jbm_pe_$1.txt" 2>/dev/null; }
pe_fica() {   # maior distância do tornozelo ao marcador nas fotos em que o pé ainda está no chão (≤ 15 mm acima da altura do toque)
  awk '/^foto /{ d = $0; sub(/.*tornozelo a /, "", d); sub(/ mm do marcador.*/, "", d); h = $0; sub(/.*\(no plano\), /, "", h); sub(/ mm acima.*/, "", h); if (h + 0 <= 15) { n++; if (d + 0 > m) m = d + 0 } } END{ if (n == 0) print "sem foto com o pé no chão"; else printf "%d fotos com o pé no chão; tornozelo até %d mm do marcador", n, m }' "$M/jbm_pe_$1.txt" 2>/dev/null; }
for t in Q0a Q1a Q0b Q1b M4 M5 M6; do
  if [ -e "$M/jbm_pe_$t.txt" ]; then log "$t — $(grep -a -m1 '^alvo' "$M/jbm_pe_$t.txt" | cut -c1-200) | $(grep -a -m1 '^VÉRTICE' "$M/jbm_pe_$t.txt" | cut -c1-330)"; log "$t — $(grep -a -m1 '^CONTATO' "$M/jbm_pe_$t.txt" | cut -c1-260) | fotos: $(pe_fica $t)"
  else log "$t — SEM o relatório jbm_pe_$t.txt (janela não medida)"; fi; done
# ---------------- QuadrilSegueRaizNpc: desligada × ligada
A0=$(razao Q0a); A1=$(razao Q1a); B0=$(razao Q0b); B1=$(razao Q1b); C0=""; C1=""   # o morador comum não coube nos 6 min
log "QUADRIL PELA RAIZ, tornozelo no contato ÷ corpo, desligada × ligada: Moço ${A0:-?} % × ${A1:-?} %; Senhor ${B0:-?} % × ${B1:-?} %"
FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbm_tmp_bio.txt" Q1a Q1b > /dev/null 2>&1 && sed -n 3p "$M/jbm_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
SA=$(py "$W/jbg_sola.py" Q0a Q1a "$NA (Praça do Vento)" 2>&1); RSA=$?; SB=$(py "$W/jbg_sola.py" Q0b Q1b "$NB (Praça do Vento)" 2>&1); RSB=$?
log "ligada: Biomecanica fora $FORA | ${SA:0:200} | ${SB:0:200}"
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO QuadrilSegueRaizNpc: SEM VEREDITO — o jogo em Play não tinha a chave (as janelas mediram o mesmo estado)"; desfazer_meu
elif [ -z "$A1" ] || [ -z "$B1" ]; then log "DECISÃO QuadrilSegueRaizNpc: SEM VEREDITO — faltou o contato do Moço ou do Senhor com a chave ligada (ver as fotos jbm_Q1a/Q1b_*.png)"; desfazer_meu
elif [ "$A1" -le 10 ] && [ "$B1" -le 10 ] && { [ -z "$C0" ] || [ -z "$C1" ] || [ $((C1 - C0)) -le 5 ]; } && [ "$FORA" = 0 ] && [ $RSA != 1 ] && [ $RSB != 1 ]; then
  log "DECISÃO QuadrilSegueRaizNpc: FICA aplicada — ligada, o tornozelo no contato dá $A1 % (Moço) e $B1 % (Senhor) da velocidade do corpo (eram ${A0:-?} % e ${B0:-?} %), Biomecanica 0 fora, sola sem piorar. COMMITAR Avatar/PesNoChaoNpc.cs (conferir antes as fotos jbm_Q1a/Q1b_*.png)"
else log "DECISÃO QuadrilSegueRaizNpc: NÃO FICA (ligada: Moço $A1 %, Senhor $B1 %; Biomecanica fora $FORA; sola Moço saída $RSA, Senhor saída $RSB; 1 = piorou)"; desfazer_meu; [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ] && log "o patch já estava em Assets antes deste roteiro: NÃO desfiz"; fi
# ---------------- CORRIDA: jogador × NPC com a trava × sem a trava
RJ=$(razao M4); R1=$(razao M5); R0=$(razao M6)
log "CORRIDA, tornozelo no contato ÷ corpo: jogador ${RJ:-?} %; NPC com a trava ${R1:-?} %; NPC sem a trava ${R0:-?} % | $([ -e "$M/jbh_correr_M5.txt" ] && head -1 "$M/jbh_correr_M5.txt") / $([ -e "$M/jbh_correr_M6.txt" ] && head -1 "$M/jbh_correr_M6.txt")"
if novo | grep -a -q "SEM A CHAVE TravarCorrendo"; then log "DECISÃO TravarCorrendo: SEM VEREDITO — o jogo em Play não tinha a chave"
elif [ -z "$RJ" ] || [ -z "$R0" ]; then log "DECISÃO TravarCorrendo: SEM VEREDITO — faltou a razão do jogador ou do NPC sem a trava (ver as fotos jbm_M4/M5/M6_*.png)"
elif ! grep -a -q "^CORRERAM [1-9]" "$M/jbh_correr_M6.txt" 2>/dev/null; then log "DECISÃO TravarCorrendo: SEM VEREDITO — sem a trava o NPC não correu de verdade"
elif [ $((R0 - RJ)) -le 5 ] && [ $((RJ - R0)) -le 5 ]; then
  if [ "$(grep -c "public static bool TravarCorrendo = true;" "$PES")" = 1 ]; then cp "$PES" "$W/antes/PesNoChaoNpc_2026-11-26_antes_travar_correndo_false.cs"; sed -i 's/public static bool TravarCorrendo = true;/public static bool TravarCorrendo = false;/' "$PES"
    log "DECISÃO TravarCorrendo: DESLIGADA no arquivo (cópia em antes/) — sem a trava o NPC ($R0 %) fica igual ao jogador ($RJ %) ± 5 pontos. Sem commit e SEM compilar depois da troca: conferir 0 error CS antes de commitar"
  else log "DECISÃO TravarCorrendo: desligar — NPC sem a trava $R0 % × jogador $RJ %; NÃO troquei o arquivo (a linha do padrão não está como eu esperava)"; fi
else log "DECISÃO TravarCorrendo: NÃO desligar — sem a trava o NPC dá $R0 % contra $RJ % do jogador (com a trava ${R1:-?} %)"; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); QuadrilSegueRaizNpc em Assets: $(py "$APL" --conferir 2>&1 | tail -1); TravarCorrendo: $(grep -o 'public static bool TravarCorrendo = [a-z]*' "$PES"); nada foi commitado"
