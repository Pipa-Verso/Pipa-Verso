#!/bin/bash
# t12 rodada2 — APLICAR (coordenador, trava pega, FORA do Play; ~1–2 min). Edição mínima no InterioresPredios.cs: a oficina Predio_Q4_018
# não tem Terreo_lojas/Batentes com o vidro opaco, então a vitrine dela ficava TRANSPARENTE com o interior desligado (prova 1: "0 vitrines",
# "vitrine Vidro_vitrine_transp" fora a 8 m) = de fora via a sala vazia. Agora usa o Vidro_vitrine opaco já carregado na cena.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P="agentes_12-11/t12_interior_predio"; DST="../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/InterioresPredios.cs"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
TR="agentes_12-11/travas/InterioresPredios.cs"; mkdir "$TR" || { echo "arquivo travado por outro agente: NÃO apliquei"; exit 1; }
sair() { rmdir "$TR"; exit $1; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "editor em Play/compilando: NÃO apliquei"; sair 1; }
# o arquivo em Assets precisa ser o mesmo que serviu de base (senão outro agente mexeu: refazer a edição)
cmp -s "$DST" "$P/rodada2/InterioresPredios_assets_2300.cs" || { echo "InterioresPredios.cs mudou desde 23:00: NÃO apliquei (refazer a edição mínima)"; sair 1; }
cp "$DST" "$P/antes/InterioresPredios_antes_rodada2_$(date +%H%M).cs"
n0=$(wc -l < "$LOG"); cp "$P/rodada2/InterioresPredios.cs" "$DST" && echo "copiado $(date +%T)"
for i in $(seq 1 20); do r=$(bash rs.sh estado.cs 60); s=$(echo "$r" | grep -o 'play=[^ ]* compilando=[^ "]*'); echo "  $s"; [[ "$s" == *"compilando=False"* && $i -gt 1 ]] && break; sleep 6; done
erros=$(tail -n +$((n0+1)) "$LOG" | grep "error CS" | sort -u)
if [ -n "$erros" ]; then echo "ERRO DE COMPILAÇÃO:"; echo "$erros" | head
  echo "$erros" | grep -q InterioresPredios && { cp "$P/rodada2/InterioresPredios_assets_2300.cs" "$DST"; bash rs.sh estado.cs 60 >/dev/null; echo "desfeito"; }; sair 1; fi
echo "compilou: 0 error CS"; git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO rodada2 $(date +%H:%M) — InterioresPredios.cs: vidro opaco de reserva (Q4_018)" >> "$P/relatorio.md"
sair 0
