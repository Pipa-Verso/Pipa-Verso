# 04/12 23:55 — Eduardo: "Pode começar então". O Unity63 segue aberto no DESKTOP-BQJ15K6 (UnityLockfile em uso), então não dá para
# abrir o editor aqui nem refazer o web_medir. Conferido: desde a lista das 15:31 só mudaram Jogo.cs (commit 5e7de5601) e
# ProjectSettings (limpas pelo limpar_ps_b19) — nenhum asset novo; a lista unida das 15:31 continua valendo.
# A compilação roda na CÓPIA (PipaVerse-Web) em batch, que não depende do editor do Unity63.
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === 2ª compilação (MetrosPipa), autorizada pelo Eduardo ==="
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
cp "$P/metros_fix/MetrosPipa.cs" PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/MetrosPipa.cs && echo "MetrosPipa.cs aplicado no projeto" || { echo "PARADO: não copiei o MetrosPipa"; echo "TUDO FIM"; exit 1; }
W="D:/Pipa Verse/PipaVerse-Web/Build"
if [ -d "$W/Windows" ]; then [ -e "$W/Windows_1734_2026-12-04" ] && { echo "PARADO: Windows_1734_2026-12-04 já existe"; echo "TUDO FIM"; exit 1; }
  mv "$W/Windows" "$W/Windows_1734_2026-12-04" && echo "compilação das 17:34 guardada em Build/Windows_1734_2026-12-04"; fi
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
echo "$(date +%T) TUDO FIM"
