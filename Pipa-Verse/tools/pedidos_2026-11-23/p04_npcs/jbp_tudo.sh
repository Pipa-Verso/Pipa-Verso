#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — FECHA A COBERTURA: censo do pé de apoio de todos os NPCs que andam + CORRIDA com a velocidade natural medida.  UM Play.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbp_tudo.sh          O roteiro NÃO commita.
# Tudo pelo TORNOZELO NO CONTATO a 1/60 s (o passo em que o jogo move jogador e moradores) — ue/rs/jbp_censo.cs:
#   razão = menor velocidade horizontal do tornozelo no contato ÷ velocidade do corpo (régua: ≤ 10 % = não desliza), para jogador e NPC;
#   natural medida = no contato, velocidade do tornozelo RELATIVA AO QUADRIL ÷ ritmo ÷ escala (a velocidade natural do clipe, sem depender de platô).
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_natural_correr.py: a chave Personagem.NaturalCorrerMedida entra com 0 (DESLIGADA:
# o jogo fica como está). No Play ela é ligada em tempo de execução com o valor medido (ue/rs/jbp_natural.cs). Se o jogo não compilar, desfaz e para.
# Janelas (Play ≤ 6 min; 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on; 1 tentativa):
#   C3 = praça das lojas (4 0,2 56,5 — ou JBP_VILA="x y z" para a Vila: eu NÃO tenho a coordenada da Vila), jogador na direção inteira (~2,6 m/s)
#   C1 = Campão (752 1,2 38), jogador a ~0,9 m/s        C2 = Praça do Vento (perto do Moço com o cachorro), jogador a ~1,7 m/s        (12 s cada)
#   R0 = JOGADOR correndo, como o jogo está (+ 8 fotos de lado com vareta num contato)      R2a = 3 empinadores correndo SEM a TravarCorrendo, como está
#   --- jbp_natural grava na chave a mediana da natural medida em R0 e R2a ---
#   R3 = JOGADOR correndo com a chave (+ 8 fotos)      R4 = 3 empinadores SEM a trava com a chave      R5 = COM a trava com a chave (se o teto deixar)
# DECISÃO no log, com o editor FECHADO:
#   a natural medida FICA (o roteiro grava o número no Personagem.cs e o log manda commitar) só se, com a chave, o tornozelo no contato der ≤ 10 %
#   no JOGADOR e nos NPCs sem a trava, com 8 contatos ou mais em cada e Biomecanica 0 fora; aí o log manda também DESLIGAR a TravarCorrendo.
#   Senão o patch é DESFEITO (Personagem.cs volta ao que era) e o log traz os números. O antes × agora do jogador (razão, ritmo, passos por segundo e
#   as fotos jbm_R0_*.png × jbm_R3_*.png) vai sempre no log: a cadência da corrida dele foi aprovada pelo dono.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbp] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_natural_correr.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs ue/rs/jbm_pe.cs ue/rs/jbp_censo.cs ue/rs/jbp_natural.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR3_NPCS — $(date '+%d/%m %H:%M') (jbp: censo do pé de apoio em 3 lugares e corrida com a natural medida, tudo a 1/60 s; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbp_fila.py" > /dev/null 2>&1   # tira a linha ANDAR3_NPCS da fila oficial
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
APLIQUEI=0
if py "$APL" --conferir 2>&1 | grep -q "^APLICADO"; then log "NaturalCorrerMedida já está em Assets ($(py "$APL" --conferir 2>&1 | tail -1)) — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "natural do correr: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço a chave da natural do correr: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=correr" jb_chave:1 jb_tp:onde jbh_correr:"5 20 Empinador seg=12 tag=t n=3" jbg_chave:"TravarCorrendo=1" jbm_pe:"t correr 60 10 JOGADOR" jbp_censo:"t 11 so=correr" jbp_natural:"desligar"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 8 scripts de medida compilam no editor"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_C[123]_*.csv "$M"/jbn_C[123]_*.fim "$M"/jbn_R[0-5]*_*.csv "$M"/jbn_R[0-5]*_*.fim "$M"/jbh_correr_R*.txt "$M"/jbp_censo_*.txt "$M"/jbp_piores.txt "$M"/jbp_natural.txt "$M"/jbm_pe_R*.txt
L0=$(grep -a -c "" "$M/jb.log"); VILA="${JBP_VILA:-4 0.2 56.5}"; NM="Moço com o cachorro"
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="C3=12;C1=12;C2=12;R0=12;R2a=12;R3=12;R4=12;R5=12" \
JBN_EXTRAS="C3=jog=andar;C1=jog=andar jogv=0.35;C2=jog=andar jogv=0.65;R0=jog=correr;R3=jog=correr" \
JBN_PRE="C3=jbp_natural desligar;R2a=jbg_chave TravarCorrendo=0;R3=jbp_natural R0 R2a;R5=jbg_chave TravarCorrendo=1" \
JBN_MANDAR="R2a=5 20 Empinador seg=12 tag=R2a n=3;R4=5 20 Empinador seg=12 tag=R4 n=3;R5=5 20 Empinador seg=12 tag=R5 n=3" \
JBN_POS="C3=jbp_censo C3 11;C1=jbp_censo C1 11;C2=jbp_censo C2 11;R0=jbp_censo R0 11 so=correr && jbm_pe R0 correr 60 10 JOGADOR;R2a=jbp_censo R2a 11 so=correr;R3=jbp_censo R3 11 so=correr && jbm_pe R3 correr 60 10 JOGADOR;R4=jbp_censo R4 11 so=correr;R5=jbp_censo R5 11 so=correr" \
JBN_LUGARES="C3|$VILA|Morador da cidade
C1|752 1.2 38|Empinador
C2|-|$NM
R0|-|Empinador
R2a|-|Empinador
R3|-|Empinador
R4|-|Empinador
R5|-|Empinador" JBN_PERTOS="C2=$NM;R0=Empinador;R2a=Empinador;R4=Empinador;R5=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
# ---------------- (1) CENSO DO ANDAR
for t in C3 C1 C2; do f="$M/jbp_censo_$t.txt"
  if [ ! -e "$f" ]; then log "CENSO $t: NÃO MEDIDO (sem o arquivo)"; continue; fi
  log "$(head -1 "$f" | cut -c1-200) | JOGADOR: $(grep -a '^JOGADOR;' "$f" | awk -F';' '{printf "%s contatos, razão %s %%, %s m/s, ritmo %s, natural medida %s", $3, $4, $5, $6, $10}')"
  awk -F';' 'NR > 2 && $1 != "JOGADOR" && $4 + 0 > 10 {printf "   ACIMA DE 10 %%: %s — clipe %s; %s contatos; razão %s %%; corpo %s m/s; ritmo %s; a %s m da câmera; na tela %s %%; natural medida %s (escala %s)\n", $1, $2, $3, $4, $5, $6, $7, $8, $10, $11}' "$f" | head -12 | while IFS= read -r l; do log "$l"; done
done
log "CENSO, total: $(cat "$M"/jbp_censo_C[123].txt 2>/dev/null | awk -F';' '$1 != "JOGADOR" && $3 ~ /^[0-9]+$/ {n++; if ($4 + 0 > 10) a++} END{printf "%d NPCs×lugar medidos; %d acima de 10 %%", n, a}'). Os 3 piores (razão %;nome): $(tr '\n' '|' < "$M/jbp_piores.txt" 2>/dev/null | cut -c1-240) — SEM fotos deles neste Play (o teto de 6 min não deixa)"
log "VALIDAÇÃO DO MÉTODO, natural medida do andar_jogador (o código usa 2,6): mediana dos NPCs $(cat "$M"/jbp_censo_C[123].txt 2>/dev/null | awk -F';' '$2 == "andar_jogador" && $1 != "JOGADOR" && $10 + 0 > 0 {v[++n] = $10 + 0} END{ if (n == 0) { print "sem dado"; exit } for (i = 1; i <= n; i++) for (j = i + 1; j <= n; j++) if (v[j] < v[i]) { t = v[i]; v[i] = v[j]; v[j] = t } printf "%.2f em %d", v[int((n + 1) / 2)], n }'); jogador $(cat "$M"/jbp_censo_C[123].txt 2>/dev/null | awk -F';' '$1 == "JOGADOR" {printf "%s (ritmo %s) ", $10, $6}')"
# ---------------- (2) CORRIDA: como está × com a natural medida
caso() { awk -F';' -v so="$2" 'NR > 2 && ((so == "J" && $1 == "JOGADOR") || (so == "N" && $1 != "JOGADOR")) {c += $3; r[++n] = $4 + 0; rit = $6; nat = $10} END{ if (n == 0) { print "0 - - -"; exit } for (i = 1; i <= n; i++) for (j = i + 1; j <= n; j++) if (r[j] < r[i]) { t = r[i]; r[i] = r[j]; r[j] = t } print c, r[int((n + 1) / 2)], rit, nat }' "$M/jbp_censo_$1.txt" 2>/dev/null; }
read -r cJ0 rJ0 tJ0 nJ0 <<< "$(caso R0 J)"; read -r cN0 rN0 tN0 nN0 <<< "$(caso R2a N)"; read -r cJ1 rJ1 tJ1 nJ1 <<< "$(caso R3 J)"; read -r cN1 rN1 tN1 nN1 <<< "$(caso R4 N)"; read -r cT1 rT1 tT1 nT1 <<< "$(caso R5 N)"
NAT=$(cut -d';' -f1 "$M/jbp_natural.txt" 2>/dev/null); pps() { awk -v r="${1:-0}" 'BEGIN{ if (r + 0 > 0) printf "%.1f", r * 2 / 0.6667; else printf "-" }'; }
log "natural do correr MEDIDA (o código usa 2,12): $(novo | grep -a -o 'NaturalCorrerMedida = [^"]*\|NÃO LIGUEI[^"]*\|SEM A CHAVE[^"]*' | tail -1 | cut -c1-260)"
log "CORRIDA do JOGADOR, como está × com a chave: razão ${rJ0:--} % (${cJ0:-0} contatos) × ${rJ1:--} % (${cJ1:-0}); ritmo ${tJ0:--} × ${tJ1:--}; passos por segundo $(pps "$tJ0") × $(pps "$tJ1"); fotos jbm_R0_*.png × jbm_R3_*.png"
log "CORRIDA dos NPCs SEM a trava, como está × com a chave: razão ${rN0:--} % (${cN0:-0} contatos) × ${rN1:--} % (${cN1:-0}); ritmo ${tN0:--} × ${tN1:--} | COM a trava e a chave: ${rT1:--} % (${cT1:-0} contatos)"
for t in R2a R4 R5; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(head -1 "$M/jbh_correr_$t.txt")"; done
FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbp_tmp_bio.txt" R3 R4 > /dev/null 2>&1 && sed -n 3p "$M/jbp_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
num() { case "${1:-}" in ''|-|*[!0-9]*) return 1;; esac; }
if novo | grep -a -q "SEM A CHAVE NaturalCorrerMedida"; then log "DECISÃO: SEM VEREDITO — o jogo em Play não tinha a chave NaturalCorrerMedida"; desfazer_meu
elif ! num "$rJ1" || ! num "$rN1" || [ "${cJ1:-0}" -lt 8 ] || [ "${cN1:-0}" -lt 8 ] || [ -z "$NAT" ] || [ "$NAT" = 0 ]; then log "DECISÃO: SEM VEREDITO — faltou medida com a chave (jogador ${cJ1:-0} contatos, NPC ${cN1:-0}; natural gravada: ${NAT:-nenhuma}; menos de 8 contatos não decide). Desfaço a chave"; desfazer_meu
elif [ "$rJ1" -le 10 ] && [ "$rN1" -le 10 ] && [ "$FORA" = 0 ]; then
  if py "$APL" --conferir 2>&1 | grep -q "^APLICADO"; then V=$(py "$APL" --valor "$(printf '%.3f' "$NAT")" 2>&1 | tail -1); log "DECISÃO: a natural medida do correr FICA — ${V:0:120}. Com ela o tornozelo no contato dá $rJ1 % no jogador (era ${rJ0:--} %) e $rN1 % nos NPCs sem a trava (era ${rN0:--} %), Biomecanica 0 fora. COMMITAR Personagem.cs (sem compilar depois da troca do número) e DESLIGAR a TravarCorrendo (NPC sem a trava ≤ 10 %). ATENÇÃO: muda a cadência da corrida do jogador: $(pps "$tJ0") -> $(pps "$tJ1") passos por segundo — ver as fotos antes de commitar"
  else log "DECISÃO: os números mandam ficar (jogador $rJ1 %, NPC $rN1 %), mas a chave não está em Assets — nada gravado"; fi
else log "DECISÃO: a natural medida NÃO resolve — com ela: jogador $rJ1 % (era ${rJ0:--} %), NPCs sem a trava $rN1 % (era ${rN0:--} %), Biomecanica fora $FORA. Desfaço a chave; a TravarCorrendo fica como está"; desfazer_meu; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); NaturalCorrerMedida em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
