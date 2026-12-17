#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — MEDIDOR DETERMINÍSTICO com auto-prova de repetição.  UM Play.  O roteiro NÃO grava nada em Assets nem commita.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbk_tudo.sh
# Por que o mesmo andar deu de 0,07 a 0,44 m/s: o editor desenha ~20 quadros/s e, sem câmera lenta, o passo de jogo é ~49 ms por quadro. O "platô"
# de 3 amostras cobria então o apoio INTEIRO (pouso e rolamento do pé): o vértice anda ~35–50 mm por platô seja qual for a velocidade
# (jbj: 0,092 × 0,368 s = 34 mm; 0,174 × 0,216 s = 38 mm; 0,444 × 0,115 s = 51 mm) e o número sobe quando o apoio encurta. O 0,068 do jbi eram 5 platôs
# a 92 ms por quadro, com o jogador fora do Campão (x −20, z 70). Agora o passo de jogo é FIXO (jb_npcs cf=<n>: Time.captureFramerate, 1/n s por
# quadro), sem timeScale; apoio pela MALHA da sola com o chão sob o vértice; platô de 3 amostras (andar) ou 2 (correr); o mesmo para jogador e NPC.
# Play (≤ 6 min), auxiliares AssetImportWorker encerrados antes do play_on, 11 GB livres:
#   K1 = jogador a ~0,8 m/s (direção × 0,35), passo 1/40 s (26 s)   K2 = ~1,5 m/s (× 0,65), 1/60 s (20 s)   K3 = direção inteira, 1/80 s (20 s)
#        nas três um empinador é mandado andar a 8 m (ordem segurada): são também as janelas dos NPCs de PERTO
#   KLg = um Morador da cidade a 50 m no quadro, 1/60 s (16 s)
#   Kc0 = 3 empinadores correndo 30 m retos, TravarCorrendo DESLIGADA pela chave, passo 1/120 s (30 s)     Kc = o mesmo com ela LIGADA
# AUTO-PROVA: os platôs do jogador de cada janela são divididos em duas metades na ordem em que foram medidos (a mesma janela medida duas vezes
# seguidas); diferença > 0,03 m/s em qualquer velocidade = "MEDIDOR NÃO REPETE" e NADA é decidido.
# DECISÕES no log (o roteiro não mexe em nada): (a) jogador na direção inteira acima de 0,14 m/s (o pior de antes do 7d4f12aa4) -> manda reverter o
# piso; (b) 40–60 m acima de 0,10 -> o que difere do de perto (pose nova %, na tela %, distância); (c) corrida sem a trava ≤ 0,10 com 0 fora ->
# desligar TravarCorrendo; senão a velocidade natural que o correr pede (2,12 × (1 − pé÷corpo)).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbk] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
caso() { py "$W/jbk_caso.py" "$@" 2>&1 | cut -c1-330; return "${PIPESTATUS[0]}"; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbk: medidor determinístico, jogador em 3 velocidades, perto, longe, 3 corredores; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
sair() { fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho e PARO"; sair 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — não é deste roteiro (ele não grava em Assets); fecho e PARO"; sair 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Empinador jog=andar jogv=0.35 segue=6 plc socorre cf=120" jb_chave:1 jb_tp:onde jbh_correr:"5 30 Empinador seg=30 tag=t n=3" jbg_chave:"TravarCorrendo=1"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho e solto sem mexer em nada"; sair 12; }
log "editor sem error CS; 5 scripts de medida compilam no editor"
rm -f "$M"/jbn_K[123Lc]*.csv "$M"/jbn_K[123Lc]*.fim "$M"/jbh_correr_K*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_MANDAR_SCRIPT=jbh_correr JBN_SEGS="K1=26;K2=20;K3=20;KLg=16;Kc0=30;Kc=30" \
JBN_EXTRAS="K1=jog=andar jogv=0.35 cf=40;K2=jog=andar jogv=0.65 cf=60;K3=jog=andar cf=80;KLg=cf=60;Kc0=cf=120 segue=6 plc socorre;Kc=cf=120 segue=6 plc socorre" \
JBN_PRE="Kc0=jbg_chave TravarCorrendo=0;Kc=jbg_chave TravarCorrendo=1" \
JBN_MANDAR="K1=0.9 14 Empinador seg=26 tag=K1;K2=0.9 14 Empinador seg=20 tag=K2;K3=0.9 14 Empinador seg=20 tag=K3;Kc0=5 30 Empinador seg=30 tag=Kc0 n=3;Kc=5 30 Empinador seg=30 tag=Kc n=3" JBN_LUGARES="K1|752 1.2 38|Empinador
K2|-|Empinador
K3|-|Empinador
KLg|-|Morador da cidade
Kc0|-|Empinador
Kc|-|Empinador" JBN_PERTOS="K1=Empinador;KLg=longe:Morador da cidade;Kc0=Empinador;Kc=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fechar; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído; nada foi alterado"; exit 3; fi
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbk.txt" K1 K2 K3 KLg Kc0 Kc > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbk.txt — $(sed -n 2,3p "$M/deslize_plato_jbk.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
fora_de() { py "$W/jbq_resumo.py" "$M" "$M/jbk_tmp_$1.txt" "$@" > /dev/null 2>&1 && sed -n 3p "$M/jbk_tmp_$1.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'; }
# ---------------- AUTO-PROVA: a mesma janela do jogador, duas metades
NAOREP=0; J1=$(caso K1 JOGADOR --repete); R1=$?; J2=$(caso K2 JOGADOR --repete); R2=$?; J3=$(caso K3 JOGADOR --repete); R3=$?
log "JOGADOR devagar: $J1"; log "JOGADOR médio: $J2"; log "JOGADOR direção inteira: $J3"
for r in $R1 $R2 $R3; do [ "$r" = 4 ] && NAOREP=1; done
log "Biomecanica de K1+K2+K3 (jogador e NPCs que andavam): fora $(fora_de K1 K2 K3)"
N1=$(caso K1 npc_andar); N2=$(caso K2 npc_andar); N3=$(caso K3 npc_andar); NL=$(caso KLg npc_andar); RL=$?
log "NPCs de perto: $N1"; log "NPCs de perto: $N2"; log "NPCs de perto: $N3"; log "NPCs a 40–60 m: $NL"
C0=$(caso Kc0 npc_correr); RC0=$?; C1=$(caso Kc npc_correr); F0=$(fora_de Kc0); F0=${F0:-?}
for t in Kc0 Kc; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(tr '\n' '|' < "$M/jbh_correr_$t.txt" | cut -c1-420)" || log "corrida $t: SEM RELATÓRIO do jbh_correr (ninguém partiu)"; done
log "CORRER sem a trava: $C0 | Biomecanica fora $F0"; log "CORRER com a trava: $C1"
if [ $NAOREP = 1 ]; then log "MEDIDOR NÃO REPETE: a mesma janela do jogador deu números diferentes nas duas metades (> 0,03 m/s). NADA é decidido por este Play."; else
  if [ "$R1" = 3 ] || [ "$R2" = 3 ] || [ "$R3" = 3 ] || [ "$R1" = 2 ] || [ "$R2" = 2 ] || [ "$R3" = 2 ]; then log "AUTO-PROVA incompleta: alguma velocidade do jogador teve menos de 10 platôs (não deu para dividir em duas medidas) — as decisões abaixo valem só para os casos com 10 platôs ou mais"; else log "MEDIDOR REPETE nas três velocidades do jogador (≤ 0,03 m/s entre as duas metades)"; fi
  # (a) jogador na direção inteira
  D3=$(echo "$J3" | sed -n 's/.*deslize \([0-9.]*\) m\/s.*/\1/p'); RT=$(echo "$J3" | sed -n 's/.*ritmo \([0-9.]*\);.*/\1/p')
  if [ "$R3" = 0 ] || [ "$R3" = 1 ]; then awk -v d="$D3" 'BEGIN{exit !(d > 0.14)}' && log "DECISÃO (a): jogador na direção inteira desliza $D3 m/s, acima do pior de antes do 7d4f12aa4 (0,14) — REVERTER o piso do jogador. Atenção: com ritmo $RT o piso (0,08 no lugar de 0,6) não age nessa velocidade; conferir se a causa é outra antes de reverter." || log "DECISÃO (a): jogador na direção inteira desliza $D3 m/s (≤ 0,14, o pior de antes) — o piso do jogador FICA"; else log "DECISÃO (a): SEM VEREDITO (menos de 10 platôs do jogador na direção inteira)"; fi
  # (b) longe
  if [ $RL = 1 ]; then log "DECISÃO (b): 40–60 m acima de 0,10 m/s. Comparar na linha de cima com as de perto: pose nova %, na tela % e ritmo; distância à câmera dos medidos: $(sed 1d "$M/jbn_KLg_agora_corpos.csv" 2>/dev/null | awk -F';' '$2 > 30 {printf "%s %.0f m; ", $1, $NF}' | cut -c1-240)"
  elif [ $RL = 0 ]; then log "DECISÃO (b): 40–60 m ≤ 0,10 m/s — nada a corrigir"; else log "DECISÃO (b): SEM VEREDITO a 40–60 m (menos de 10 platôs ou janela não medida)"; fi
  # (c) corrida
  if novo | grep -a -q "SEM A CHAVE"; then log "DECISÃO (c): SEM VEREDITO — o jogo em Play não tinha a chave TravarCorrendo"
  elif ! grep -a -q "^CORRERAM [1-9]" "$M/jbh_correr_Kc0.txt" 2>/dev/null; then log "DECISÃO (c): SEM VEREDITO — sem a trava ninguém correu de verdade"
  elif [ $RC0 = 0 ] && [ "$F0" = 0 ]; then log "DECISÃO (c): desligar TravarCorrendo — sem a trava o correr dá ≤ 0,10 m/s com 10 platôs ou mais e Biomecanica 0 fora"
  elif [ $RC0 = 1 ]; then PC=$(echo "$C0" | sed -n 's/.*pé÷corpo \([-+0-9.]*\) %.*/\1/p'); log "DECISÃO (c): NÃO desligar — sem a trava o correr passa de 0,10 m/s. Ritmo do correr: pé÷corpo $PC % -> velocidade natural que ele pede = $(awk -v r="$PC" 'BEGIN{printf "%.3f", 2.12 * (1 - r / 100)}') × escala (hoje 2,12 × escala)"
  else log "DECISÃO (c): SEM VEREDITO — menos de 10 platôs de corrida sem a trava (Biomecanica fora $F0)"; fi
fi
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); nada foi gravado em Assets nem commitado por este roteiro"
