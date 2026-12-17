#!/bin/bash
# t23 (brilho cromado dos materiais) — FASE A: só APLICAR, SEM Play, sem cena, sem .cs em Assets (≤ 2 min).
# Roda com a trava do Unity JÁ PEGA por quem chama (coordenador). Ao sair solta a trava.
# O que faz: copia os 308 .mat da lista para antes/ (mesmo caminho), roda tools/ue/rs/t23_materiais.cs "aplicar"
# (só metálico/rugosidade e, nos 'tirar mapa', o metallicRoughnessTexture; grava os valores antigos em materiais_antes.tsv),
# remede todos os .mat do Cenario (varredura_depois.txt). Se falhar: desfaz (t23_materiais.cs "desfazer").
# Desfazer à mão depois: sed "s#@ARG@#desfazer#" ue/rs/t23_materiais.cs > ue/rs/t23_mat_run.cs; bash rs.sh t23_mat_run.cs 120
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="agentes_12-11/t23_texturas"; A="../PipaVerse-Unity63"
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null; echo "trava solta $(date +%T)"; }

r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o '"result":"[^"]*"'
if [[ "$r" != *"play=False compilando=False"* ]]; then echo "editor ocupado/em Play - NAO apliquei"; soltar; exit 1; fi

# cópia dos .mat (só na 1ª vez, para não sobrescrever o original com o já corrigido)
n=0; while IFS=$'\t' read -r caminho resto; do
  [ -z "$caminho" ] && continue
  d="$P/antes/$(dirname "$caminho")"; mkdir -p "$d"
  [ -e "$d/$(basename "$caminho")" ] || cp "$A/$caminho" "$d/"; n=$((n+1))
done < "$P/lista.txt"; echo "copiados para antes/: $n"

sed "s#@ARG@#aplicar#" ue/rs/t23_materiais.cs > ue/rs/t23_mat_run.cs
r=$(bash rs.sh t23_mat_run.cs 180); echo "$r" | grep -o '"result":"[^"]*"'
if [[ "$r" != *"aplicar: 308 materiais gravados"* ]]; then
  echo "FALHOU - desfazendo"; sed "s#@ARG@#desfazer#" ue/rs/t23_materiais.cs > ue/rs/t23_mat_run.cs
  bash rs.sh t23_mat_run.cs 180 | grep -o '"result":"[^"]*"'; rm -f ue/rs/t23_mat_run.cs; soltar; exit 1
fi
rm -f ue/rs/t23_mat_run.cs
git -C .. status --short PipaVerse-Unity63/ProjectSettings
soltar
python -I "$P/varrer.py" "$P/varredura_depois.txt" 2>/dev/null | tail -1
echo "APLICADO $(date +%H:%M) (308 materiais: metálico/rugosidade; antigos em t23_texturas/materiais_antes.tsv e antes/)" >> "$P/relatorio.md"
echo "APLICADO $(date +%T)"
