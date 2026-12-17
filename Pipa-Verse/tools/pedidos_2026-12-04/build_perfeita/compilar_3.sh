# 05/12 ~02h50 — 3ª compilação: chão do lago (e grama dos chãos sem UV) bege liso no .exe de 05/12 01:42.
# Causa: as texturas dos shaders projetados por XZ de mundo (TerrenoMistura, ChaoNatural, ChaoTerraGrama, PisoPraca) estavam no
# streaming de mip; os pedaços de piso por célula não têm UV0, o streaming não mede e deixa o menor mip (uma cor só).
# Correção: tools/web/WebStreamingMip.cs (UsadaSemUV) — essas texturas saem do streaming. Nada mudou no Unity63 desde a 2ª.
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === 3ª compilação (chão sem UV fora do streaming de mip) ==="
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
tasklist | grep -qi "^Unity.exe" && { echo "PARADO: há Unity aberto nesta máquina"; tasklist | grep -i "^Unity.exe"; echo "TUDO FIM"; exit 1; }
W="D:/Pipa Verse/PipaVerse-Web/Build"
if [ -d "$W/Windows" ]; then [ -e "$W/Windows_0142_2026-12-05" ] && { echo "PARADO: Windows_0142_2026-12-05 já existe"; echo "TUDO FIM"; exit 1; }
  mv "$W/Windows" "$W/Windows_0142_2026-12-05" && echo "compilação das 01:42 guardada em Build/Windows_0142_2026-12-05"; fi
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
grep -a "\[WebStreamingMip\]" "$P/build3.log" | head -2
echo "$(date +%T) TUDO FIM"
