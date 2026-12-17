#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — CENSO LONGO do pé de apoio: SEGUE quem anda, lugar por lugar.  UM Play.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbs_tudo.sh          NÃO muda código do jogo, não grava em Assets, não commita.
# ue/rs/jbs_censo_longo.cs, passo de 1/60 s: em cada lugar lista quem anda a mais de 0,3 m/s (clipe real de andar) a até 80 m, e para cada um, do
# mais perto ao mais longe: teleporta o jogador para 8 m dele, mede pelo TORNOZELO NO CONTATO (esqueleto visível) até 3 contatos ou 9 s, e passa ao
# próximo; até 8 por lugar ou o tempo da janela. Régua: razão (menor velocidade horizontal do tornozelo no contato ÷ velocidade do corpo) ≤ 10 %.
# Lugares (45 s cada): L1 = Vila (tp -8 6.5 -20: sola_apoio_play12.sh:40)   L2 = Campão e Praça do Vento (752 1.2 38; a praça fica a ~25 m)
#                      L3 = praça das lojas (4 0.2 56.5, onde o jogador nasce)
#   W1…W3 = 8 fotos de lado sem HUD com a vareta (jbm_pe.cs) dos 3 piores acima de 10 %, se houver e se o teto de 6 min deixar.
# Memória: 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on; uma tentativa.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbs] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbm_pe.cs ue/rs/jbs_censo_longo.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR6_CENSO_LONGO — $(date '+%d/%m %H:%M') (jbs: censo do pé de apoio seguindo quem anda, Vila / Campão / lojas, a 1/60 s; 1 Play, sem mudar o jogo)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbr_fila.py" ANDAR6_CENSO_LONGO > /dev/null 2>&1
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
sair() { fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho e PARO"; sair 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — não é deste roteiro (ele não grava em Assets); fecho e PARO"; sair 9; }
okm=1; for n in jb_npcs:"t 5 1 lim" jb_chave:1 jb_tp:onde jbm_pe:"t andar 60 9 Morador da cidade" jbs_censo_longo:"t 44 max=8 cada=9"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; sair 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor; .cs de outros agentes pendentes em Assets: $(cd "D:/Pipa Verse/Pipa-Verse" && git status --short -- PipaVerse-Unity63/Assets/PipaVerse/Scripts | grep -c '\.cs$')"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_L[123]_*.csv "$M"/jbn_L[123]_*.fim "$M"/jbn_W[123]_*.csv "$M"/jbn_W[123]_*.fim "$M"/jbs_censo_L*.txt "$M"/jbp_piores.txt "$M"/jbm_pe_W*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_TETO=345 JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=45 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="L1=45;L2=45;L3=45;W1=10;W2=10;W3=10" \
JBN_POS="L1=jbs_censo_longo L1 44 max=8 cada=9;L2=jbs_censo_longo L2 44 max=8 cada=9;L3=jbs_censo_longo L3 44 max=8 cada=9;W1=jbm_pe W1 andar 60 9 @PIOR1@;W2=jbm_pe W2 andar 60 9 @PIOR2@;W3=jbm_pe W3 andar 60 9 @PIOR3@" \
JBN_LUGARES="L1|-8 6.5 -20|Morador da cidade
L2|752 1.2 38|Empinador
L3|4 0.2 56.5|Morador da cidade
W1|-|@PIOR1@
W2|-|@PIOR2@
W3|-|@PIOR3@" JBN_PERTOS="W1=@PIOR1@;W2=@PIOR2@;W3=@PIOR3@" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
if [ $RC = 3 ] || [ $RC = 8 ] || tail -n +"$((L0+1))" "$M/jb.log" | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído; nada foi alterado"; exit 3; fi
for t in L1:Vila L2:Campão/Praça L3:lojas; do k=${t%%:*}; f="$M/jbs_censo_$k.txt"
  if [ ! -e "$f" ]; then log "CENSO LONGO ${t#*:}: NÃO MEDIDO (sem o arquivo; o teto de 6 min pode ter chegado antes)"; continue; fi
  log "${t#*:} — $(head -1 "$f" | cut -c1-160); $(tail -1 "$f" | cut -c1-120)"
  awk -F';' 'NR > 2 && NF >= 7 {printf "   %s — clipe %s; %s contatos; razão %s %%; corpo %s m/s; ritmo %s%s\n", $1, $2, $3, $4, $5, $6, ($4 + 0 > 10 && $3 + 0 >= 3 ? "   <- ACIMA DE 10 %" : ($3 + 0 == 0 ? "   (sem contato medido)" : ""))}' "$f" | head -10 | while IFS= read -r l; do log "$l"; done
done
log "CENSO LONGO, total: $(cat "$M"/jbs_censo_L[123].txt 2>/dev/null | awk -F';' 'NF >= 7 && $3 ~ /^[0-9]+$/ {n++; if ($3 + 0 >= 3) m++; if ($3 + 0 >= 3 && $4 + 0 > 10) a++} END{printf "%d NPCs seguidos; %d com 3 contatos ou mais; %d acima de 10 %%", n, m, a}')"
if [ -s "$M/jbp_piores.txt" ]; then for k in 1 2 3; do [ -e "$M/jbm_pe_W$k.txt" ] && log "fotos do pior $k (jbm_W${k}_*.png): $(grep -a -m1 '^alvo' "$M/jbm_pe_W$k.txt" | cut -c1-160) | $(grep -a -m1 '^CONTATO' "$M/jbm_pe_W$k.txt" | cut -c1-200)" || log "pior $k sem fotos: $(sed -n "${k}p" "$M/jbp_piores.txt" | cut -c1-60) (o teto de 6 min chegou antes, ou não há)"; done
else log "nenhum NPC acima de 10 % com 3 contatos: não há pior para fotografar"; fi
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); nada foi gravado em Assets nem commitado por este roteiro"
