#!/bin/bash
# t36: aplica as 4 edições (só com o editor fora do Play). Se algum arquivo mudou desde antes/, aplica o patch daquele arquivo.
cd "D:/Pipa Verse/Pipa-Verse/tools"
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "NAO: $r"; exit 1; }
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; D="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t36_resolucao"
for par in "Demo/QualidadeAuto.cs" "Mundo/PerfilGrafico.cs" "JogoDemo.cs" "Demo/MenuInicial.cs"; do
  b=$(basename "$par" .cs); mkdir "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/travas/$b.cs" 2>/dev/null || { echo "TRAVA $b ocupada"; exit 2; }
  if cmp -s "$S/$par" "$D/antes/$b.cs"; then cp "$D/novo/$b.cs" "$S/$par"; echo "copiado $par";
  else diff -u "$D/antes/$b.cs" "$D/novo/$b.cs" > "$D/p_$b.patch"; patch --binary "$S/$par" "$D/p_$b.patch" && echo "patch $par" || echo "FALHOU patch $par"; fi
  rmdir "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/travas/$b.cs"
done
