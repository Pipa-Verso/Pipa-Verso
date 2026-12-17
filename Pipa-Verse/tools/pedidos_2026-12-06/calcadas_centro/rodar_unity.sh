#!/bin/bash
# 06/12 calçadas do Centro — fase Unity (com a trava JÁ pega por este agente: tools/.trava_unity/dono.txt "calcadas centro").
# uso: bash rodar_unity.sh abrir|estado|fotos_antes|fotos_depois|colisor_simular|colisor_aplicar|fechar
D="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/calcadas_centro"; RS="D:/Pipa Verse/Pipa-Verse/tools/rs.sh"
grep -q "calcadas centro" "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt" || { echo "SEM TRAVA"; exit 1; }
[ -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe"; exit 2; }
case "$1" in
  abrir) "/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" > /dev/null 2>&1 & echo "abrindo" ;;
  estado) timeout 60 bash "$RS" so_play.cs 40 ;;
  fotos_antes) echo antes > "$D/fotos_fase.txt"; timeout 700 bash "$RS" "$D/calcada_centro_fotos.cs" 600 ;;
  fotos_depois) echo depois > "$D/fotos_fase.txt"; timeout 700 bash "$RS" "$D/calcada_centro_fotos.cs" 600 ;;
  colisor_simular) echo simular > "$D/modo_colisor.txt"; timeout 700 bash "$RS" "$D/calcada_centro_colisor.cs" 600 ;;
  colisor_aplicar) echo aplicar > "$D/modo_colisor.txt"; timeout 900 bash "$RS" "$D/calcada_centro_colisor.cs" 800; echo simular > "$D/modo_colisor.txt" ;;
  fechar) timeout 60 bash "$RS" "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/o12c_sair_se_limpo.cs" 40 ;;
esac
