#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — QuadrilSegueRaizNpc desligada × ligada em mais TRÊS moradores com modelo-motor (Morador da cidade 91, 94 e 96).
#   bash tools/pedidos_2026-11-23/p04_npcs/jbm2_tudo.sh          UM Play curto, logo depois do jbm.  O roteiro NÃO commita.
# Mesma prova do jbm (ue/rs/jbm_pe.cs: vareta fincada no toque, 8 fotos de lado sem HUD, tornozelo no contato do esqueleto VISÍVEL), passo de 1/60 s.
# Lê primeiro o que o jbm decidiu: se a chave não está em Assets (o jbm desfez ou não rodou), este roteiro a aplica para medir e a DESFAZ no fim se
# ela não passar nestes moradores; se o jbm a deixou aplicada, só mede (não desfaz o que não aplicou) e o log diz se estes três confirmam.
# NÃO há segunda correção automática ("PeApoioComoJogadorNpc"): ela não foi escrita (ver o commit) — o log só diz se ela seria necessária.
# Memória: 20 GB livres antes de abrir o editor; VBCSCompiler, ILPP e AssetImportWorker encerrados depois de compilar; 10 GB antes do play_on; uma tentativa.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; PES="$D/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbm2] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_quadril_raiz.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs ue/rs/jbm_pe.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR2_NPCS — $(date '+%d/%m %H:%M') (jbm2: quadril pela raiz em mais três moradores, chave desligada × ligada; fotos com marcador; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
py - <<'PY'
p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"
try:
    raw = open(p, "rb").read(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    open(p, "wb").write(nl.join(l for l in raw.split(nl) if not l.lstrip(b"\xef\xbb\xbf").startswith(b"ANDAR2_NPCS")))
except OSError: pass
PY
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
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
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
JBM1=$(grep -a "\[jbm\] DECISÃO QuadrilSegueRaizNpc" "$M/jb.log" | tail -1 | cut -c1-200); log "o jbm tinha decidido: ${JBM1:-nada (o jbm não chegou à decisão)}"
rm -f "$M"/jbn_Q[01][abc]_*.csv "$M"/jbn_Q[01][abc]_*.fim "$M"/jbm_pe_R*.txt
L0=$(grep -a -c "" "$M/jb.log")
NA="Morador da cidade 91"; NB="Morador da cidade 94"; NC="Morador da cidade 96"
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=10 JBN_SEG=10 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="Q0a=10;Q1a=10;Q0b=10;Q1b=10;Q0c=10;Q1c=10" \
JBN_OLHAR="Q0a=$NA;Q1a=$NA;Q0b=$NB;Q1b=$NB;Q0c=$NC;Q1c=$NC" \
JBN_PRE="Q0a=jbg_chave QuadrilSegueRaizNpc=0;Q1a=jbg_chave QuadrilSegueRaizNpc=1;Q0b=jbg_chave QuadrilSegueRaizNpc=0;Q1b=jbg_chave QuadrilSegueRaizNpc=1;Q0c=jbg_chave QuadrilSegueRaizNpc=0;Q1c=jbg_chave QuadrilSegueRaizNpc=1" \
JBN_POS="Q0a=jbm_pe R0a andar 60 9 $NA;Q1a=jbm_pe R1a andar 60 9 $NA;Q0b=jbm_pe R0b andar 60 9 $NB;Q1b=jbm_pe R1b andar 60 9 $NB;Q0c=jbm_pe R0c andar 60 9 $NC;Q1c=jbm_pe R1c andar 60 9 $NC" \
JBN_LUGARES="Q0a|-|$NA
Q1a|-|$NA
Q0b|-|$NB
Q1b|-|$NB
Q0c|-|$NC
Q1c|-|$NC" JBN_PERTOS="Q0a=$NA;Q0b=$NB;Q0c=$NC" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
log "(1) JOGADOR na direção inteira: o ritmo já usa a velocidade REAL (Jogador.cs:651; :770–771) — nada a trocar no código por esse caminho"
razao() { sed -n 's/^RESULTADO: .*razão \([0-9]*\)$/\1/p' "$M/jbm_pe_$1.txt" 2>/dev/null; }
pe_fica() {   # maior distância do tornozelo ao marcador nas fotos em que o pé ainda está no chão (≤ 15 mm acima da altura do toque)
  awk '/^foto /{ d = $0; sub(/.*tornozelo a /, "", d); sub(/ mm do marcador.*/, "", d); h = $0; sub(/.*\(no plano\), /, "", h); sub(/ mm acima.*/, "", h); if (h + 0 <= 15) { n++; if (d + 0 > m) m = d + 0 } } END{ if (n == 0) print "sem foto com o pé no chão"; else printf "%d fotos com o pé no chão; tornozelo até %d mm do marcador", n, m }' "$M/jbm_pe_$1.txt" 2>/dev/null; }
for t in R0a R1a R0b R1b R0c R1c; do
  if [ -e "$M/jbm_pe_$t.txt" ]; then log "$t — $(grep -a -m1 '^alvo' "$M/jbm_pe_$t.txt" | cut -c1-200) | $(grep -a -m1 '^VÉRTICE' "$M/jbm_pe_$t.txt" | cut -c1-330)"; log "$t — $(grep -a -m1 '^CONTATO' "$M/jbm_pe_$t.txt" | cut -c1-260) | fotos: $(pe_fica $t)"
  else log "$t — SEM o relatório jbm_pe_$t.txt (janela não medida)"; fi; done
A0=$(razao R0a); A1=$(razao R1a); B0=$(razao R0b); B1=$(razao R1b); C0=$(razao R0c); C1=$(razao R1c)
log "QUADRIL PELA RAIZ, tornozelo no contato ÷ corpo, desligada × ligada: $NA ${A0:-?} % × ${A1:-?} %; $NB ${B0:-?} % × ${B1:-?} %; $NC ${C0:-?} % × ${C1:-?} %"
FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbm2_tmp_bio.txt" Q1a Q1b Q1c > /dev/null 2>&1 && sed -n 3p "$M/jbm2_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
SA=$(py "$W/jbg_sola.py" Q0a Q1a "$NA" 2>&1); RSA=$?; SB=$(py "$W/jbg_sola.py" Q0b Q1b "$NB" 2>&1); RSB=$?; SC=$(py "$W/jbg_sola.py" Q0c Q1c "$NC" 2>&1); RSC=$?
log "ligada: Biomecanica fora $FORA | ${SA:0:160} | ${SB:0:160} | ${SC:0:160}"
medidos=0; passam=0; for r in "$A1" "$B1" "$C1"; do [ -n "$r" ] && { medidos=$((medidos+1)); [ "$r" -le 10 ] && passam=$((passam+1)); }; done
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO (jbm2): SEM VEREDITO — o jogo em Play não tinha a chave"; desfazer_meu
elif [ $medidos = 0 ]; then log "DECISÃO (jbm2): SEM VEREDITO — nenhum dos três moradores teve contato medido com a chave ligada (ver as fotos jbm_R1?_*.png)"; desfazer_meu
elif [ $passam = $medidos ] && [ "$FORA" = 0 ] && [ $RSA != 1 ] && [ $RSB != 1 ] && [ $RSC != 1 ]; then log "DECISÃO (jbm2): QuadrilSegueRaizNpc PASSA nestes moradores ($passam de $medidos com o tornozelo no contato ≤ 10 % do corpo), Biomecanica 0 fora, sola sem piorar. $([ $APLIQUEI = 1 ] && echo 'FICA aplicada (por este roteiro): COMMITAR Avatar/PesNoChaoNpc.cs depois de ver as fotos' || echo 'Confirma o que o jbm deixou aplicado')"
else log "DECISÃO (jbm2): QuadrilSegueRaizNpc NÃO passa nestes moradores ($passam de $medidos ≤ 10 %; Biomecanica fora $FORA; sola saídas $RSA/$RSB/$RSC, 1 = piorou). A segunda correção (pé de apoio como o do jogador) seria necessária — ela NÃO está escrita"; desfazer_meu; [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ] && log "a chave já estava em Assets antes deste roteiro (deixada pelo jbm): NÃO desfiz — decidir com os dois resultados"; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); QuadrilSegueRaizNpc em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
