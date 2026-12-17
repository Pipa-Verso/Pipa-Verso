#!/bin/bash
# t17 rodada7 — a MESMA prova da rodada 6 (andar_jogador reimportado com a pose padrão = repouso), depois do rodada7_andar/aplicar.sh. Play JÁ aberto com a cidade carregada
# (Fase B do coordenador). Reaproveita a prova5 do t17 (rodada5: calçada reta, câmera do jogo de lado, teclas reais D / D+Shift,
# relógio 1/60, pé no mundo em todo quadro) e monta o GIF/folha do pé em rodada6_andar/ com o critério do andar novo.
# Critério: velocidade real 2,60 m/s; animação = andar_jogador; no apoio o pé anda ≤ 1 cm (antes: 63 cm para a frente).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash agentes_12-11/t17_andar/rodada5/prova.sh || exit $?
P=agentes_12-11/t17_andar/rodada5
grep -q "andar_jogador" "$P/med5_andar.txt" && echo "OK animação andar_jogador tocou no andar" || echo "ATENÇÃO: andar_jogador NÃO aparece em med5_andar.txt (o clipe novo não tocou)"
echo "== montagem do andar novo (rodada6)"
PYTHONIOENCODING=utf-8 python agentes_12-11/t17_andar/rodada6_andar/monta.py
ls -la agentes_12-11/t17_andar/rodada6_andar/t17_andar_pe.gif agentes_12-11/t17_andar/rodada6_andar/t17_andar_apoio.png 2>&1
