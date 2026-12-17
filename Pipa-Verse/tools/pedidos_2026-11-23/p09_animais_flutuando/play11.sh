#!/bin/bash
# P09 — Play 11 (coordenador 26/11): rodar SÓ quando chamado, com as travas pegas à mão (dono "P09 — Play 11 — hora"); SEM laço.
# Um editor; até 3 rodadas de Play no MESMO editor (sai do Play, corrige, recompila, mede de novo). Por setor: Vila (cães de rua, gatos,
# galinhas, Cachorro_Mandado solto e na Escada_1461), casa da Dona Cida (gato da diária pelo NOME, cão que persegue), lago (capivara),
# Praça do Vento (cão do dono, Cachorro do Campão). Régua do Eduardo: pata de apoio −1…+8 mm NA MALHA — o censo agora mede também contra
# a MALHA DESENHADA do chão (linhas VISUAL; foto q10_galinha.png: galinha no ar com +2 mm contra o colisor) e o juiz usa a VISUAL.
#  Rodada 1: C + S2 (não para em degrau) + G2 (galinha fora de borda) + T (BaixarParado no Demo.Cachorro).
#  Rodadas 2 e 3: para cada bicho fora com a folga toda de um lado (faixa ≤ 9 mm), O = deslocamento medido só para ELE (aplicar_o.py:
#  galinhas G, cachorros D, gato da diária C, cães de rua R, cão do dono P), levando o meio da faixa a +3,5 mm.
#  Fim: desfaz (na ordem certa, o último aplicado no mesmo arquivo sai primeiro) o que continuar fora; fecha; QualitySettings; commit; solta.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play11"; mkdir -p "$E"; LOG="$W/medidas/play11.log"; M="$W/medidas"
dentro() { [ -n "$1" ] && awk -v a="$1" 'BEGIN{split(a,p," "); exit !(p[1] <= 0.008 && p[2] >= -0.001)}'; }
soltar() { rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas"; }
unity_aberto() { tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi "unity.exe"; }
P() { (cd "$W"; python -I "$@") | tee -a "$LOG"; }
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null && grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "travas não estão com o P09 — nada feito"; exit 1; }
foto2p() { local nome="$1"; feito "foto_$nome" && return 0; cortou && return 1   # zoom nas patas, câmera quase no chão
  for d in 0.6 0.8 1.0; do rs fechar_dialogo.cs 40 >/dev/null; local r; r=$(arg p09_censo "foto2 $nome $2 $3 $d pes" 30); sleep 5; log "foto $nome ($d m, patas): $r"
    echo "$r" | grep -q "patas=sim" && [ -s "$FOTOS/$nome.png" ] && { marca "foto_$nome"; return 0; }; done
  log "foto $nome FORA da regra (patas fora do quadro nas 3 distâncias)"; }
# folga por tipo: a da MALHA DESENHADA (VISUAL) quando houver, senão a do colisor — "máx mín"
pv() { local t="$1"; shift; local v; v=$(cat "$@" 2>/dev/null | awk -F'|' -v t="VISUAL $t " '$1==t {gsub(/,/,"."); if(!s||$3+0>mx)mx=$3+0; if(!s||$4+0<mn)mn=$4+0; s=1} END{if(s) printf "%.3f %.3f", mx, mn}')
  [ -n "$v" ] && echo "$v" || pior "$@" "$t"; }
mata_ociosos() { powershell -NoProfile -Command "Get-Process VBCSCompiler -ErrorAction SilentlyContinue | Stop-Process -Force; Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -like '*VBCSCompiler*') -or \$_.Name -like 'Unity.ILPP.Runner*' -or (\$_.Name -eq 'Unity.exe' -and \$_.CommandLine -like '*AssetImportWorker*') } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }" >/dev/null 2>&1; }
entrar_orig=$(declare -f entrar | sed "1s/entrar/entrar_base/"); eval "$entrar_orig"
memo() { powershell -NoProfile -ExecutionPolicy Bypass -File "$W/memo.ps1" | tr -d "\r"; }
entrar() { mata_ociosos; sleep 8; log "memória depois de encerrar ociosos: $(memo)"; log "liberar editor: $(rs p09_liberar.cs 60)"; sleep 5; log "memória logo antes do play_on: $(memo)"; local l; l=$(livre); awk "BEGIN{exit !($l >= 10)}" || { log "ABORTA: livre $l GB < 10 logo antes do play_on"; return 1; }; entrar_base; }   # coordenador 26/11 06:0x: 10 GB
reiniciar_orig=$(declare -f reiniciar | sed "1s/reiniciar/reiniciar_base/"); eval "$reiniciar_orig"
reiniciar() { mata_ociosos; fechar_editor; local l k   # coordenador: ≥ 20 GB livres ANTES de abrir; senão não abre (encerra ociosos, espera, confere de novo; aborta)
  local ok=0; for k in 1 2 3; do l=$(livre); awk "BEGIN{exit !($l >= 20)}" && { ok=1; break; }; log "livre $l GB < 20 antes de abrir o editor — encerro ociosos e espero 30 s ($k/3)"; mata_ociosos; sleep 30; done
  [ $ok = 1 ] || { log "ABORTA: livre $l GB < 20 antes de abrir o editor — não abro"; return 1; }   # 26/11 07:20: a 2ª leitura (19,98) abortava depois da 1ª ter dado ≥ 20
  reiniciar_base; }   # ≥ 20 GB ANTES de abrir (VBCSCompiler encerrado)
apoio() { grep -o "PATA DE APOIO.*" "$M/$1.txt" 2>/dev/null | grep -o "máx -\?[0-9,.]* mín -\?[0-9,.]*" | tr ',' '.' | awk '{print $2, $4}'; }   # "máx mín" da pata de apoio no rastro

medir() {   # medir <prefixo>: um Play, setor por setor; aborto por memória = fecha, reabre e repete a mesma rodada (até 2x)
  local R="$1" k
  [ -e "$T/.PARAR_MEMORIA" ] && { log "PARAR_MEMORIA: não entro"; return 1; }
  entrar || { vigia_desliga; rs parar_play.cs 30 >/dev/null; log "rodada $R: não entrou no Play (uma tentativa só, ordem do coordenador) — devolvo e saio"; return 1; }
  if pronto 36 4 5 "Vila"; then
    censo ${R}_vila 15 30 90 sem_esperar; rastro ${R}_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok ${R}_vila
    arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro ${R}_mandado_escada cachorro_missao 0 30
    arg p09_censo "hora 12" 30 >/dev/null; foto2 ${R}_mandado cachorro_missao 0; foto2p ${R}_mandado_pes cachorro_missao 0
    foto2 ${R}_galinha galinha -1; foto2p ${R}_galinha_pes galinha -1; foto2p ${R}_gato_pes gato -1; foto2p ${R}_cao_rua_pes cao_rua -1
  fi
  if pronto -31.8 0.5 50 "casa da Dona Cida"; then
    arg p09_censo "hora 12" 30 >/dev/null; arg p09_censo "teste_gato -31.8 0.5 47" 40 | tee -a "$LOG"; sleep 3; censo ${R}_gato_foge 12 20 25
    foto2 ${R}_gato_diaria gato_missao 0; foto2p ${R}_gato_diaria_pes gato_missao 0
    arg p09_censo "teste_gato pegar" 40 >/dev/null; arg p09_censo "jogador ${R}_jog_gato 1 0 andar 10" 40 >/dev/null; censo ${R}_gato_segue 12 12 25
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador ${R}_jog_cao -1 0 correr 12" 40 >/dev/null; censo ${R}_cao_atras 12 14 30
  fi
  local cp; cp=$(arg p09_censo "lista mata_Capivara" 30 | grep -o "Capivara[^ ]* -\?[0-9.,]* -\?[0-9.,]* -\?[0-9.,]*" | head -1); log "capivara: $cp"
  set -- $cp
  if [ $# -ge 4 ] && pronto "$(awk -v a="$(echo $2 | tr , .)" 'BEGIN{print a+3}')" "$(echo $3 | tr , .)" "$(echo $4 | tr , .)" "capivara"; then
    censo ${R}_capivara 12 20 25; foto2 ${R}_capivara mata_Capivara 0; foto2p ${R}_capivara_pes mata_Capivara 0; fi
  if pronto 771 5 40 "Praça do Vento"; then censo ${R}_praca 12 30 60; foto2p ${R}_campao_pes cachorro_missao -1; foto2p ${R}_cao_dono_pes cao_do_dono -1
    if feito TETO; then for v in 2.4 3.6; do arg p09_censo "teto_cao_dono $v" 30 | tee -a "$LOG"; rastro ${R}_cao_dono_teto${v/./} cao_do_dono 0 15; done; arg p09_censo "teto_cao_dono 3.6" 30 >/dev/null; fi
  fi
  sair
}
julgar() {  # julgar <prefixo>   (copia as medidas da rodada com data ANTES de ler)
  mkdir -p "$M/copias_$(date +%d-%m)"; cp "$M/$1"_*.txt "$M/copias_$(date +%d-%m)/" 2>/dev/null; for f in "$M/copias_$(date +%d-%m)/$1"_*.txt; do [ -e "$f" ] && mv "$f" "${f%.txt}_$(date +%H%M).txt"; done   # J_<chave> = "sim" ou o motivo; F_<chave> = "máx mín" medidos
  local R="$1" f
  F_G=$(pv galinha "$M/${R}_vila.txt" "$M/${R}_gato_foge.txt" "$M/${R}_gato_segue.txt" "$M/${R}_cao_atras.txt")
  F_R=$(pv cao_rua "$M/${R}_vila.txt" "$M/${R}_gato_foge.txt" "$M/${R}_gato_segue.txt")
  F_C=$(pv gato_missao "$M/${R}_gato_foge.txt" "$M/${R}_gato_segue.txt" "$M/${R}_cao_atras.txt" "$M/${R}_capivara.txt")
  F_P=$(pv cao_do_dono "$M/${R}_praca.txt"); F_CAMPAO=$(pv cachorro_missao "$M/${R}_praca.txt")
  F_D=$(apoio ${R}_mandado_livre); F_ESC=$(apoio ${R}_mandado_escada)
  F_CAMPAO=$(pv cachorro_missao "$M/${R}_praca.txt")
  [ -n "$F_CAMPAO" ] && F_D=$(awk -v a="${F_D:-$F_CAMPAO}" -v b="$F_CAMPAO" 'BEGIN{split(a,x," "); split(b,y," "); printf "%.3f %.3f", (x[1]>y[1]?x[1]:y[1]), (x[2]<y[2]?x[2]:y[2])}')   # os dois Demo.Cachorro juntos
  F_GATO=$(pv gato "$M/${R}_vila.txt"); F_CAP=$(pv mata_Capivara "$M/${R}_capivara.txt"); F_B="$F_CAP"; F_ATRAS=$(pv cao_atras "$M/${R}_cao_atras.txt")
  # 26/11: rodada sem medida (aborto por memória, setor que não carregou) NÃO apaga o que uma rodada válida já mediu
  for k in G R C P D B GATO CAP ATRAS; do eval "v=\${F_$k:-}"; if [ -z "$v" ]; then eval "J_$k=\${J_$k:-'SEM MEDIDA'}"; elif dentro "$v"; then eval "J_$k=sim"; else eval "J_$k='nao ($v)'"; fi; done
  # escada (S2): nenhum quadro parado sobre degrau nos últimos 2/3 + pata de apoio na régua
  J_S=${J_S:-"SEM MEDIDA"}; f="$M/${R}_mandado_escada.txt"
  if [ -s "$f" ] && head -1 "$f" | grep -q "Cachorro_Mandado"; then
    local n ini pd; n=$(grep -c "^  " "$f"); ini=$(( n / 3 ))
    pd=$(grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '{ if ($3 ~ /vel 0,[01]/ && $0 ~ /chão [-0-9,]* Escada/) c++ } END{print c+0}')
    # 26/11 (CQ): a pata de apoio na escada fora de −1…+8 mm em QUALQUER quadro reprova (lei: contato em todo quadro)
    local nfe; nfe=$(grep -o "fora de −1…+8 mm: [0-9]*" "$f" | grep -o "[0-9]*$")
    [ "$pd" = 0 ] && [ "${nfe:-1}" = 0 ] && J_S=sim || J_S="nao (parado em degrau $pd; pata de apoio fora em ${nfe:-?} quadros: ${F_ESC:-?})"
    ESCADA_APOIO="${F_ESC:-?} ($(grep -o "fora de −1…+8 mm: [0-9]*" "$f" | grep -o "[0-9]*$") de $(grep -o "PATA DE APOIO[^:]*: [0-9]*" "$f" | grep -o "[0-9]*$") quadros fora)"
  fi
  local nj=0 x; for f in "$M"/${R}_*.txt; do x=$(grep -o "JUNTAS fora da faixa: [0-9]*" "$f" | grep -o "[0-9]*$"); nj=$(( nj + ${x:-0} )); done
  log "[$R] JUIZ (régua −1…+8 mm, colisor do chão; a grama vista não é legível no Play): galinhas=$J_G | cães de rua=$J_R | gato=$J_GATO | gato da diária=$J_C | cão que persegue=$J_ATRAS | cão do dono=$J_P | cachorros (pata de apoio)=$J_D | escada=$J_S (pata de apoio na escada: ${ESCADA_APOIO:-?}) | capivara=$J_CAP | juntas fora=$nj"
}
corrigir() {  # deslocamento medido só para quem está fora com a folga toda de um lado; 0 = nada a corrigir
  local feitas=0 k v d
  for k in G D C R P B; do
    ko=$k; [ $k = D ] && ko=DA
    eval "j=\${J_$k:-}; v=\${F_$k:-}"; case "$j" in nao*) ;; *) continue ;; esac; [ -n "$v" ] || continue
    d=$(awk -v a="$v" 'BEGIN{split(a,p," "); if (p[1]-p[2] > 0.0091) print "x"; else printf "%.4f", 0.0035-(p[1]+p[2])/2}')
    [ "$d" = x ] && { log "  $k: faixa $v maior que a régua — deslocamento não resolve"; continue; }
    eval "o=\${O_$k:-0}"; n=$(awk -v a="$o" -v b="$d" 'BEGIN{printf "%.4f", a+b}'); eval "O_$k=$n"
    feito OA || { P aplicar_o.py A | grep -q "gravado\|já aplicado" && marca OA; }
    P aplicar_o.py $ko $n | grep -q "gravado" && { marca O$ko; feitas=$((feitas+1)); log "  O/$k: deslocamento $n m (medido $v)"; }
  done
  [ $feitas -gt 0 ]
}

# ------------------------------------------------------------------ roteiro
log "trava pega (Play 11)"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if unity_aberto; then rs so_play.cs 20 | grep -q "play=False" || { log "ABORTA: editor em Play"; soltar; exit 1; }; fi
mem_ok=0; for k in 1 2 3; do l=$(livre); awk "BEGIN{exit !($l >= 20)}" && { mem_ok=1; break; }; log "livre $l GB < 20 antes de aplicar — encerro ociosos e espero 30 s ($k/3)"; mata_ociosos; sleep 30; done
[ $mem_ok = 1 ] || { log "ABORTA: livre $l GB < 20 — nada aplicado"; soltar; exit 1; }
aplica_C && marca C
git -C "$REPO" checkout -- tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Diarias tools/pedidos_2026-11-23/p09_animais_flutuando/novo/Scripts/Perseguicao 2>/dev/null
P aplicar_g2.py | grep -q "gravado" && marca G2
for k in A A2; do P aplicar_t.py $k | grep -q "gravado" && marca T$k; done   # A2 = Demo.Cachorro: BaixarParado + InclinacaoMax 40 pelo ApoioNoChao (Cachorro.cs aprovado intocado)
# rodada 1 já com o deslocamento MEDIDO em q11r1 (26/11 02:53): capivara 0…+9 mm → −1,0 mm; Demo.Cachorro (mandado 0/0 ∪ Campão 0/−3) → +5,0 mm
O_B=-0.0010; O_D=0.0050
P aplicar_o.py A | grep -q "gravado\|já aplicado" && marca OA
P aplicar_teto.py | grep -q "gravado" && marca TETO   # CaoDoDono: teto 2,4 × 3,6 medido no mesmo Play (a mudança de 23/11 entrou em a6bca27b6 sem medida)
P aplicar_o.py B $O_B | grep -q "gravado" && marca OB
P aplicar_o.py DA $O_D | grep -q "gravado" && marca ODA
log "aplicadas: $(ls "$E" | tr '\n' ' ')"
desfazer_tudo() { feito TETO && P aplicar_teto.py --fica36; for k in DA C G R P B; do feito O$k && P aplicar_o.py --desfazer $k; done; feito OA && P aplicar_o.py --desfazer A
  feito TA2 && P aplicar_t.py --desfazer A2; feito TA && P aplicar_t.py --desfazer A; P aplicar_g2.py --desfazer; desfaz_C; }
if unity_aberto && rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor aberto: compila nele"; else reiniciar || { log "editor não abriu: devolvo tudo"; fechar_editor; desfazer_tudo; qs; soltar; exit 1; }; fi
compilar || { log "erro de compilação: desfaço tudo"; desfazer_tudo; compilar; fechar_editor; qs; soltar; exit 1; }
RODADA=1; medir q11r1 || log "rodada 1 não mediu: tudo volta"; julgar q11r1
while [ $RODADA -lt 2 ] && corrigir; do
  RODADA=$((RODADA+1)); fora_do_play || break
  reiniciar || break   # 26/11: editor novo a cada rodada (a rodada 2 de 03:06 abortou com 8,51 GB livres no mesmo editor)
  compilar || { log "erro de compilação na rodada $RODADA: as O saem"; for k in D C G R P; do feito O$k && { P aplicar_o.py --desfazer $k; rm -f "$E/O$k.ok"; }; done; feito OA && { P aplicar_o.py --desfazer A; rm -f "$E/OA.ok"; }; compilar; break; }
  medir q11r$RODADA || { log "rodada $RODADA não mediu: fica a medida da rodada anterior"; break; }; julgar q11r$RODADA
done
# ------------------------------------------------------------------ desfazer o que continua fora (o último aplicado no mesmo arquivo sai primeiro)
DES=""
for k in G D C R P B; do eval "j=\${J_$k:-}"; ko=$k; [ $k = D ] && ko=DA; [ "$j" != sim ] && feito O$ko && DES="$DES O$ko"; done
{ [ "$J_D" != sim ] || [ "$J_S" != sim ]; } && feito TA2 && DES="$DES TA2"
[ "$J_G" != sim ] && feito G2 && DES="$DES G2"
[ "$J_C" != sim ] && feito C && DES="$DES C"
if [ -n "$DES" ]; then fora_do_play && {
  for k in ODA OC OG OR OP OB TA2 G2 C; do case " $DES " in *" $k "*) case $k in O*) P aplicar_o.py --desfazer ${k#O} ;; TA2) P aplicar_t.py --desfazer A2 ;; G2) P aplicar_g2.py --desfazer ;; C) desfaz_C ;; esac; rm -f "$E/$k.ok" ;; esac; done
  feito ODA || feito OC || feito OG || feito OR || feito OP || feito OB || { feito OA && { P aplicar_o.py --desfazer A; rm -f "$E/OA.ok"; }; }
  feito TA2 || { feito TA && { P aplicar_t.py --desfazer A; rm -f "$E/TA.ok"; }; }
  compilar; }; fi
if feito TETO; then
  d24=""; d36=""; for r in $(seq $RODADA -1 1); do f24="$M/q11r${r}_cao_dono_teto24.txt"; f36="$M/q11r${r}_cao_dono_teto36.txt"
    [ -s "$f24" ] && [ -s "$f36" ] && { d24=$(grep -o "mediana [0-9,.]*" "$f24" | grep -o "[0-9,.]*$" | tr , .); d36=$(grep -o "mediana [0-9,.]*" "$f36" | grep -o "[0-9,.]*$" | tr , .); break; }; done
  log "cão do dono — deslize da pata de apoio (mediana m/s): teto 2,4 = ${d24:-sem medida} | teto 3,6 = ${d36:-sem medida}"
  fora_do_play && if [ -n "$d36" ] && [ -n "$d24" ] && awk "BEGIN{exit !($d36 <= $d24)}"; then P aplicar_teto.py --fica36; log "fica o teto 3,6 (versão de 23/11)"; else P aplicar_teto.py --volta24; log "volta o teto 2,4 (antes de a6bca27b6): 3,6 não foi melhor ou sem medida"; fi
  rm -f "$E/TETO.ok"; compilar
fi
log "rodadas: $RODADA | desfeitas:${DES:- nenhuma} | ficam: $(ls "$E" | grep -v "^foto_\|^q11\|CORTOU" | tr '\n' ' ')"
fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; $(( ($(date +%s) - T0) / 60 )) min"
( cd "$REPO"; Pp="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$Pp/medidas" "$Pp/estado_play11" "$Pp/play11.sh" "$Pp/aplicar_o.py" "$Pp/aplicar_s.py" "$Pp/aplicar_g2.py" "$Pp/aplicar_t.py" "$Pp/antes" "$Pp/o_aplicado.json" "$Pp/s_aplicado.json" "$Pp/g2_aplicado.json" "$Pp/t_aplicado.json" "$Pp/bichos_extra_aplicado.json"
     "$S/Mundo/ApoioNoChao.cs" "$S/Demo/Cachorro.cs" "$S/Animais/GalinhasMundo.cs" "$S/Animais/AnimaisCidade.cs" "$S/Mundo/PovoarArena/CaoDoDono.cs" "$S/Animais/BichoMata.cs" "$Pp/aplicar_teto.py" "$S/Diarias/GatoMissao.cs" "$S/Perseguicao/CaoAtras.cs" "tools/ue/rs/p09_censo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}" 2>/dev/null; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): Play 11 — $RODADA rodada(s) no mesmo editor, régua −1…+8 na malha desenhada; desfeitas:${DES:- nenhuma}

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
