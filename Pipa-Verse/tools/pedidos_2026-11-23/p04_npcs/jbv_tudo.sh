#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — FUGA pelo caminho do jogador + ANDAR medido SEM ASSUSTAR (câmera segue, jogador longe).  UM Play (teto 345 s).
#   bash tools/pedidos_2026-11-23/p04_npcs/jbv_tudo.sh          O roteiro NÃO commita.   (A corrida de NPC e do jogador é o jbw_tudo.sh.)
# FUGA — por que a chave anterior (RitmoFugaPelaNatural) não mudou nada (32 % × 32 %, 2 contatos): ela só trocava o RITMO e deixava o clipe "correr";
# no susto o corpo vai a 1,1–2,6 m/s e, com a natural 6,2, o correr tocava a ritmo 0,16–0,37 — um clipe de corrida em câmera lenta continua varrendo.
# Agora jbn/const/aplicar_fuga_como_jogador.py (chave NavegacaoNpc.FugaComoJogador): fugindo abaixo de ~3,1 m/s × escala toca o ANDAR com
# velocidade real ÷ natural do andar; acima, o correr (Mundo/NavegacaoNpc.cs:300; a conta do Jogador.cs:762 e :768–771). Aplicado com o editor FECHADO.
# Play, passo de 1/60 s, ue/rs/jbs_censo_longo.cs v3 (fuga = NavegacaoNpc.fuga com valor; esqueleto dono das malhas):
#   F0 / F1 = Vila, Malandro da praça, FUGA provocada de propósito (jogador posto a 6 m sempre que ele para de fugir), chave DESLIGADA / LIGADA, 20 s
#   A1 = Vila, Malandro ANDANDO sem susto: jogador a 30 m, a CÂMERA segue de lado (20 s) + 8 fotos com vareta, câmera a 1,6 m na altura do tornozelo
#   A2 = Vila, até 2 outros que andam (30 s)      A3 = praça das lojas, Morador da cidade 02 (20 s) + 8 fotos      A4 = lojas, até 2 outros (30 s)
# DECISÃO no log, com o editor FECHADO: FugaComoJogador FICA (COMMITAR Mundo/NavegacaoNpc.cs) se, ligada, a fuga der ≤ 10 % com 8 contatos ou mais e
# o ANDAR dos medidos (8 contatos ou mais cada) ficar ≤ 10 %, Biomecanica 0 fora; senão DESFAZ e o log diz por quê (com os números).
# NÃO entra nesta regra: a sola (−1…+8 mm) — é o juiz do agente da sola; e só UM NPC é provocado (três não cabem no teto).
# Memória: 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on; uma tentativa.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbv] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_fuga_como_jogador.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbm_pe.cs ue/rs/jbs_censo_longo.cs ue/rs/jbt_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR10_FUGA_E_CENSO — $(date '+%d/%m %H:%M') (jbv: fuga pelo caminho do jogador, chave desligada × ligada, e andar sem assustar com a câmera seguindo; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbr_fila.py" ANDAR10_FUGA_E_CENSO > /dev/null 2>&1
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
APLIQUEI=0
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "FugaComoJogador já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "fuga como o jogador: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço a fuga como o jogador: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim" jb_chave:1 jb_tp:onde jbm_pe:"t andar 60 9 Malandro da praça" jbs_censo_longo:"t 16 max=1 cada=15 min=8 dist=30 cam=1 so=Malandro~da~praça" jbt_chave:"NavegacaoNpc.FugaComoJogador=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam no editor; natural do correr no jogo: $(grep -o '{ "correr", [0-9.]*f' "$D/Assets/PipaVerse/Scripts/Personagem.cs" | head -1) }"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_F[01]_*.csv "$M"/jbn_F[01]_*.fim "$M"/jbn_A[1-4]_*.csv "$M"/jbn_A[1-4]_*.fim "$M"/jbs_censo_F*.txt "$M"/jbs_censo_A*.txt "$M"/jbp_piores.txt "$M"/jbm_pe_A*.txt
L0=$(grep -a -c "" "$M/jb.log"); NA="Malandro da praça"; NB="Morador da cidade 02"; K="NavegacaoNpc.FugaComoJogador"
JBN_TETO=345 JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=20 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="F0=20;F1=20;A1=20;A2=30;A3=20;A4=30" \
JBN_PRE="F0=jbt_chave $K=0;F1=jbt_chave $K=1;A1=jbt_chave $K=1" \
JBN_POS="F0=jbs_censo_longo F0 19 max=1 cada=18 min=8 dist=6 provoca=1 so=Malandro~da~praça;F1=jbs_censo_longo F1 19 max=1 cada=18 min=8 dist=6 provoca=1 so=Malandro~da~praça;A1=jbs_censo_longo A1 19 max=1 cada=18 min=8 dist=30 cam=1 so=Malandro~da~praça && jbm_pe A1 andar 60 18 $NA;A2=jbs_censo_longo A2 29 max=2 cada=14 min=8 dist=30 cam=1;A3=jbs_censo_longo A3 19 max=1 cada=18 min=8 dist=30 cam=1 so=Morador~da~cidade~02 && jbm_pe A3 andar 60 18 $NB;A4=jbs_censo_longo A4 29 max=2 cada=14 min=8 dist=30 cam=1" \
JBN_LUGARES="F0|-8 6.5 -20|$NA
F1|-|$NA
A1|-|$NA
A2|-|Morador da cidade
A3|4 0.2 56.5|$NB
A4|-|Morador da cidade" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
for t in F0 F1 A1 A2 A3 A4; do [ -e "$M/jbs_censo_$t.txt" ] && { log "$t — $(head -1 "$M/jbs_censo_$t.txt" | cut -c1-100)"; sed -n '3,6p' "$M/jbs_censo_$t.txt" | grep -a ';' | cut -c1-250 | while IFS= read -r l; do log "   $l"; done; } || log "$t — SEM o arquivo (janela não medida)"; done
fug() { awk -F';' 'NR > 2 && NF >= 12 {print $8, $9, $10; exit}' "$M/jbs_censo_$1.txt" 2>/dev/null; }   # contatos fugindo, razão, corpo
read -r f0c f0r f0v <<< "$(fug F0)"; read -r f1c f1r f1v <<< "$(fug F1)"
log "FUGA do $NA, chave desligada × ligada: razão ${f0r:--} % (${f0c:-0} contatos, corpo ${f0v:--} m/s) × ${f1r:--} % (${f1c:-0} contatos, corpo ${f1v:--} m/s); clipes na fuga: $(awk -F';' 'NR > 2 && NF >= 12 {print $11; exit}' "$M/jbs_censo_F0.txt" 2>/dev/null) × $(awk -F';' 'NR > 2 && NF >= 12 {print $11; exit}' "$M/jbs_censo_F1.txt" 2>/dev/null)"
AND=$(cat "$M"/jbs_censo_A[1-4].txt 2>/dev/null | awk -F';' 'NF >= 12 && $3 ~ /^[0-9]+$/ {n++; if ($3 + 0 >= 8) { m++; if ($4 + 0 > 10) { a++; nomes = nomes " " $1 " " $4 "%;" } } } END{printf "%d %d %d|%s", n, m, a, nomes}')
read -r an am aa <<< "${AND%%|*}"; log "ANDAR sem susto (câmera seguindo, jogador a 30 m): ${an:-0} NPCs medidos; ${am:-0} com 8 contatos ou mais; ${aa:-0} acima de 10 %:${AND#*|}"
for t in A1 A3; do [ -e "$M/jbm_pe_$t.txt" ] && log "fotos $t (jbm_${t}_*.png, câmera fixa a 1,6 m, altura do tornozelo, vareta): $(grep -a -m1 '^alvo' "$M/jbm_pe_$t.txt" | cut -c1-120) | $(grep -a -m1 '^CONTATO' "$M/jbm_pe_$t.txt" | cut -c1-160) | $(grep -a -c '^foto ' "$M/jbm_pe_$t.txt") fotos" || log "fotos $t: não saíram"; done
FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbv_tmp_bio.txt" F1 A1 A2 A3 A4 > /dev/null 2>&1 && sed -n 3p "$M/jbv_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
log "Biomecanica das janelas com a chave ligada: fora $FORA (a sola −1…+8 mm NÃO é julgada aqui)"
num() { case "${1:-}" in ''|-|*[!0-9]*) return 1;; esac; }
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO: SEM VEREDITO — o jogo em Play não tinha a chave"; desfazer_meu
elif ! num "$f1r" || [ "${f1c:-0}" -lt 8 ]; then log "DECISÃO: SEM VEREDITO na fuga — com a chave ligada só ${f1c:-0} contatos fugindo (precisa de 8); o morador não fugiu o bastante mesmo provocado. Desfaço"; desfazer_meu
elif [ "$f1r" -le 10 ] && [ "${aa:-1}" = 0 ] && [ "${am:-0}" -ge 1 ] && [ "$FORA" = 0 ]; then log "DECISÃO: FugaComoJogador FICA — fuga ${f0r:--} % → $f1r % (${f1c} contatos), andar ≤ 10 % nos ${am} medidos com 8 contatos ou mais, Biomecanica 0 fora. COMMITAR Mundo/NavegacaoNpc.cs (ver as fotos jbm_A1/A3_*.png)"
else log "DECISÃO: FugaComoJogador NÃO FICA — fuga com a chave $f1r % (${f1c} contatos; sem ela ${f0r:--} %); andar acima de 10 %: ${aa:-?} de ${am:-0}${AND#*|}; Biomecanica fora $FORA. Causa provável se a fuga continua alta: a troca de clipe e a mistura de 0,2 s no começo e no fim de cada susto (o corpo acelera de 0,7 a 2,6 m/s em menos de 1 s). Desfaço"; desfazer_meu; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); FugaComoJogador em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
