#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — CENSO DO PÉ DE APOIO SÓ DA VILA (onde estão os moradores e empinadores).  UM Play curto.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbp_vila_tudo.sh          NÃO muda código do jogo, não grava em Assets, não commita.
# Vila = "tp -8 6.5 -20": a mesma posição dos roteiros da sola (sola_apoio_play12.sh:40 e sola_apoio_play11.sh:38). Eles não fixam o olhar; aqui a
# câmera do jogo é virada para o morador mais perto ("Morador da cidade").
# Mesmo censo do jbp (ue/rs/jbp_censo.cs, passo de 1/60 s): todos os que andam a até 60 m do jogador, pelo esqueleto visível; razão = menor
# velocidade horizontal do tornozelo no contato ÷ velocidade do corpo (régua ≤ 10 %); natural medida = tornozelo relativo ao quadril ÷ ritmo ÷ escala.
#   V1 = Vila, 25 s, jogador andando devagar (referência na mesma tabela)
#   W1…W3 = 8 fotos de lado sem HUD com a vareta (ue/rs/jbm_pe.cs) de cada um dos 3 piores acima de 10 % (se houver)
# Memória: 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on; uma tentativa.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbpv] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbm_pe.cs ue/rs/jbp_censo.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR4_NPCS_VILA — $(date '+%d/%m %H:%M') (censo do pé de apoio na Vila a 1/60 s + fotos dos 3 piores; 1 Play, sem mudar o jogo)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py - <<'PY' > /dev/null 2>&1
p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"
try:
    raw = open(p, "rb").read(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    open(p, "wb").write(nl.join(l for l in raw.split(nl) if not l.lstrip(b"\xef\xbb\xbf").startswith(b"ANDAR4_NPCS_VILA")))
except OSError: pass
PY
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
sair() { fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho e PARO"; sair 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — não é deste roteiro (ele não grava em Assets); fecho e PARO"; sair 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Morador~da~cidade jog=andar jogv=0.35" jb_chave:1 jb_tp:onde jbm_pe:"t andar 60 9 Morador da cidade" jbp_censo:"t 24"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; sair 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor; alterações de outros agentes pendentes em Assets: $(cd "D:/Pipa Verse/Pipa-Verse" && git status --short -- PipaVerse-Unity63/Assets/PipaVerse/Scripts | grep -c '\.cs$') arquivo(s) .cs"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_V1_*.csv "$M"/jbn_V1_*.fim "$M"/jbn_W[123]_*.csv "$M"/jbn_W[123]_*.fim "$M"/jbp_censo_V1.txt "$M"/jbp_piores.txt "$M"/jbm_pe_W*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=25 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="V1=25;W1=10;W2=10;W3=10" JBN_EXTRAS="V1=jog=andar jogv=0.35" JBN_OLHAR="V1=Morador da cidade" \
JBN_POS="V1=jbp_censo V1 24;W1=jbm_pe W1 andar 60 9 @PIOR1@;W2=jbm_pe W2 andar 60 9 @PIOR2@;W3=jbm_pe W3 andar 60 9 @PIOR3@" \
JBN_LUGARES="V1|-8 6.5 -20|Morador da cidade
W1|-|@PIOR1@
W2|-|@PIOR2@
W3|-|@PIOR3@" JBN_PERTOS="W1=@PIOR1@;W2=@PIOR2@;W3=@PIOR3@" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
if [ $RC = 3 ] || [ $RC = 8 ] || tail -n +"$((L0+1))" "$M/jb.log" | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído; nada foi alterado"; exit 3; fi
f="$M/jbp_censo_V1.txt"
if [ ! -e "$f" ]; then log "CENSO da Vila: NÃO MEDIDO (sem o arquivo jbp_censo_V1.txt)"; else
  log "$(head -1 "$f" | cut -c1-200) | onde o jogador ficou: $(tail -n +"$((L0+1))" "$M/jb.log" | grep -a -o 'local V1, 15 s depois: .*' | head -1 | cut -c1-80) | JOGADOR: $(grep -a '^JOGADOR;' "$f" | awk -F';' '{printf "%s contatos, razão %s %%, %s m/s, ritmo %s, natural medida %s", $3, $4, $5, $6, $10}')"
  awk -F';' 'NR > 2 && $1 != "JOGADOR" && $4 + 0 > 10 {printf "   ACIMA DE 10 %%: %s — clipe %s; %s contatos; razão %s %%; corpo %s m/s; ritmo %s; a %s m da câmera; na tela %s %%; natural medida %s (escala %s)\n", $1, $2, $3, $4, $5, $6, $7, $8, $10, $11}' "$f" | head -20 | while IFS= read -r l; do log "$l"; done
  log "CENSO da Vila, total: $(awk -F';' 'NR > 2 && $1 != "JOGADOR" {n++; if ($4 + 0 > 10) a++} END{printf "%d NPCs medidos (3 contatos ou mais); %d acima de 10 %%", n, a}' "$f"); natural medida do andar_jogador (o código usa 2,6): $(awk -F';' 'NR > 2 && $2 == "andar_jogador" && $1 != "JOGADOR" && $10 + 0 > 0 {v[++n] = $10 + 0} END{ if (n == 0) { print "sem dado"; exit } for (i = 1; i <= n; i++) for (j = i + 1; j <= n; j++) if (v[j] < v[i]) { t = v[i]; v[i] = v[j]; v[j] = t } printf "mediana %.2f em %d NPCs", v[int((n + 1) / 2)], n }' "$f")"
fi
if [ -s "$M/jbp_piores.txt" ]; then for k in 1 2 3; do [ -e "$M/jbm_pe_W$k.txt" ] && log "fotos do pior $k (jbm_W${k}_*.png): $(grep -a -m1 '^alvo' "$M/jbm_pe_W$k.txt" | cut -c1-160) | $(grep -a -m1 '^CONTATO' "$M/jbm_pe_W$k.txt" | cut -c1-200) | $(grep -a -c '^foto ' "$M/jbm_pe_W$k.txt") fotos" || log "pior $k: sem fotos ($(sed -n "${k}p" "$M/jbp_piores.txt" | cut -c1-60))"; done
else log "nenhum NPC acima de 10 % na Vila: não há pior para fotografar"; fi
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); nada foi gravado em Assets nem commitado por este roteiro"
