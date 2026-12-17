#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — CORRIDA: prova VISUAL com câmera fixa no mundo e régua, por valor da velocidade natural do clipe.  UM Play.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbr_tudo.sh          O roteiro NÃO commita.
# FATOS (sem Play): o clipe correr.anim, amostrado no esqueleto (medidas/natural_clipes_v2_0656.txt), tem o pé baixo de ~5 % a ~20 % do ciclo e nesse
# trecho o tornozelo recua a 5,6–6,8 m/s (pé esquerdo, 7,5–12,5 %; o direito igual em 62,5–67,5 %), com um pico de 11–12 no instante do mínimo.
# A velocidade de corrida do jogador é 6,2 m/s (Jogador.cs:234). O código usa NaturalGenies["correr"] = 2,12 (Personagem.cs:115), que entrou em
# 25/11 06:00 (commit da1286384); antes disso o jogador usava VEL_CLIPE_CORRER = 5,2 (Jogador.cs:238) e corria com ritmo 6,2 ÷ 5,2 = 1,19 (3,6 passos
# por segundo). Desde então o ritmo pedido é 6,2 ÷ 2,12 = 2,92, preso no teto 2,2 (6,6 passos por segundo): as pernas giram ~2× mais rápido que o clipe pede.
# Por isso as condições medidas são: 0 (HOJE, 2,12) · 3,9 (a média da fase baixa, pedida pelo coordenador) · 5,2 (o que valia até 25/11) · 6,2 (o
# platô do apoio no clipe = a velocidade de corrida do jogador).
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_natural_correr.py (chave Personagem.NaturalCorrerMedida, entra em 0).
# Play (≤ 6 min; 20 GB livres antes de abrir; VBCSCompiler/ILPP/AssetImportWorker encerrados depois de compilar; 9 GB antes do play_on), no Campão,
# passo de 1/60 s, ue/rs/jbr_corrida.cs em cada janela de 12 s: câmera FIXA NO MUNDO a 4 m, perpendicular ao percurso, altura do joelho, sem HUD;
# duas varetas a 0,5 m; 10 fotos em 10 quadros seguidos quando o corpo chega ao ponto; csv por quadro; razão = deslocamento do pé enquanto está a
# ≤ 50 mm do chão ÷ deslocamento do corpo (0 % = plantado; 100 % = arrastado; negativo = varrendo para trás); ritmo e passos por segundo.
#   J0 / J39 / J52 / J62 = JOGADOR correndo com a chave em 0 / 3,9 / 5,2 / 6,2
#   E52 / E52x = um empinador correndo a 5 m/s com 5,2 e a TravarCorrendo LIGADA / DESLIGADA        E62x = com 6,2 e a trava DESLIGADA
# DECISÃO no log, com o editor FECHADO: fica o MENOR N (entre 3,9, 5,2 e 6,2) em que |razão| ≤ 10 % no jogador (4 intervalos ou mais) e, se houver
# medida do NPC sem a trava nesse N, também nele, com Biomecanica 0 fora; aí o roteiro grava o número em NaturalGenies["correr"] (Personagem.cs:115,
# aplicar_natural_genies_correr.py) e TIRA a chave. Se nenhum passar, tira a chave (Personagem.cs volta ao que era) e o log diz o melhor.
# Se o NPC sem a trava passar, o log manda desligar a TravarCorrendo. O antes × agora do jogador (razão, ritmo, passos por segundo, fotos
# jbr_J0_*.png × jbr_J<N>_*.png) vai sempre no log: a cadência da corrida dele muda.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbr] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
APL="$W/jbn/const/aplicar_natural_correr.py"; GEN="$W/jbn/const/aplicar_natural_genies_correr.py"
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs ue/rs/jbr_corrida.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR7_CORRIDA — $(date '+%d/%m %H:%M') (jbr: corrida com câmera fixa e régua, natural 0 / 3,9 / 5,2 / 6,2; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py "$W/jbr_fila.py" ANDAR7_CORRIDA > /dev/null 2>&1
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 20)}' || { log "só $LIV GB livres (< 20) antes de abrir o editor — nada feito"; soltar; exit 8; }
APLIQUEI=0
if py "$APL" --conferir 2>&1 | grep -q "^APLICADO"; then log "NaturalCorrerMedida já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "chave da natural do correr: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "tiro a chave da natural do correr: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_meu; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=correr" jb_chave:1 jb_tp:onde jbh_correr:"5 20 Empinador seg=12 tag=t" jbg_chave:"TravarCorrendo=1" jbr_corrida:"t 0 11 JOGADOR"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_meu; soltar; exit 12; }
log "editor sem error CS; 6 scripts de medida compilam no editor; .cs de outros agentes pendentes em Assets: $(cd "D:/Pipa Verse/Pipa-Verse" && git status --short -- PipaVerse-Unity63/Assets/PipaVerse/Scripts | grep -c '\.cs$')"
powershell -c "Get-Process VBCSCompiler,Unity.ILPP.Runner,Unity.ILPP.Trigger -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue" > /dev/null 2>&1
rm -f "$M"/jbn_J[0-9]*_*.csv "$M"/jbn_J[0-9]*_*.fim "$M"/jbn_E[56]2*_*.csv "$M"/jbn_E[56]2*_*.fim "$M"/jbr_J*.txt "$M"/jbr_J*.csv "$M"/jbr_E*.txt "$M"/jbr_E*.csv "$M"/jbh_correr_E*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=9 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="J0=12;J39=12;J52=12;J62=12;E52=12;E52x=12;E62x=12" \
JBN_EXTRAS="J0=jog=correr;J39=jog=correr;J52=jog=correr;J62=jog=correr" \
JBN_PRE="E52=jbg_chave TravarCorrendo=1;E52x=jbg_chave TravarCorrendo=0;E62x=jbg_chave TravarCorrendo=0" \
JBN_MANDAR="E52=5 20 Empinador seg=12 tag=E52;E52x=5 20 Empinador seg=12 tag=E52x;E62x=5 20 Empinador seg=12 tag=E62x" \
JBN_POS="J0=jbr_corrida J0 0 11 JOGADOR;J39=jbr_corrida J39 3.9 11 JOGADOR;J52=jbr_corrida J52 5.2 11 JOGADOR;J62=jbr_corrida J62 6.2 11 JOGADOR;E52=jbr_corrida E52 5.2 11 @ALVO@;E52x=jbr_corrida E52x 5.2 11 @ALVO@;E62x=jbr_corrida E62x 6.2 11 @ALVO@" \
JBN_LUGARES="J0|752 1.2 38|Empinador
J39|-|Empinador
J52|-|Empinador
J62|-|Empinador
E52|-|Empinador
E52x|-|Empinador
E62x|-|Empinador" JBN_PERTOS="E52=Empinador;E52x=Empinador;E62x=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
res() { grep -a -m1 '^RESULTADO' "$M/jbr_$1.txt" 2>/dev/null | cut -c1-200; }
raz() { sed -n 's/^RESULTADO: razão \(-\{0,1\}[0-9]*\) % em \([0-9]*\) intervalos.*/\1 \2/p' "$M/jbr_$1.txt" 2>/dev/null; }
for t in J0 J39 J52 J62 E52 E52x E62x; do [ -e "$M/jbr_$t.txt" ] && log "$t — $(grep -a -m1 '^alvo' "$M/jbr_$t.txt" | cut -c1-110) | $(res $t) | fotos jbr_${t}_*.png" || log "$t — SEM o relatório jbr_$t.txt (janela não medida)"; done
for t in E52 E52x E62x; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(head -1 "$M/jbh_correr_$t.txt")"; done
passa() { local r n; read -r r n <<< "$(raz "$1")"; [ -n "${r:-}" ] && [ "${n:-0}" -ge 4 ] && [ "${r#-}" -le 10 ]; }
FICA=""; for c in "3.9 J39 -" "5.2 J52 E52x" "6.2 J62 E62x"; do set -- $c
  if passa "$2"; then if [ "$3" = - ] || [ ! -e "$M/jbr_$3.txt" ] || passa "$3"; then FICA="$1"; TJ="$2"; TN="$3"; break; else log "N = $1: o jogador passa, mas o NPC sem a trava não ($(res $3 | cut -c1-80))"; fi; fi; done
if novo | grep -a -q "SEM A CHAVE NaturalCorrerMedida"; then log "DECISÃO: SEM VEREDITO — o jogo em Play não tinha a chave"; desfazer_meu
elif [ -n "$FICA" ]; then FORA=$(py "$W/jbq_resumo.py" "$M" "$M/jbr_tmp_bio.txt" $TJ $([ "$TN" != - ] && echo $TN) > /dev/null 2>&1 && sed -n 3p "$M/jbr_tmp_bio.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'); FORA=${FORA:-?}
  if [ "$FORA" != 0 ]; then log "DECISÃO: N = $FICA passa no pé, mas a Biomecanica dá fora $FORA — NÃO gravo; tiro a chave"; desfazer_meu
  else desfazer_meu; if [ $APLIQUEI = 0 ] && ! py "$APL" --conferir 2>&1 | grep -q "^APLICADO"; then V=$(py "$GEN" "$FICA" 2>&1 | tail -1)
      log "DECISÃO: FICA N = $FICA — ${V:0:120} (Personagem.cs:115; a chave de medida foi tirada). Jogador: HOJE $(res J0 | cut -c1-110) -> COM $FICA $(res $TJ | cut -c1-110). Biomecanica 0 fora. COMMITAR Personagem.cs depois de ver as fotos jbr_J0_*.png × jbr_${TJ}_*.png (a cadência da corrida do jogador muda) — o jogo NÃO foi compilado depois da troca do número"
      [ "$TN" != - ] && [ -e "$M/jbr_$TN.txt" ] && log "o NPC sem a trava passa com N = $FICA ($(res $TN | cut -c1-80)): DESLIGAR a TravarCorrendo"
    else log "DECISÃO: N = $FICA passa, mas a chave não é minha (já estava em Assets) — NÃO gravei o número; aplicar à mão: python -I jbn/const/aplicar_natural_genies_correr.py $FICA"; fi; fi
else M0=""; for t in J39 J52 J62; do read -r r n <<< "$(raz $t)"; [ -n "${r:-}" ] && M0="$M0 $t: ${r} % (${n} intervalos);"; done
  JP=""; for c in "3.9 J39" "5.2 J52" "6.2 J62"; do set -- $c; passa "$2" && JP="$JP $1"; done
  if [ -n "$JP" ]; then log "DECISÃO: NADA GRAVADO — no JOGADOR passa(m) N =$JP (|razão| ≤ 10 % pela mediana), mas o NPC sem a trava não passou ou não foi medido de verdade nesse N. HOJE: $(res J0 | cut -c1-90). Testados:${M0:- nenhum medido}. Tiro a chave; nada muda no jogo"
  else log "DECISÃO: NENHUM N passa no jogador (|razão| ≤ 10 % com 4 intervalos ou mais). HOJE: $(res J0 | cut -c1-90). Testados:${M0:- nenhum medido}. Tiro a chave; nada muda no jogo"; fi; desfazer_meu; fi
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); chave de medida em Assets: $(py "$APL" --conferir 2>&1 | tail -1); NaturalGenies[correr]: $(py "$GEN" --conferir 2>&1 | tail -1); nada foi commitado"
