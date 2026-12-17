#!/bin/bash
# t12 (interior dos prédios) — FASE A: só APLICAR e compilar, SEM Play, sem mexer na cena (≤ 5 min).
# Roda com a trava do Unity JÁ PEGA por quem chama (coordenador ou t12 na vez da fila). Ao sair solta a trava.
# O que faz: põe o arquivo NOVO Scripts/Mundo/InterioresPredios.cs (nenhum .cs existente é editado, nenhuma cena é gravada),
# Refresh, espera compilar e confere "error CS" no Editor.log. Se der erro, APAGA o arquivo, recompila e sai com erro.
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="agentes_12-11/t12_interior_predio"
DST="../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/InterioresPredios.cs"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null; echo "trava solta $(date +%T)"; }

r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o '"result":"[^"]*"'
if [[ "$r" != *"play=False compilando=False"* ]]; then echo "editor ocupado/em Play - NAO apliquei"; soltar; exit 1; fi

[ -e "$DST" ] && cp "$DST" "$P/antes/InterioresPredios_existia_$(date +%H%M%S).cs"
n0=$(wc -l < "$LOG")
cp "$P/InterioresPredios.cs" "$DST" && echo "copiado $(date +%T)"

# Refresh + espera compilar (estado.cs faz AssetDatabase.Refresh)
for i in $(seq 1 20); do
  r=$(bash rs.sh estado.cs 60); s=$(echo "$r" | grep -o 'play=[^ ]* compilando=[^ ]*')
  echo "  $s"
  [[ "$s" == *"compilando=False"* && $i -gt 1 ]] && break
  sleep 6
done
erros=$(tail -n +$((n0+1)) "$LOG" | grep "error CS" | sort -u)
if [ -n "$erros" ]; then
  echo "ERRO DE COMPILACAO:"; echo "$erros" | head -10
  if echo "$erros" | grep -q "InterioresPredios"; then
    echo "erro é meu: desfazendo"; rm -f "$DST" "$DST.meta"
    bash rs.sh estado.cs 60 | grep -o 'play=[^ ]* compilando=[^ ]*'
  fi
  soltar; exit 1
fi
echo "0 error CS"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO $(date +%H:%M) (InterioresPredios.cs novo em Scripts/Mundo, compilado com 0 error CS; sem Play, sem cena)" >> "$P/relatorio.md"
soltar
echo "APLICADO $(date +%T)"
