#!/bin/bash
# t25 rodada5 v4 (avaliador Fase E, 13/11) — COORDENADOR, trava do Unity pega, FORA do Play (~3–5 min).
# Fecha também as 6 águas-furtadas do lado Z− do Predio_93_mega que a v3 pulou ("placa funda": 90 raios de avesso no Play da Fase E).
# Só grava se o simular v4 der: "fundos aceitos" > 0 no lado Z−, "placa na frente de parede: 0" em 8/8, "ainda abertas 0" em 4/4 e OK.
# Desfazer (volta a v3): bash agentes_12-11/t25_predios/rodada4/aplicar.sh não serve (o filho já existe) →
#   sed "s#@ARG@#desfazer#" ue/rs/t25_fundo93.cs > ue/rs/t25_fundo93_r.cs; bash rs.sh t25_fundo93_r.cs 280; bash agentes_12-11/t25_predios/rodada4/aplicar.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P="agentes_12-11/t25_predios"; CENA="../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"; S="$P/rodada5/fundo93_v4_simular.txt"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[^ ]* compilando=[^"]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "editor em Play/compilando: NÃO apliquei"; exit 1; }
rm -f "$S"
sed "s#@ARG@#simular#" $P/rodada5/t25_fundo93_v4.cs > ue/rs/t25_fundo93_v4_r.cs
bash rs.sh t25_fundo93_v4_r.cs 400 > /dev/null; cat "$S" || { echo "simular não gerou saída: NÃO apliquei"; exit 1; }
grep -q "lado 2 .*fundos aceitos (anel coerente, v4) [1-9]" "$S" || { echo "v4 não aceitou nenhum vão fundo no lado Z− (nada a ganhar sobre a v3): NÃO apliquei"; exit 1; }
n=$(grep -c "placa na frente de parede: 0 " "$S"); [ "$n" -eq 8 ] || { echo "placa na frente de parede (ou faltando linhas: $n/8): NÃO apliquei"; exit 1; }
m=$(grep -c "ainda abertas 0 " "$S"); [ "$m" -eq 4 ] || { echo "vão fechado que ainda atravessa ($m/4): NÃO apliquei"; exit 1; }
grep -q "OK: 0 placas na frente de parede" "$S" || { echo "simular recusou: NÃO apliquei"; exit 1; }
cp "$CENA" "$P/antes/ReeloCity_antes_t25v4_$(date +%H%M).unity" && echo "cena copiada para $P/antes/"
sed "s#@ARG@#aplicar#" $P/rodada5/t25_fundo93_v4.cs > ue/rs/t25_fundo93_v4_r.cs
bash rs.sh t25_fundo93_v4_r.cs 400 > /dev/null; cat "$P/rodada5/fundo93_v4_aplicar.txt"
echo "blocos !u!115 na cena: $(grep -c '^--- !u!115 ' "$CENA")  (tem que ser 0)"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
grep -q "APLICADO" "$P/rodada5/fundo93_v4_aplicar.txt" && echo "APLICADO rodada5 v4 $(date +%H:%M) — Fundo_janelas_t25 refeito com as águas-furtadas Z− (t25_fundo93_v4.cs)" >> "$P/relatorio.md"
