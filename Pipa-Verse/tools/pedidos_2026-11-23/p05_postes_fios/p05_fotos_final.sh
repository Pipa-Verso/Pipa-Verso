#!/bin/bash
# P05_FOTOS (25/11): 1 Play por setor (editor recém-aberto em cada um, ≥ 9 GB livres antes do Play, guarda 6,5 GB, "derivados em dia" no log;
# tudo isso no p05_play_postes.sh) com tools/ue/rs/p05_fotos_ceu.cs: (a) praça — Poste_RE_0654 (célula 13_2); (b) Vila — postes ComCaixa
# da queixa do Eduardo Poste_33 (-1_1), Poste_27 (0_1), Poste_03 (0_0). Foto de perto 3–5 m, de baixo, isolador no centro e CÉU atrás.
# Vila cortada pela guarda 2 vezes = registra e segue. Quem chama já tem a trava "P05 …".
P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
export FOTOS_CS=p05_fotos_ceu.cs PRE="${PRE:-ceu}"
# SETORES="13_2" (só a praça) ou SETORES="-1_1,0_1,0_0" (só a Vila); padrão: os dois
for setor in ${SETORES:-13_2 -1_1,0_1,0_0}; do
  for tent in 1 2; do G0=$(grep -c GUARDA "$M/guarda.log" 2>/dev/null || echo 0)
    echo "=== setor $setor, tentativa $tent $(date +%T)"; CEL="$setor" bash "$P/p05_play_postes.sh"
    G1=$(grep -c GUARDA "$M/guarda.log" 2>/dev/null || echo 0); LOGF="$M/${PRE}_${setor}_fotos_log.txt"
    if [ "$G1" -le "$G0" ] && ! grep -q "NÃO CARREGADO" "$LOGF" 2>/dev/null; then break; fi
    grep -q "NÃO CARREGADO" "$LOGF" 2>/dev/null && { echo "alvo não carregou em 60 s (setor $setor, tentativa $tent)"; cp "$LOGF" "${LOGF%.txt}_t$tent.txt"; }
    echo "guarda cortou o Play do setor $setor (tentativa $tent)"; [ "$tent" = 2 ] && echo "setor $setor: cortado 2× pela memória — registrado, sigo"
    [ -f "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: paro"; exit 3; }
  done
done
echo "== fim P05_FOTOS $(date +%T)"
