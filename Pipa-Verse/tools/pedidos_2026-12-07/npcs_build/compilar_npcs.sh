#!/bin/bash
# 06/12/2026 ~23h — correções 06/12 (itens 1–10) testadas no Play do Unity63: fecha o editor, solta a trava e roda a compilação
# completa (sincronizar + WebOtimizar.Windows: restaura a ReeloCity de hoje, otimiza e refaz os setores) com md5 de todas as correções.
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-07/npcs_build"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === compilação npcs 07/12 (Eduardo: compila logo, nada de fora) ==="
[ -f tools/.PARAR_MEMORIA ] && { echo "PARADO: alerta de memória"; echo "$(date +%T) TUDO FIM"; exit 1; }
if tasklist | grep -q "^Unity.exe"; then
  echo "$(date +%T) fechando o editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
  for i in $(seq 1 180); do tasklist | grep -q "^Unity.exe" || break; sleep 5; done
  tasklist | grep -q "^Unity.exe" && { echo "PARADO: o editor não fechou em 15 min"; echo "$(date +%T) TUDO FIM"; exit 1; }
fi
echo "$(date +%T) editor fechado"
git checkout -- PipaVerse-Unity63/ProjectSettings 2>/dev/null; git status --short PipaVerse-Unity63/ProjectSettings
[ -d tools/.trava_unity ] && mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)" && echo "$(date +%T) trava do Unity63 solta"
python "$D/limpar_ps_b19.py"
bash "$C/build_npcs.sh"; echo "build_npcs saiu com código $?"
echo "$(date +%T) TUDO FIM"
