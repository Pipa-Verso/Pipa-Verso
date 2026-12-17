#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — CORRIDA com o 6,2 já no código (0cd2b318c): confirmação no jogador e NPC correndo de verdade.  UM Play, logo depois do jbt.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbu_tudo.sh          NÃO muda código do jogo, não grava em Assets, não commita.
# (a) 0 error CS com o { "correr", 6.200f } compilado, e o JOGADOR correndo medido de novo (ue/rs/jbr_corrida.cs, N = 0 = o jogo como está):
#     pé baixo ÷ corpo ≤ 10 % com 8 intervalos ou mais — duas janelas, a 2ª com a câmera a 2 m na altura do tornozelo, enquadrando pernas e varetas;
# (b) NPC correndo DE VERDADE: jbh_correr manda 2 empinadores a 5 m/s (ordem reposta a cada 0,25 s) e grava QUEM são; o medidor pega esse corpo
#     exato ("=corredor1" / "=corredor2"), só começa quando ele passa de 3 m/s e diz no resultado a % de quadros em clipe "correr" — sem "CORREU" a
#     razão não vale. Cada um com a TravarCorrendo LIGADA e DESLIGADA (chave em tempo de execução);
# (c) as fotos do Malandro andando, de perto e na altura do pé, são as do jbt (jbm_T1a_*.png: câmera a 1,6 m, 0,12 m do chão).
# Janelas de 12 s, passo de 1/60 s, no Campão: U0 jogador (câmera a 4 m) · U1 jogador (câmera a 2 m, tornozelo) · E1a/E1b = corredor 1/2 com a trava
# LIGADA · E0a/E0b = corredor 1/2 com ela DESLIGADA.
# LEITURA no log: jogador ≤ 10 % nas duas janelas = o 6,2 confirma; NPC sem a trava ≤ 10 % (os dois, 4 intervalos ou mais cada, "CORREU") ->
# "desligar a TravarCorrendo"; com a trava ≤ 10 % e sem > 10 % -> "a trava fica"; senão os números.
# Memória: 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on; uma tentativa.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbu] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs ue/rs/jbr_corrida.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR9_CORRIDA_6M2 — $(date '+%d/%m %H:%M') (jbu: jogador correndo com o 6,2 compilado e 2 empinadores com e sem a trava; 1 Play, sem mudar o jogo)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbr_fila.py" ANDAR9_CORRIDA_6M2 > /dev/null 2>&1
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
NC=$(grep -o '{ "correr", [0-9.]*f' "$D/Assets/PipaVerse/Scripts/Personagem.cs" | head -1); log "natural do correr no arquivo: ${NC:-não achei a linha} }"
sair() { fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho e PARO"; sair 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "(a) error CS no editor com o código de agora (${ERR:0:400}) — fecho e PARO; este roteiro não grava em Assets"; sair 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=correr" jb_chave:1 jb_tp:onde jbh_correr:"5 20 Empinador seg=12 tag=t n=2" jbg_chave:"TravarCorrendo=1" jbr_corrida:"t 0 11 JOGADOR dist=2 alt=0.12"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; sair 12; }
log "(a) editor com 0 error CS (com $NC }); 6 scripts de medida compilam no editor"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_U[01]_*.csv "$M"/jbn_U[01]_*.fim "$M"/jbn_E[01][ab]_*.csv "$M"/jbn_E[01][ab]_*.fim "$M"/jbr_U*.txt "$M"/jbr_U*.csv "$M"/jbr_E[01][ab].txt "$M"/jbr_E[01][ab].csv "$M"/jbh_correr_E*.txt "$M"/jbh_correr_ids.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="U0=12;U1=12;E1a=12;E1b=12;E0a=12;E0b=12" \
JBN_EXTRAS="U0=jog=correr;U1=jog=correr" \
JBN_PRE="E1a=jbg_chave TravarCorrendo=1;E1b=jbg_chave TravarCorrendo=1;E0a=jbg_chave TravarCorrendo=0;E0b=jbg_chave TravarCorrendo=0" \
JBN_MANDAR="E1a=5 20 Empinador seg=12 tag=E1a n=2;E1b=5 20 Empinador seg=12 tag=E1b n=2;E0a=5 20 Empinador seg=12 tag=E0a n=2;E0b=5 20 Empinador seg=12 tag=E0b n=2" \
JBN_POS="U0=jbr_corrida U0 0 11 JOGADOR;U1=jbr_corrida U1 0 11 JOGADOR dist=2 alt=0.12;E1a=jbr_corrida E1a 0 11 =corredor1 dist=2 alt=0.12;E1b=jbr_corrida E1b 0 11 =corredor2;E0a=jbr_corrida E0a 0 11 =corredor1 dist=2 alt=0.12;E0b=jbr_corrida E0b 0 11 =corredor2" \
JBN_LUGARES="U0|752 1.2 38|Empinador
U1|-|Empinador
E1a|-|Empinador
E1b|-|Empinador
E0a|-|Empinador
E0b|-|Empinador" JBN_PERTOS="E1a=Empinador;E1b=Empinador;E0a=Empinador;E0b=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído; nada foi alterado"; exit 3; fi
res() { grep -a -m1 '^RESULTADO' "$M/jbr_$1.txt" 2>/dev/null | cut -c1-260; }
raz() { sed -n 's/^RESULTADO: razão \(-\{0,1\}[0-9]*\) % em \([0-9]*\) intervalos.*/\1 \2/p' "$M/jbr_$1.txt" 2>/dev/null; }
correu() { grep -a -q -- "— CORREU" "$M/jbr_$1.txt" 2>/dev/null; }
for t in U0 U1 E1a E1b E0a E0b; do [ -e "$M/jbr_$t.txt" ] && log "$t — $(grep -a -m1 '^alvo' "$M/jbr_$t.txt" | cut -c1-140) | $(res $t) | intervalos: $(grep -a -m1 '^PÉ BAIXO' "$M/jbr_$t.txt" | sed 's/.*(%): //' | cut -c1-80) | fotos jbr_${t}_*.png" || log "$t — SEM o relatório jbr_$t.txt (janela não medida)"; done
for t in E1a E0a; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(tr '\n' '|' < "$M/jbh_correr_$t.txt" | cut -c1-300)"; done
passa() { local r n mn="${2:-4}"; read -r r n <<< "$(raz "$1")"; [ -n "${r:-}" ] && [ "${n:-0}" -ge "$mn" ] && [ "${r#-}" -le 10 ] && correu "$1"; }
if passa U0 8 && passa U1 8; then log "(a) JOGADOR com o 6,2 compilado: CONFIRMA — pé baixo ÷ corpo ≤ 10 % nas duas janelas (8 intervalos ou mais)"
elif [ ! -e "$M/jbr_U0.txt" ] && [ ! -e "$M/jbr_U1.txt" ]; then log "(a) JOGADOR: SEM MEDIDA"
else log "(a) JOGADOR com o 6,2 compilado: NÃO CONFIRMA nas duas janelas (≤ 10 % com 8 intervalos ou mais e 'CORREU') — ver as duas linhas U0/U1 acima; a mediana pode passar e o espalhamento entre intervalos não"; fi
sem=0; com=0; medS=0; medC=0; for t in E0a E0b; do [ -e "$M/jbr_$t.txt" ] && correu $t && { medS=$((medS+1)); passa $t && sem=$((sem+1)); }; done; for t in E1a E1b; do [ -e "$M/jbr_$t.txt" ] && correu $t && { medC=$((medC+1)); passa $t && com=$((com+1)); }; done
if novo | grep -a -q "SEM A CHAVE"; then log "(b) TravarCorrendo: SEM VEREDITO — o jogo em Play não tinha a chave"
elif [ $medS = 0 ]; then log "(b) TravarCorrendo: SEM VEREDITO — nenhum empinador CORREU de verdade sem a trava (ver 'em clipe correr' e a velocidade nas linhas E0a/E0b)"
elif [ $sem = $medS ]; then log "(b) TravarCorrendo: DESLIGAR — sem a trava os $medS corredor(es) medido(s) ficam ≤ 10 % (o roteiro NÃO mexeu no arquivo)"
elif [ $medC -gt 0 ] && [ $com = $medC ]; then log "(b) TravarCorrendo: A TRAVA FICA — com ela $com de $medC ≤ 10 %; sem ela só $sem de $medS"
else log "(b) TravarCorrendo: nem com nem sem a trava o NPC fica ≤ 10 % (com: $com de $medC; sem: $sem de $medS) — ver os números acima"; fi
log "(c) fotos de perto, na altura do tornozelo: jogador jbr_U1_*.png, empinador jbr_E1a_*.png e jbr_E0a_*.png; o Malandro andando é do jbt (jbm_T1a_*.png)"
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); nada foi gravado em Assets nem commitado por este roteiro"
