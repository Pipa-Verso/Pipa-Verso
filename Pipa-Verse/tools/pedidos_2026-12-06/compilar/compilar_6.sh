#!/bin/bash
# 06/12 15:25 — continuação do compilar_5.sh (parou em "editor não fechou" após 2 min: o editor de 8 GB aceitou fechar e demora).
# Regeração (15:18) e lista de arquivos (15:21, 13255, 213 vãos I06) já feitas. Espera o editor sair (até 15 min) e compila.
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === continuação da 4ª compilação ==="
for i in $(seq 1 180); do tasklist | grep -q "^Unity.exe" || break; sleep 5; done
tasklist | grep -q "^Unity.exe" && { echo "PARADO: o editor ainda aberto após 15 min"; echo "$(date +%T) TUDO FIM"; exit 1; }
echo "$(date +%T) editor fechado"
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
git checkout -- PipaVerse-Unity63/ProjectSettings 2>/dev/null; git status --short PipaVerse-Unity63/ProjectSettings
W="D:/Pipa Verse/PipaVerse-Web/Build"
[ -d "$W/Windows" ] && mv "$W/Windows" "$W/Windows_parcial_$(date +%H%M)"
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
ls "D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Cenario/RedeEletrica/I06" 2>/dev/null | wc -l | sed 's/^/arquivos I06 na cópia: /'
echo "$(date +%T) TUDO FIM"
