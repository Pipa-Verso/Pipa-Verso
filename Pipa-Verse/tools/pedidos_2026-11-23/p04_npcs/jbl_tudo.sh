#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — velocidade natural do andar MEDIDA (2,6 -> 2,43) + corrida medida pelo apoio inteiro + repetição por NPC.  UM Play.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbl_tudo.sh
# Com a trava do Unity e o editor FECHADO aplica jbn/const/aplicar_vel_andar.py (Jogador.VEL_CLIPE_ANDAR_NOVO 2,6 -> 2,43; vale para o jogador e
# para os NPCs, que usam a mesma constante × escala). Se o jogo não compilar no editor, desfaz e para. Nada é commitado pelo roteiro.
# O que os csv do jbk 05:18 já dizem (sem Play): em TODOS os 17 NPCs medidos o ritmo já é velocidade REAL ÷ (2,6 × escala) (razão 1,00), o rumo no
# platô é reto (0–1 °/s) e a perna e a abertura do passo são iguais em unidades do corpo — Moço (+44 %), Senhor (+30 %) e os empinadores do passeio
# NÃO deslizam por ritmo errado, curva ou velocidade pedida ≠ real. A causa deles não foi achada; este Play só mede de novo, NPC a NPC, com repetição.
# Play (≤ 6 min), passo de jogo fixo (cf=), auxiliares AssetImportWorker encerrados antes do play_on, 11 GB livres:
#   K1/K2/K3 = jogador em 3 velocidades (direção × 0,35, × 0,65 e inteira) + um empinador mandado andar a 8 m (NPCs de perto, Moço e Senhor)
#   KLg = um Morador da cidade a 50 m no quadro      Kc0 / Kc = 3 empinadores correndo 30 m, TravarCorrendo DESLIGADA / LIGADA, passo de 1/240 s
# CORRIDA: medida pelo apoio INTEIRO (o mesmo vértice da sola enquanto está a ≤ 15 mm do chão, 3 quadros ou mais), calibrada no JOGADOR correndo
# ao lado (segue=6): sem a trava igual ao jogador ± 0,05 m/s -> o log diz "desligar TravarCorrendo".
# DECISÕES no log: (E) a constante FICA se o jogador na direção inteira cair abaixo de 0,202 (jbk) sem piorar as outras duas velocidades
# (0,031 e 0,033 no jbk; tolerância 0,03) — senão DESFAZ; (G) repetição do jogador e de cada NPC com 10 platôs ou mais; (b) longe; (F) corrida.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbl] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
caso() { py "$W/jbk_caso.py" "$@" 2>&1 | cut -c1-330; return "${PIPESTATUS[0]}"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbl: andar com a constante medida 2,43, corrida pelo apoio inteiro, repetição por NPC; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
APL="$W/jbn/const/aplicar_vel_andar.py"; APLIQUEI=0
if py "$APL" --conferir 2>&1 | grep -q "^APLICADO"; then log "a constante medida já está em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$APL" 2>&1 | tail -1); log "velocidade natural do andar: ${R:0:200}"; echo "$R" | grep -q "^APLICADO" && APLIQUEI=1 || { log "o aplicador NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_meu() { [ $APLIQUEI = 1 ] && { log "desfaço a constante: $(py "$APL" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
sair() { fechar; if [ -z "$(unity)" ]; then desfazer_meu; soltar; else log "EDITOR AINDA ABERTO — trava mantida, nada desfeito"; fi; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho e PARO"; sair 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — não é deste roteiro (ele não grava em Assets); fecho e PARO"; sair 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=andar jogv=0.35 segue=6 plc socorre cf=240" jb_chave:1 jb_tp:onde jbh_correr:"5 30 Empinador seg=30 tag=t n=3" jbg_chave:"TravarCorrendo=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; sair 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor"
rm -f "$M"/jbn_K[123Lc]*.csv "$M"/jbn_K[123Lc]*.fim "$M"/jbh_correr_K*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="K1=26;K2=20;K3=20;KLg=16;Kc0=30;Kc=30" \
JBN_EXTRAS="K1=jog=andar jogv=0.35 cf=40;K2=jog=andar jogv=0.65 cf=60;K3=jog=andar cf=80;KLg=cf=60;Kc0=cf=240 segue=6 plc socorre;Kc=cf=240 segue=6 plc socorre" \
JBN_PRE="Kc0=jbg_chave TravarCorrendo=0;Kc=jbg_chave TravarCorrendo=1" \
JBN_MANDAR="K1=0.9 14 Empinador seg=26 tag=K1;K2=0.9 14 Empinador seg=20 tag=K2;K3=0.9 14 Empinador seg=20 tag=K3;Kc0=5 30 Empinador seg=30 tag=Kc0 n=3;Kc=5 30 Empinador seg=30 tag=Kc n=3" JBN_LUGARES="K1|752 1.2 38|Empinador
K2|-|Empinador
K3|-|Empinador
KLg|-|Morador da cidade
Kc0|-|Empinador
Kc|-|Empinador" JBN_PERTOS="K1=Empinador;KLg=longe:Morador da cidade;Kc0=Empinador;Kc=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fechar; [ -z "$(unity)" ] || { log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_meu; soltar; exit 3; fi
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbl.txt" K1 K2 K3 KLg Kc0 Kc > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbl.txt — $(sed -n 2,3p "$M/deslize_plato_jbl.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
fora_de() { py "$W/jbq_resumo.py" "$M" "$M/jbl_tmp_$1.txt" "$@" > /dev/null 2>&1 && sed -n 3p "$M/jbl_tmp_$1.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'; }
# ---------------- AUTO-PROVA: a mesma janela do jogador, duas metades
NAOREP=0; J1=$(caso K1 JOGADOR --repete); R1=$?; J2=$(caso K2 JOGADOR --repete); R2=$?; J3=$(caso K3 JOGADOR --repete); R3=$?
log "JOGADOR devagar: $J1"; log "JOGADOR médio: $J2"; log "JOGADOR direção inteira: $J3"
for r in $R1 $R2 $R3; do [ "$r" = 4 ] && NAOREP=1; done
log "Biomecanica de K1+K2+K3 (jogador e NPCs que andavam): fora $(fora_de K1 K2 K3)"
N1=$(caso K1 npc_andar); N2=$(caso K2 npc_andar); N3=$(caso K3 npc_andar); NL=$(caso KLg npc_andar); RL=$?
log "NPCs de perto: $N1"; log "NPCs de perto: $N2"; log "NPCs de perto: $N3"; log "NPCs a 40–60 m: $NL"
C0=$(caso Kc0 npc_correr --inteiro); RC0=$?; C1=$(caso Kc npc_correr --inteiro); F0=$(fora_de Kc0); F0=${F0:-?}
CJ=$(caso Kc0 jog_correr --inteiro); RJ=$?; log "CORRER, a régua — $CJ"
log "REPETIÇÃO POR NPC (10 platôs ou mais), de perto:"; for k in K1 K2 K3; do py "$W/jbk_caso.py" $k npc_andar --por-npc 2>&1 | cut -c1-260 | while IFS= read -r l; do log "   $l"; done; done
for t in Kc0 Kc; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(tr '\n' '|' < "$M/jbh_correr_$t.txt" | cut -c1-420)" || log "corrida $t: SEM RELATÓRIO do jbh_correr (ninguém partiu)"; done
log "CORRER sem a trava: $C0 | Biomecanica fora $F0"; log "CORRER com a trava: $C1"
if [ $NAOREP = 1 ]; then log "MEDIDOR NÃO REPETE: a mesma janela do jogador deu números diferentes nas duas metades (> 0,03 m/s). NADA é decidido por este Play."; else
  if [ "$R1" = 3 ] || [ "$R2" = 3 ] || [ "$R3" = 3 ] || [ "$R1" = 2 ] || [ "$R2" = 2 ] || [ "$R3" = 2 ]; then log "AUTO-PROVA incompleta: alguma velocidade do jogador teve menos de 10 platôs (não deu para dividir em duas medidas) — as decisões abaixo valem só para os casos com 10 platôs ou mais"; else log "MEDIDOR REPETE nas três velocidades do jogador (≤ 0,03 m/s entre as duas metades)"; fi
  # (E) a constante medida: jogador na direção inteira contra o jbk (0,202) e as outras duas velocidades contra 0,031 e 0,033
  D1=$(echo "$J1" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p'); D2=$(echo "$J2" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p'); D3=$(echo "$J3" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p')
  if [ -z "$D1" ] || [ -z "$D2" ] || [ -z "$D3" ] || [ "$R1" -ge 2 ] || [ "$R2" -ge 2 ] || [ "$R3" -ge 2 ]; then log "DECISÃO (E): SEM VEREDITO (alguma velocidade do jogador sem 10 platôs) — a constante medida fica em Assets SEM PROVA, sem commit"
  else V=$(awk -v a="$D1" -v b="$D2" -v c="$D3" 'BEGIN{ if (a > 0.031 + 0.03 || b > 0.033 + 0.03) print "pior_devagar"; else if (c >= 0.202) print "nao_melhorou"; else print "ok" }')
    case "$V" in
      ok) log "DECISÃO (E): a constante medida FICA — jogador: devagar $D1 (era 0,031), médio $D2 (era 0,033), direção inteira $D3 (era 0,202) m/s. Sem commit";;
      nao_melhorou) log "DECISÃO (E): direção inteira NÃO melhorou ($D3 contra 0,202) — DESFAÇO a constante: a causa do +6,9 % não é ela"; desfazer_meu;;
      pior_devagar) log "DECISÃO (E): andando devagar PIOROU ($D1 / $D2 contra 0,031 / 0,033) — DESFAÇO a constante: a razão não é constante entre velocidades"; desfazer_meu;;
    esac; fi
  # (b) longe
  if [ $RL = 1 ]; then log "DECISÃO (b): 40–60 m acima de 0,10 m/s. Comparar na linha de cima com as de perto: pose nova %, na tela % e ritmo; distância à câmera dos medidos: $(sed 1d "$M/jbn_KLg_agora_corpos.csv" 2>/dev/null | awk -F';' '$2 > 30 {printf "%s %.0f m; ", $1, $NF}' | cut -c1-240)"
  elif [ $RL = 0 ]; then log "DECISÃO (b): 40–60 m ≤ 0,10 m/s — nada a corrigir"; else log "DECISÃO (b): SEM VEREDITO a 40–60 m (menos de 10 platôs ou janela não medida)"; fi
  # (c) corrida
  if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO (c): SEM VEREDITO — o jogo em Play não tinha a chave TravarCorrendo"
  elif ! grep -a -q "^CORRERAM [1-9]" "$M/jbh_correr_Kc0.txt" 2>/dev/null; then log "DECISÃO (c): SEM VEREDITO — sem a trava ninguém correu de verdade"
  elif [ "$RJ" -ge 2 ] || [ "$RC0" -ge 2 ]; then log "DECISÃO (F): SEM VEREDITO — menos de 10 apoios de corrida (jogador ou NPC sem a trava)"
  elif [ "$F0" = 0 ] && awk -v a="$(echo "$C0" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p')" -v b="$(echo "$CJ" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p')" 'BEGIN{exit !(a <= b + 0.05)}'; then log "DECISÃO (F): desligar TravarCorrendo — sem a trava o NPC correndo fica igual ao jogador (± 0,05 m/s pelo apoio inteiro) com Biomecanica 0 fora"
  else PC=$(caso Kc0 npc_correr | sed -n "1p"); PC=$(echo "$PC" | sed -n 's/.*pé÷corpo \([-+0-9.]*\) %.*/\1/p'); log "DECISÃO (F): NÃO desligar — sem a trava o NPC corre pior que o jogador (ver as três linhas do CORRER). Pelo platô, o ritmo do correr: pé÷corpo $PC % -> velocidade natural que ele pede = $(awk -v r="$PC" 'BEGIN{printf "%.3f", 2.12 * (1 - r / 100)}') × escala (hoje 2,12 × escala)"
  fi
fi
[ -d "$T/.trava_unity" ] && soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); constante do andar em Assets: $(py "$APL" --conferir 2>&1 | tail -1); nada foi commitado"
