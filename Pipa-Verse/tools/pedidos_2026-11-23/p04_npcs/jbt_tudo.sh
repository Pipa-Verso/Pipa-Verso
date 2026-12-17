#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — Malandro da praça e Morador da cidade 02: susto × andando, com o ritmo da fuga pela velocidade natural.  UM Play.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbt_tudo.sh          O roteiro NÃO commita.  Rodar DEPOIS da decisão do jbr (a natural do correr).
# O QUE OS CSV DO CENSO LONGO JÁ DIZEM (jbn_L1/L3_agora.csv, 07:09): andando, os dois têm o ritmo casado com a velocidade REAL (ritmo × 2,6 × escala
# ÷ velocidade = 1,00: Malandro 0,70 m/s, ritmo 0,24; Morador 02 0,96 m/s, ritmo 0,34). Os 33 %/30 % foram medidos no 1º segundo depois de o censo
# teleportar o jogador para 8 m deles: eles se ASSUSTAM e tocam "correr" (corpo 1,1–2,6 m/s, ritmo 0,70–0,74 = velocidade ÷ 3,5 fixo,
# Mundo/NavegacaoNpc.cs:300), e aí o ritmo não casa (0,82…1,87). O "ritmo 0,616/0,534" do censo era a média de 0,24/0,34 com 0,70 — erro do meu script,
# corrigido (jbs_censo_longo.cs v2: razão do SUSTO e razão ANDANDO separadas; ritmo = mediana só andando).
# Por isso NÃO escrevi a chave "ritmo pela velocidade real" para o andar (já é assim: NavegacaoNpc.cs:343–346 usa ag.velocity, a velocidade real do
# agente). A correção é na FUGA: jbn/const/aplicar_ritmo_fuga.py (chave NavegacaoNpc.RitmoFugaPelaNatural), aplicada aqui com o editor FECHADO.
# Play (≤ 6 min; 20 GB antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on), passo de 1/60 s:
#   T0a / T1a = Vila, Malandro da praça seguido por 16 s, chave DESLIGADA / LIGADA (+ 8 fotos de lado com vareta, câmera fixa, na ligada)
#   T0b / T1b = praça das lojas, Morador da cidade 02, idem
#   T2 = Campão: até 6 outros que andam, chave ligada (ninguém piora?)
# DECISÃO no log, com o editor FECHADO: a chave FICA se, ligada, a razão ANDANDO dos dois for ≤ 10 % (8 contatos ou mais) e a razão do SUSTO não
# piorar em nenhum dos dois, com Biomecanica 0 fora; senão DESFAZ. Sem susto medido nas duas condições = sem veredito para a fuga (e desfaz).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbt] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_ritmo_fuga.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbm_pe.cs ue/rs/jbs_censo_longo.cs ue/rs/jbt_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR8_RITMO_REAL — $(date '+%d/%m %H:%M') (jbt: Malandro e Morador 02, susto × andando, ritmo da fuga pela natural; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbr_fila.py" ANDAR8_RITMO_REAL > /dev/null 2>&1
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
APLIQUEI=0
if [ "$(py "$APL" --conferir 2>&1 | tail -1)" = "APLICADO" ]; then log "RitmoFugaPelaNatural já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "ritmo da fuga: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço o ritmo da fuga: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim" jb_chave:1 jb_tp:onde jbm_pe:"t andar 60 9 Malandro da praça" jbs_censo_longo:"t 16 max=1 cada=15 so=Malandro~da~praça" jbt_chave:"NavegacaoNpc.RitmoFugaPelaNatural=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam no editor; natural do correr no jogo agora: $(grep -o '{ "correr", [0-9.]*f' "$D/Assets/PipaVerse/Scripts/Personagem.cs" | head -1)"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_T[012]*_*.csv "$M"/jbn_T[012]*_*.fim "$M"/jbs_censo_T*.txt "$M"/jbp_piores.txt "$M"/jbm_pe_T*.txt
L0=$(grep -a -c "" "$M/jb.log"); NA="Malandro da praça"; NB="Morador da cidade 02"
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=18 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_SEGS="T0a=18;T1a=18;T0b=18;T1b=18;T2=40" \
JBN_PRE="T0a=jbt_chave NavegacaoNpc.RitmoFugaPelaNatural=0;T1a=jbt_chave NavegacaoNpc.RitmoFugaPelaNatural=1;T0b=jbt_chave NavegacaoNpc.RitmoFugaPelaNatural=0;T1b=jbt_chave NavegacaoNpc.RitmoFugaPelaNatural=1;T2=jbt_chave NavegacaoNpc.RitmoFugaPelaNatural=1" \
JBN_POS="T0a=jbs_censo_longo T0a 17 max=1 cada=16 so=Malandro~da~praça;T1a=jbs_censo_longo T1a 17 max=1 cada=16 so=Malandro~da~praça && jbm_pe T1a andar 60 16 $NA;T0b=jbs_censo_longo T0b 17 max=1 cada=16 so=Morador~da~cidade~02;T1b=jbs_censo_longo T1b 17 max=1 cada=16 so=Morador~da~cidade~02 && jbm_pe T1b andar 60 16 $NB;T2=jbs_censo_longo T2 39 max=6 cada=6" \
JBN_LUGARES="T0a|-8 6.5 -20|$NA
T1a|-|$NA
T0b|4 0.2 56.5|$NB
T1b|-|$NB
T2|752 1.2 38|Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
lin() { awk -F';' -v n="$2" 'NF >= 9 && index($1, n) == 1 {print $3, $4, $8, $9, $6, $5; exit}' "$M/jbs_censo_$1.txt" 2>/dev/null; }   # contatos andando, razão, contatos susto, razão susto, ritmo, corpo
for t in T0a T1a T0b T1b T2; do [ -e "$M/jbs_censo_$t.txt" ] && { log "$t — $(head -1 "$M/jbs_censo_$t.txt" | cut -c1-100)"; sed -n '3,9p' "$M/jbs_censo_$t.txt" | cut -c1-230 | while IFS= read -r l; do log "   $l"; done; } || log "$t — SEM o arquivo (janela não medida)"; done
read -r ca0 ra0 sa0 qa0 x x <<< "$(lin T0a "$NA")"; read -r ca1 ra1 sa1 qa1 x x <<< "$(lin T1a "$NA")"; read -r cb0 rb0 sb0 qb0 x x <<< "$(lin T0b "$NB")"; read -r cb1 rb1 sb1 qb1 x x <<< "$(lin T1b "$NB")"
log "$NA: ANDANDO razão ${ra0:--} % (${ca0:-0} contatos) × ${ra1:--} % (${ca1:-0}); SUSTO ${qa0:--} % (${sa0:-0}) × ${qa1:--} % (${sa1:-0})   [chave desligada × ligada]"
log "$NB: ANDANDO razão ${rb0:--} % (${cb0:-0} contatos) × ${rb1:--} % (${cb1:-0}); SUSTO ${qb0:--} % (${sb0:-0}) × ${qb1:--} % (${sb1:-0})"
for t in T1a T1b; do [ -e "$M/jbm_pe_$t.txt" ] && log "fotos $t (jbm_${t}_*.png, câmera fixa, vareta): $(grep -a -m1 '^CONTATO' "$M/jbm_pe_$t.txt" | cut -c1-200) | $(grep -a -c '^foto ' "$M/jbm_pe_$t.txt") fotos" || log "fotos $t: não saíram"; done
FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbt_tmp_bio.txt" T1a T1b T2 > /dev/null 2>&1 && sed -n 3p "$M/jbt_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
num() { case "${1:-}" in ''|-|*[!0-9]*) return 1;; esac; }
if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO: SEM VEREDITO — o jogo em Play não tinha a chave"; desfazer_meu
elif ! num "$ra1" || ! num "$rb1" || [ "${ca1:-0}" -lt 8 ] || [ "${cb1:-0}" -lt 8 ]; then log "DECISÃO: SEM VEREDITO — andando com a chave ligada: $NA ${ca1:-0} contatos, $NB ${cb1:-0} (menos de 8 não decide). Desfaço"; desfazer_meu
elif [ "$ra1" -gt 10 ] || [ "$rb1" -gt 10 ]; then log "DECISÃO: ANDANDO passa de 10 % num deles com a chave ligada ($ra1 % / $rb1 %): o defeito NÃO é só o susto — desfaço e isto fica em aberto com estes números"; desfazer_meu
elif ! num "$qa0" || ! num "$qa1" || ! num "$qb0" || ! num "$qb1"; then log "DECISÃO: andando os dois estão dentro ($ra1 % e $rb1 %), mas o SUSTO não foi medido nas duas condições (o morador não se assustou em alguma janela): sem veredito para a fuga — desfaço"; desfazer_meu
elif [ "$qa1" -le "$qa0" ] && [ "$qb1" -le "$qb0" ] && [ "$FORA" = 0 ]; then log "DECISÃO: RitmoFugaPelaNatural FICA — andando $ra1 % e $rb1 % (≤ 10 %), susto $qa0 → $qa1 % e $qb0 → $qb1 % (não piora), Biomecanica 0 fora. COMMITAR Mundo/NavegacaoNpc.cs"
else log "DECISÃO: RitmoFugaPelaNatural NÃO FICA — susto $qa0 → $qa1 % e $qb0 → $qb1 %, Biomecanica fora $FORA. Desfaço"; desfazer_meu; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); RitmoFugaPelaNatural em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
