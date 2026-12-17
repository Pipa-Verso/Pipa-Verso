#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — TRAVA DO PÉ DE APOIO dos NPCs, chave desligada × ligada no MESMO Play.  UM Play por editor.  O roteiro NÃO commita.
#   bash tools/pedidos_2026-11-23/p04_npcs/jbg_tudo.sh
# Com a trava do Unity e o editor FECHADO aplica sola_apoio/aplicar_trava_andando.py (PesNoChaoNpc.TravarAndando, padrão false, e TravarCorrendo,
# padrão true), se ainda não estiver em Assets. Se o jogo não compilar no editor, desfaz e para.
# Play (≤ 6 min), medidor corrigido (malha com a escala certa, chão só das camadas de chão), câmera do jogo virada para o alvo em todas as janelas,
# auxiliares AssetImportWorker encerrados antes do play_on, 11 GB livres para entrar:
#   G0a  = TravarAndando DESLIGADA: empinador mandado andar a 8 m; no mesmo lugar andam o Moço e o Senhor com o cachorro (12 s)
#   G0Lg = idem, um Morador da cidade a 50 m no quadro (10 s)            G1a / G1Lg = as mesmas duas janelas com TravarAndando LIGADA
#   G0c  = TravarCorrendo DESLIGADA: empinador mandado correr 40 m retos, câmera lenta 0,25× só na janela, jogador acompanhando de lado a 6 m (32 s)
#   G1c  = o mesmo com TravarCorrendo LIGADA (padrão) + 8 fotos andando e 8 correndo com a câmera PRESA ao NPC, a 4 m, do lado oposto ao jogador (jbh_fotos.cs)
#   A corrida é mandada pelo jbh_correr.cs, que SEGURA a ordem (a Missão trocava por um passeio a 0,8 m/s: Demo/Missao.cs:1012) e grava
#   medidas/jbh_correr_G0c.txt / _G1c.txt com a velocidade real: sem "CORREU" a janela não vale.
#   a cada troca de chave grava medidas/jbg_trava_<janela>.txt (TravaQuadros e TravaCorrecaoMaxMm por NPC, TravaSoltasPelaLei).
# Depois, com o editor FECHADO, a DECISÃO vai escrita no log:
#   - TravarAndando passa a true no arquivo SÓ se, de perto (G1a): 10 platôs ou mais, deslize ≤ 0,10 m/s, não pior que desligada, Biomecanica com
#     0 fora e a sola×chão de quem anda sem piorar (jbg_sola.py). Senão o patch da trava é DESFEITO (se foi este roteiro que aplicou);
#   - TravarCorrendo: só o veredito (o padrão do jogo não muda aqui);
#   - velocidade natural: pé÷corpo com a trava DESLIGADA (G0a/G0c); se o corretor pedir, GRAVA (só NPC) e avisa: a conferência é em OUTRO editor;
#   - guarda de memória derrubou o Play: "SEM MEDIDA POR MEMÓRIA", desfaz o que aplicou (nada fica em Assets sem prova) e sai.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbg] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
fechar() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
COR="$W/jbn/corrigir_pelo_plato.py"; TRV="$W/sola_apoio/aplicar_trava_andando.py"; PES="$S/Avatar/PesNoChaoNpc.cs"
tem_chaves() { grep -q "public static bool TravarAndando" "$PES" && grep -q "public static bool TravarCorrendo" "$PES"; }
[ -e "$TRV" ] || tem_chaves || { log "sem o patch da trava (sola_apoio/aplicar_trava_andando.py) e sem as chaves em Assets — nada feito"; exit 6; }
py "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs ue/rs/jbh_fotos.cs ue/rs/jb_correr.cs ue/rs/jbh_correr.cs ue/rs/jbg_chave.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR_NPCS — $(date '+%d/%m %H:%M') (jbg: trava do pé de apoio dos NPCs, chave desligada × ligada; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
APLIQUEI=0
if tem_chaves; then log "as chaves da trava já estão em Assets — meço como está (não desfaço o que não apliquei)"
else R=$(py "$TRV" 2>&1 | tail -2 | tr '\n' ' '); log "aplicar_trava_andando: ${R:0:300}"; tem_chaves && APLIQUEI=1 || { log "o patch da trava NÃO entrou — PARO sem abrir o editor"; soltar; exit 7; }; fi
desfazer_trava() { [ $APLIQUEI = 1 ] && { log "desfaço o patch da trava: $(py "$TRV" --desfazer 2>&1 | tail -1 | cut -c1-200)"; APLIQUEI=0; }; }
fim_fechado() { fechar; [ -z "$(unity)" ] && return 0; log "EDITOR AINDA ABERTO — trava mantida, nada mais é gravado nem desfeito"; exit 15; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
if grep -a -q -i "UnityLockfile\|another Unity instance\|Multiple Unity instances" "$ELOG" || ! bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False"; then log "EDITOR ABRIU COM ERRO (lockfile/sem resposta) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_trava; soltar; exit 14; fi
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:400}) — fecho, desfaço o que apliquei e PARO"; fim_fechado; desfazer_trava; soltar; exit 9; }
okm=1; for n in jb_npcs:"t 5 1 lim olha=Moço~com~o~cachorro segue=6 ts=0.25" jb_chave:1 jb_tp:onde jbh_fotos:"t andar Empinador" jb_correr:"0.9 14 Empinador" jbh_correr:"5 40 Empinador ts=0.25 seg=30 tag=t" jbg_chave:"TravarAndando=0 TravarCorrendo=1 ler=t"; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '\n' ' ' | cut -c1-400)"; }; done
[ $okm = 0 ] && { log "medidor não compila no editor — fecho, desfaço o que apliquei e solto"; fim_fechado; desfazer_trava; soltar; exit 12; }
log "editor sem error CS; 7 scripts de medida compilam no editor"
rm -f "$M"/jbh_correr_G*.txt "$M"/jbn_G[01]*.csv "$M"/jbn_G[01]*.fim "$M"/jb_seq_G1c_*.txt "$M"/jbg_trava_G*.txt
L0=$(grep -a -c "" "$M/jb.log")
JBN_MATAR_AUX=1 JBN_LIVRE_MIN=11 JBN_SEG=12 JBN_SEM_SOLA=1 JBN_LIM=1 JBN_SO_AGORA=1 JBN_FOTOS=1 JBN_FOTOS_EM=G1c JBN_FOTOS_NOME=Empinador JBN_FOTOS_SCRIPT=jbh_fotos JBN_FOTOS_CORRER="5 40" JBN_MANDAR_SCRIPT=jbh_correr \
JBN_CORRER=Empinador JBN_CORRER_EM=nenhum JBN_SEGS="G0a=12;G0Lg=10;G1a=12;G1Lg=10;G0c=32;G1c=32" JBN_EXTRAS="G0c=ts=0.25 segue=6;G1c=ts=0.25 segue=6" \
JBN_PRE="G0a=jbg_chave TravarAndando=0 TravarCorrendo=1;G0Lg=jbg_chave TravarAndando=0 TravarCorrendo=1;G1a=jbg_chave TravarAndando=1 TravarCorrendo=1 ler=G0Lg;G1Lg=jbg_chave TravarAndando=1 TravarCorrendo=1 ler=G1a;G0c=jbg_chave TravarAndando=0 TravarCorrendo=0 ler=G1Lg;G1c=jbg_chave TravarAndando=0 TravarCorrendo=1" \
JBN_MANDAR="G0a=0.9 14 Empinador seg=12 tag=G0a;G1a=0.9 14 Empinador seg=12 tag=G1a;G0c=5 40 Empinador ts=0.25 seg=32 tag=G0c;G1c=5 40 Empinador ts=0.25 seg=32 tag=G1c" JBN_LUGARES="G0a|752 1.2 38|Empinador
G0Lg|-|Morador da cidade
G1a|-|Empinador
G1Lg|-|Morador da cidade
G0c|-|Empinador
G1c|-|Empinador" JBN_PERTOS="G0a=Empinador;G0Lg=longe:Morador da cidade;G1a=Empinador;G1Lg=longe:Morador da cidade;G0c=Empinador;G1c=Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1; RC=$?
fim_fechado   # daqui em diante o editor está FECHADO: tudo o que se grava ou desfaz em Assets é com ele fechado
novo() { tail -n +"$((L0+1))" "$M/jb.log"; }
if [ $RC = 3 ] || [ $RC = 8 ] || novo | grep -a -q "GUARDA: livre\|ABORTA antes do Play"; then log "SEM MEDIDA POR MEMÓRIA (saída $RC): nada é concluído"; desfazer_trava; soltar; exit 3; fi
if novo | grep -a -q "SEM A CHAVE"; then log "o jogo em Play NÃO tinha a chave ($(novo | grep -a -o 'SEM A CHAVE[^"]*' | head -1)): as janelas mediram o MESMO estado — nada é concluído"; desfazer_trava; soltar; exit 6; fi
py "$W/jbq_resumo.py" "$M" "$M/deslize_plato_jbg.txt" G0a G0Lg G1a G1Lg G0c G1c > /dev/null 2>&1 && log "resumo: medidas/deslize_plato_jbg.txt — $(sed -n 2,3p "$M/deslize_plato_jbg.txt" | tr '\n' ' ' | cut -c1-320)" || log "o resumo falhou (rodar jbq_resumo.py à mão)"
for t in G1a G1Lg; do [ -e "$M/jbg_trava_$t.txt" ] && log "$(head -1 "$M/jbg_trava_$t.txt" | cut -c1-200)"; done
bio_fora() { py "$W/jbq_resumo.py" "$M" "$M/jbg_tmp_$1.txt" "$1" > /dev/null 2>&1 && sed -n 3p "$M/jbg_tmp_$1.txt" | sed -n 's/.*fora \([0-9]*\).*/\1/p'; }
compara() {   # $1 = rótulo; $2 = caso desligada; $3 = caso ligada; $4 = npc_andar|npc_correr (a linha que decide) -> PIOR, RUIM, SEMPL
  local X R; X=$(py "$COR" --piorou "$2" -- "$3" 2>&1); PIOR=$?; R=$(py "$COR" --perto-ruim "$3" 2>&1); RUIM=$?; SEMPL=0; echo "$R" | grep "^$4:" | grep -q "não decide" && SEMPL=1; echo "$R" | grep -q "^$4:" || SEMPL=1
  log "$1 desligada × ligada: $(echo "$X" | tr '\n' '|' | cut -c1-400) || ligada, alvo 0,10 m/s: $(echo "$R" | tr '\n' '|' | cut -c1-300)"; }
# ---------------- TravarAndando: decide pelo de perto (G0a × G1a); o de longe é informado
compara "TravarAndando (perto)" G0a G1a npc_andar; P1=$PIOR; R1=$RUIM; S1=$SEMPL
FORA=$(bio_fora G1a); FORA=${FORA:-?}; SOL=$(py "$W/jbg_sola.py" G0a G1a 2>&1); SOLRC=$?
log "TravarAndando ligada (perto): Biomecanica fora $FORA; $SOL"
compara "TravarAndando (40–60 m)" G0Lg G1Lg npc_andar
if [ $S1 = 0 ] && [ $P1 = 0 ] && [ $R1 = 0 ] && [ "$FORA" = 0 ] && [ $SOLRC = 0 ]; then
  if [ "$(grep -c "public static bool TravarAndando = false;" "$PES")" = 1 ]; then sed -i 's/public static bool TravarAndando = false;/public static bool TravarAndando = true;/' "$PES"
    log "DECISÃO TravarAndando: FICA LIGADA — deslize ≤ 0,10 m/s com 10 platôs ou mais, sem piorar, Biomecanica 0 fora, sola sem piorar. Padrão gravado true em Avatar/PesNoChaoNpc.cs (sem commit; não foi compilado depois da troca do padrão)"
  else log "DECISÃO TravarAndando: os números mandam LIGAR, mas a linha do padrão não está como eu esperava no arquivo — NÃO troquei; ligar à mão"; fi
else log "DECISÃO TravarAndando: NÃO LIGA (menos de 10 platôs: $S1; piorou: $P1; acima de 0,10 m/s: $R1; Biomecanica fora: $FORA; sola: saída $SOLRC, 1 = piorou, 2 = sem dados)"; desfazer_trava; [ $APLIQUEI = 0 ] && tem_chaves && log "o patch da trava já estava em Assets antes deste roteiro: NÃO desfiz (decisão de quem aplicou)"; fi
# ---------------- TravarCorrendo: só o veredito
for t in G0c G1c; do [ -e "$M/jbh_correr_$t.txt" ] && log "corrida $t: $(cut -c1-260 "$M/jbh_correr_$t.txt")" || log "corrida $t: SEM RELATÓRIO do jbh_correr (ninguém partiu)"; done
compara "TravarCorrendo" G0c G1c npc_correr
if [ $SEMPL = 1 ]; then log "VEREDITO TravarCorrendo: SEM VEREDITO (menos de 10 platôs com ela ligada)"; elif [ $PIOR = 1 ]; then log "VEREDITO TravarCorrendo: ligada é PIOR que desligada — rever com o agente da sola (o padrão não foi mudado)"; else log "VEREDITO TravarCorrendo: ligada não é pior (acima de 0,10 m/s com ela: $RUIM); Biomecanica fora $(bio_fora G1c)"; fi
# ---------------- velocidade natural, com a trava DESLIGADA (com ela o pé÷corpo não diz nada)
G=$(py "$COR" --so-npc --sem-teto G0a G0c 2>&1); log "velocidade natural pelo medidor corrigido (trava desligada): $(echo "$G" | tr '\n' '|' | cut -c1-700)"
echo "$G" | grep -q "^GRAVADO" && log "ATENÇÃO: velocidade natural GRAVADA em Personagem.cs SEM CONFERÊNCIA (um Play por editor): conferir em OUTRO editor; desfazer = python -I jbn/corrigir_pelo_plato.py --desfazer"
for g in andar correr; do [ -e "$M/jb_seq_G1c_$g.txt" ] && log "fotos $g: $(grep -a RESULTADO "$M/jb_seq_G1c_$g.txt" | cut -c1-220)" || log "fotos $g: SEM SEQUÊNCIA"; done
soltar
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); em Assets agora: $(grep -o 'public static bool TravarAndando = [a-z]*' "$PES" || echo 'sem a chave TravarAndando'); nada foi commitado"
