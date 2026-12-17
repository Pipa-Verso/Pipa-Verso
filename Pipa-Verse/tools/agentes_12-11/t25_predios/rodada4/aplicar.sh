#!/bin/bash
# t25 rodada4 v3 (13/11 02:30) — APLICAR (coordenador, trava do Unity pega, FORA do Play; ~2–4 min; o .cs abre a ReeloCity em aditivo).
# Fecha os vãos do Predio_93_mega com PLACAS v3 conservadoras (anel só com parede de frente, placa funda demais pulada, retângulo que sairia na frente de parede CORTADO; a v2 foi recusada às 01:42).
# Mede antes (simular) e só grava se: há placas, "placa na frente de parede: 0" em TODAS as linhas de conferência (4 lados × 2 grades)
# e a linha "OK: 0 placas na frente de parede". Desfazer: ARG desfazer (ver ORDEM.txt).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P="agentes_12-11/t25_predios"; CENA="../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"; S="$P/rodada2/fundo93_simular.txt"   # (o .cs grava sempre em rodada2/)
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[^ ]* compilando=[^"]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "editor em Play/compilando: NÃO apliquei"; exit 1; }
rm -f "$S"
sed "s#@ARG@#simular#" ue/rs/t25_fundo93.cs > ue/rs/t25_fundo93_r.cs
bash rs.sh t25_fundo93_r.cs 400 > /dev/null; cat "$S" || { echo "simular não gerou saída: NÃO apliquei"; exit 1; }
grep -q "placas: [1-9]" "$S" || { echo "nenhuma placa: NÃO apliquei"; exit 1; }
n=$(grep -c "placa na frente de parede: 0 " "$S"); [ "$n" -eq 8 ] || { echo "conferência com placa na frente de parede (ou faltando linhas: $n/8): NÃO apliquei"; exit 1; }
m=$(grep -c "ainda abertas 0 " "$S"); [ "$m" -eq 4 ] || { echo "vão fechado que ainda atravessa (ou faltando linhas: $m/4): NÃO apliquei"; exit 1; }
grep -q "OK: 0 placas na frente de parede" "$S" || { echo "simular recusou: NÃO apliquei"; exit 1; }
grep "lado .*parede mais comum" "$S"
mkdir -p "$P/antes"; cp "$CENA" "$P/antes/ReeloCity_antes_t25_$(date +%H%M).unity" && echo "cena copiada para $P/antes/"
sed "s#@ARG@#aplicar#" ue/rs/t25_fundo93.cs > ue/rs/t25_fundo93_r.cs
bash rs.sh t25_fundo93_r.cs 400 > /dev/null; cat "$P/rodada2/fundo93_aplicar.txt"
echo "blocos !u!115 na cena: $(grep -c '^--- !u!115 ' "$CENA")  (tem que ser 0)"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
grep -q "APLICADO" "$P/rodada2/fundo93_aplicar.txt" && echo "APLICADO rodada4 v3 $(date +%H:%M) — Fundo_janelas_t25 (placas atrás dos vãos) no Predio_93_mega (t25_fundo93.cs)" >> "$P/relatorio.md"
