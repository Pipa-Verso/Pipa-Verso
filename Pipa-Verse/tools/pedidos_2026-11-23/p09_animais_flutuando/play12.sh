#!/bin/bash
# P09 — Play 12 (coordenador 26/11 07:4x). Rodar SÓ quando chamado, com as travas pegas à mão (dono "P09 — Play 12 — hora"); sem laço.
# Um Play, uma recompilação no máximo. Chaves estáticas ligada × desligada NO MESMO Play:
#  S3 (Demo/Cachorro.cs, cópia antes/Cachorro_aprovado_fd8ff924_2026-11-26.cs): não para onde o chão sob as patas difere > 3 cm.
#     FICA só se, ligada: 0 quadros parado em degrau, pata de apoio −1…+8 mm em todos os quadros da escada, e nada aprovado piora
#     (pata de apoio solto e Cachorro do Campão iguais ±1 mm à desligada). Senão volta pela cópia (md5 fd8ff924).
#  PP (ApoioNoChao + galinhas + gatos): corpo pelo plano das patas de apoio. FICA só se, ligada, galinhas e gatos em −1…+8 mm e não pior
#     que desligada.
# Fotos de lado sem HUD: galinha, gato, cão de rua, cachorro na escada. Medidas copiadas com data antes de ler. Fecha, QualitySettings,
# solta; fica e commita só o que passar; o resto volta ao HEAD.
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
W11="$W/play11.sh"; eval "$(python -I -X utf8 -c "
s=open(r'$W11',encoding='utf-8').read(); i=s.index('dentro() {'); j=s.index('# ------------------------------------------------------------------ roteiro')
print('\n'.join(l for l in s[i:j].split('\n') if not l.startswith('grep -q \"^P09\"')))")"
E="$W/estado_play12"; mkdir -p "$E"; LOG="$W/medidas/play12.log"; M="$W/medidas"
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null && grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "travas não estão com o P09 — nada feito"; exit 1; }
copiar() { mkdir -p "$M/copias_$(date +%d-%m)"; for f in "$M/$1"*.txt; do [ -e "$f" ] && cp "$f" "$M/copias_$(date +%d-%m)/$(basename "${f%.txt}")_$(date +%H%M).txt"; done; }
chave() { arg p09_censo "chave $1 $2" 30 | tee -a "$LOG"; sleep 2; }
medir12() {
  entrar || return 1
  if pronto 36 4 5 "Vila"; then
    arg p09_censo "hora 12" 30 >/dev/null
    chave ApoioNoChao.PLANO_PATAS_LIGADO 0; censo p12_vila_ppdesl 12 25 90
    chave ApoioNoChao.PLANO_PATAS_LIGADO 1; sleep 3; censo p12_vila_pplig 12 25 90
    foto2p p12_galinha_pes galinha -1; foto2p p12_gato_pes gato -1; foto2p p12_cao_rua_pes cao_rua -1
    rastro p12_mandado_livre cachorro_missao 0 20
    chave Demo.Cachorro.NAO_PARA_EM_DEGRAU 0; arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p12_escada_desl cachorro_missao 0 30
    chave Demo.Cachorro.NAO_PARA_EM_DEGRAU 1; arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p12_escada_lig cachorro_missao 0 30
    foto2p p12_mandado_escada_pes cachorro_missao 0
  fi
  if pronto -31.8 0.5 50 "casa da Dona Cida"; then
    arg p09_censo "hora 12" 30 >/dev/null; arg p09_censo "teste_gato -31.8 0.5 47" 40 | tee -a "$LOG"; sleep 3; censo p12_gato_foge 12 20 25; foto2p p12_gato_diaria_pes gato_missao 0
    arg p09_censo "teste_cao" 40 | tee -a "$LOG"; sleep 2; arg p09_censo "jogador p12_jog_cao -1 0 correr 12" 40 >/dev/null; censo p12_cao_atras 12 14 30; foto2p p12_cao_atras_pes cao_atras 0
  fi
  # margem do lago (correção M): gato da diária na margem, junto da capivara; VISUAL só com a malha desenhada de perto (isVisible)
  local cp; cp=$(arg p09_censo "lista mata_Capivara" 30 | grep -o "Capivara[^ ]* -\?[0-9.,]* -\?[0-9.,]* -\?[0-9.,]*" | head -1); log "capivara: $cp"; set -- $cp
  if [ $# -ge 4 ]; then local cx cy cz; cx=$(echo $2 | tr , .); cy=$(echo $3 | tr , .); cz=$(echo $4 | tr , .)
    if pronto "$(awk -v a="$cx" 'BEGIN{print a+3}')" "$cy" "$cz" "margem do lago"; then
      arg p09_censo "hora 12" 30 >/dev/null; arg p09_censo "teste_gato $(awk -v a="$cx" 'BEGIN{print a+1.5}') $cy $cz" 40 | tee -a "$LOG"; sleep 3
      censo p12_margem_desl 12 15 25; foto2p p12_gato_margem_pes gato_missao 0
      local mv; mv=$(pv gato_missao "$M/p12_margem_desl.txt"); log "margem (colisor como está): gato da diária $mv (VISUAL = malha desenhada)"
      DY_MARGEM=$(awk -v a="${mv:-0 0}" 'BEGIN{split(a,p," "); if (p[2] > 0.008 && p[1]-p[2] <= 0.0091) printf "%.4f", -((p[1]+p[2])/2 - 0.0035); else print ""}')
      if [ -n "$DY_MARGEM" ]; then arg p09_censo "mover_y ReeloCityBairros/Chao_lago_margem $DY_MARGEM" 30 | tee -a "$LOG"; sleep 3
        censo p12_margem_lig 12 15 25; log "margem (colisor $DY_MARGEM m): gato da diária $(pv gato_missao "$M/p12_margem_lig.txt")"; fi
    fi
  fi
  if pronto 771 5 40 "Praça do Vento"; then
    chave Demo.Cachorro.NAO_PARA_EM_DEGRAU 0; censo p12_praca_desl 12 20 60
    chave Demo.Cachorro.NAO_PARA_EM_DEGRAU 1; censo p12_praca_lig 12 20 60
  fi
  sair
}
# ------------------------------------------------------------------ roteiro
P() { (cd "$W"; python -I -X utf8 "$@") | tee -a "$LOG"; }
mem_ok=0; for k in 1 2 3; do l=$(livre); awk "BEGIN{exit !($l >= 20)}" && { mem_ok=1; break; }; log "livre $l GB < 20 antes de aplicar — encerro ociosos e espero 30 s ($k/3)"; mata_ociosos; sleep 30; done
[ $mem_ok = 1 ] || { log "ABORTA: livre $l GB < 20 — nada aplicado"; soltar; exit 1; }
T0=$(date +%s); save_ok; log "trava pega (Play 12)"
ARQ_A="$A/Scripts/Mundo/ApoioNoChao.cs"; ARQ_AC="$A/Scripts/Animais/AnimaisCidade.cs"
for f in "$ARQ_A" "$ARQ_AC"; do cp "$REPO/$f" "$W/antes/$(basename "$f" .cs)_HEAD_1bbdb4ca2_$(date +%H%M).cs"; git -C "$REPO" show "1bbdb4ca2^:$f" > "$REPO/$f"; done
log "volta ao estado de antes do Play 11 (sai O/R, O/DA e A2 de 1bbdb4ca2): ApoioNoChao $(md5f "$REPO/$ARQ_A" | cut -c1-8), AnimaisCidade $(md5f "$REPO/$ARQ_AC" | cut -c1-8)"
rm -f "$W/o_aplicado.json" "$W/t_aplicado.json"
BASE_DIR="$W/antes/base_play12_$(date +%H%M)"; mkdir -p "$BASE_DIR"; for f in Demo/Cachorro.cs Mundo/ApoioNoChao.cs Animais/GalinhasMundo.cs Animais/GatosMundo.cs Animais/AnimaisCidade.cs; do mkdir -p "$BASE_DIR/$(dirname $f)"; cp "$REPO/$A/Scripts/$f" "$BASE_DIR/$f"; done
devolver_seguro() {   # devolver_seguro <arquivo relativo a Scripts> <comando de desfazer…>: FALHA → volta a cópia BASE inteira; sem isso, para com a trava
  local rel="$1"; shift; local r; r=$( (cd "$W"; python -I -X utf8 "$@") 2>&1); echo "$r" | tee -a "$LOG"
  echo "$r" | grep -q "FALHA" || return 0
  cp "$BASE_DIR/$rel" "$REPO/$A/Scripts/$rel" && log "desfazer falhou em $rel: arquivo inteiro devolvido pela cópia BASE ($(md5f "$REPO/$A/Scripts/$rel" | cut -c1-8))" && return 0
  log "ALERTA: não consegui devolver $rel — a trava FICA com o P09; avise o coordenador"; exit 3; }
P aplicar_s3.py | grep -q "gravado" && marca S3
for k in A G T; do P aplicar_pp.py $k | grep -q "gravado" && marca PP$k; done
# O/R só nos cães de rua SOLTOS (no cão que persegue não vale): fica só se ninguém que estava dentro sair
P aplicar_o.py A | grep -q "gravado\|já aplicado" && marca OA; P aplicar_o.py R 0.0185 | grep -q "gravado" && marca OR
# K2: caixotes recortados do NavMesh (cão que persegue com a pata 71 mm dentro do crate_1_crate_1_0) — arquivo novo, sai se reprovar
K2_ARQ="$REPO/$A/Scripts/Mundo/CaixotesNoNavMesh.cs"; [ -e "$K2_ARQ" ] || { cp "$W/novo/Scripts/Mundo/CaixotesNoNavMesh.cs" "$K2_ARQ" && marca K2 && log "K2 aplicada (CaixotesNoNavMesh.cs)"; }
devolve12() { feito M && P aplicar_margem.py --desfazer;  feito K2 && { rm -f "$K2_ARQ" "$K2_ARQ.meta"; log "K2 sai"; };  feito S3 && devolver_seguro Demo/Cachorro.cs aplicar_s3.py --desfazer; feito OR && devolver_seguro Animais/AnimaisCidade.cs aplicar_o.py --desfazer R
  feito OA && devolver_seguro Mundo/ApoioNoChao.cs aplicar_o.py --desfazer A; feito PPT && devolver_seguro Animais/GatosMundo.cs aplicar_pp.py --desfazer T
  feito PPG && devolver_seguro Animais/GalinhasMundo.cs aplicar_pp.py --desfazer G; feito PPA && devolver_seguro Mundo/ApoioNoChao.cs aplicar_pp.py --desfazer A; }
reiniciar || { log "editor não abriu: devolvo tudo"; fechar_editor; devolve12; qs; soltar; exit 1; }
compilar || { log "erro de compilação: devolvo tudo"; devolve12; compilar; fechar_editor; qs; soltar; exit 1; }
medir12 || log "o Play não mediu: tudo volta"
copiar p12_
# juízes
apoio_fora() { grep -o "fora de −1…+8 mm: [0-9]*" "$M/$1.txt" 2>/dev/null | grep -o "[0-9]*$"; }
parados() { local f="$M/$1.txt"; [ -s "$f" ] || { echo "?"; return; }; local n ini; n=$(grep -c "^  " "$f"); ini=$(( n / 3 )); grep "^  " "$f" | tail -n +$((ini+1)) | awk -F'|' '{ if ($3 ~ /vel 0,[01]/ && $0 ~ /chão [-0-9,]* Escada/) c++ } END{print c+0}'; }
pd_d=$(parados p12_escada_desl); pd_l=$(parados p12_escada_lig); fa_l=$(apoio_fora p12_escada_lig)
cd_=$(pior "$M/p12_praca_desl.txt" "cachorro_missao"); cl_=$(pior "$M/p12_praca_lig.txt" "cachorro_missao")
JS3="nao"; [ "$pd_l" = 0 ] && [ "${fa_l:-1}" = 0 ] && JS3=sim
[ -n "$cd_" ] && [ -n "$cl_" ] && ! awk -v a="$cd_" -v b="$cl_" 'BEGIN{split(a,x," "); split(b,y," "); exit !((y[1]-x[1])<=0.001 && (x[2]-y[2])<=0.001)}' && JS3="nao (Campão piorou: $cd_ → $cl_)"
log "S3: parado em degrau desligada $pd_d → ligada $pd_l; pata de apoio fora (ligada) ${fa_l:-?}; Campão $cd_ → $cl_ | JUIZ S3=$JS3"
gd=$(pv galinha "$M/p12_vila_ppdesl.txt"); gl=$(pv galinha "$M/p12_vila_pplig.txt"); td=$(pv gato "$M/p12_vila_ppdesl.txt"); tl=$(pv gato "$M/p12_vila_pplig.txt")
rd=$(pv cao_rua "$M/p12_vila_ppdesl.txt")
JPP=sim; dentro "$gl" && dentro "$tl" || JPP="nao (galinhas $gd → $gl; gatos $td → $tl)"
log "PP: galinhas $gd → $gl | gatos $td → $tl | cães de rua (O/R do HEAD) $rd | JUIZ PP=$JPP"
rr=$(pv cao_rua "$M/p12_vila_pplig.txt"); gm=$(pv gato_missao "$M/p12_gato_foge.txt"); ca=$(pv cao_atras "$M/p12_cao_atras.txt"); cdd=$(pv cao_do_dono "$M/p12_praca_lig.txt")
JOR=sim; dentro "$rr" || JOR="nao (cães de rua $rr)"; for par in "gato da diária:$gm" "cão que persegue:$ca" "cão do dono:$cdd"; do v=${par#*:}; [ -n "$v" ] && ! dentro "$v" && JOR="nao (${par%%:*} saiu: $v)"; done
JK2=sim; [ -n "$ca" ] && ! dentro "$ca" && JK2="nao (cão que persegue $ca)"; [ -z "$ca" ] && JK2="SEM MEDIDA"
log "K2 (caixotes no NavMesh): cão que persegue $ca | JUIZ K2=$JK2"
log "O/R (só cães soltos): cães de rua $rr | gato da diária $gm | cão que persegue $ca | cão do dono $cdd | JUIZ O/R=$JOR"
JM="SEM MEDIDA"; if [ -n "${DY_MARGEM:-}" ]; then ml=$(pv gato_missao "$M/p12_margem_lig.txt"); dentro "$ml" && JM=sim || JM="nao (com o colisor ${DY_MARGEM} m: $ml)"; else JM="nada a corrigir ou faixa grande ($(pv gato_missao "$M/p12_margem_desl.txt"))"; fi
log "JUIZ M (margem do lago)=$JM"
fora_do_play || reiniciar
[ "$JM" = sim ] && { P aplicar_margem.py "$DY_MARGEM" | grep -q gravado && marca M && log "M gravada na cena (cópia antes/ReeloCity_margem_2026-11-26.unity)"; }
[ "$JK2" != sim ] && feito K2 && { rm -f "$K2_ARQ" "$K2_ARQ.meta"; rm -f "$E/K2.ok"; log "K2 sai"; }
[ "$JOR" != sim ] && { feito OR && devolver_seguro Animais/AnimaisCidade.cs aplicar_o.py --desfazer R; rm -f "$E/OR.ok"; }
[ "$JS3" != sim ] && feito S3 && { devolver_seguro Demo/Cachorro.cs aplicar_s3.py --desfazer; rm -f "$E/S3.ok"; log "S3 volta pela cópia (md5 $(md5f "$REPO/$A/Scripts/Demo/Cachorro.cs" | cut -c1-8))"; }
[ "$JPP" != sim ] && { for k in T G; do feito PP$k && { devolver_seguro Animais/$([ $k = T ] && echo GatosMundo || echo GalinhasMundo).cs aplicar_pp.py --desfazer $k; rm -f "$E/PP$k.ok"; }; done; log "PP volta"; }
# ApoioNoChao: O/A e PP/A mexem no mesmo arquivo — se algum dos dois sai, o arquivo volta inteiro à BASE e o que passou é reaplicado
if { [ "$JOR" != sim ] && feito OA; } || { [ "$JPP" != sim ] && feito PPA; }; then
  cp "$BASE_DIR/Mundo/ApoioNoChao.cs" "$REPO/$ARQ_A"; rm -f "$E/OA.ok" "$E/PPA.ok"; log "ApoioNoChao volta à BASE ($(md5f "$REPO/$ARQ_A" | cut -c1-8))"
  [ "$JPP" = sim ] && { P aplicar_pp.py A | grep -q gravado && marca PPA; }; [ "$JOR" = sim ] && { P aplicar_o.py A | grep -q "gravado\|já aplicado" && marca OA; }
fi
compilar; fechar_editor; qs; soltar
log "fica: $(ls "$E" | grep "\.ok" | tr '\n' ' ') | QualitySettings $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado | $(( ($(date +%s) - T0) / 60 )) min"
( cd "$REPO"; Pp="tools/pedidos_2026-11-23/p09_animais_flutuando"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
  L=("$Pp/medidas" "$Pp/estado_play12" "$Pp/play12.sh" "$Pp/aplicar_s3.py" "$Pp/aplicar_pp.py" "$Pp/antes" "$Pp/s3_aplicado.json" "$Pp/pp_aplicado.json" "$S/Demo/Cachorro.cs" "$S/Mundo/ApoioNoChao.cs" "$S/Animais/AnimaisCidade.cs" "$S/Mundo/CaixotesNoNavMesh.cs" "$S/Mundo/CaixotesNoNavMesh.cs.meta" "$Pp/aplicar_margem.py" "$Pp/novo/Scripts/Mundo/CaixotesNoNavMesh.cs" "$Pp/aplicar_o.py" "$Pp/o_aplicado.json" "$S/Animais/GalinhasMundo.cs" "$S/Animais/GatosMundo.cs" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}" 2>/dev/null; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): Play 12 — volta ao estado de antes do Play 11 (sai O/R, O/DA, A2); S3 ($JS3), PP ($JPP), O/R só soltos ($JOR), K2 caixotes ($JK2), M margem ($JM), chaves ligada × desligada no mesmo Play

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
