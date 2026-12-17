#!/bin/bash
# Item 16 (02/12/2026): reprova se os grafites da pista de skate voltarem. Lê as cenas do disco (não abre o Unity).
cd "$(dirname "$0")/../../.." || exit 2
U=PipaVerse-Unity63/Assets/PipaVerse; ok=1
for f in "$U/Cenas/ReeloCity.unity" "$U/Gerado/Cidade/ReeloCity.unity"; do
  [ -f "$f" ] || continue
  n=$(grep -a -c "m_RemovedGameObjects:" "$f")
  r=$(grep -a -A1 "m_RemovedGameObjects:" "$f" | grep -a -c "7613995465988932574, guid: 773401946f7b8a74abc82e8f57eb4d0e")
  g=$(grep -a -c "eab41d71225a88f448498f93a4c032e7" "$f")
  # materiais das pixações: MAT_Pix_3/5/9/7 (guids dos .mat)
  p=0; for m in $U/Environment/SkateParks/PISTA_SkateReelo/Materials/MAT_Pix_*.mat.meta; do id=$(awk '/guid:/{print $2}' "$m"); p=$((p + $(grep -a -c "$id" "$f"))); done
  echo "$f: SM_Pix removido em $r de 3 pistas | malha _sem7 citada $g | materiais MAT_Pix citados $p"
  [ "$r" -ge 3 ] && [ "$g" -eq 0 ] && [ "$p" -eq 0 ] || ok=0
done
[ $ok = 1 ] && echo "CONFERÊNCIA OK: sem grafite nas pistas de skate" || { echo "REPROVADO: grafite voltou à pista de skate"; exit 1; }
