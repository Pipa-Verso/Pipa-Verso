#!/bin/bash
# 09/12/2026: continuação do compilar_0912.sh depois da lista de dependências (o editor demorou a fechar; fechado por sair.cs)
export PYTHONIOENCODING=utf-8 PYTHONUTF8=1
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-09/compilar"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === continuação da compilação 1.1.19 ==="
tasklist | grep -q "^Unity.exe" && { echo "PARADO: há Unity aberto"; echo "TUDO FIM"; exit 1; }
for f in ProjectSettings.asset QualitySettings.asset VersionControlSettings.asset; do git show HEAD:PipaVerse-Unity63/ProjectSettings/$f > PipaVerse-Unity63/ProjectSettings/$f; done
python "$D/limpar_ps_b19.py"
bash "$C/build_0912.sh"; echo "build_0912 saiu com código $?"
echo "$(date +%T) TUDO FIM"
