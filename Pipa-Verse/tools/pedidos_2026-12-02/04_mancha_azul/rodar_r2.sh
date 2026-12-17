#!/bin/bash
# item 04 rodada 2: com a trava do Unity (fora do Play) — malhas novas do Parque, Centro sem o azul do T06b, escadas do Parque,
# cena (calçadas novas + prédios/cerca na grama), fotos do depois. Solta a trava no fim. Log em r2_saida.txt.
cd "/d/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-12-02/04_mancha_azul; O=$D/r2_saida.txt
REC="../PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Recortes"
until mkdir .trava_unity 2>/dev/null; do sleep 10; done
echo "item 04 (mancha azul) rodada 2 02/12 $(date +%H:%M) — calçadas Parque, Centro, escadas, cena" > .trava_unity/dono.txt
{
P=$(timeout 100 bash rs.sh so_play.cs 30 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "estado: $P"
if [ "$P" = "play=False compilando=False" ]; then
  for n in Bairro_Parque_Calcada_beirarua Bairro_Parque_Calcada_anel_rua; do cp "$D/novos/$n.asset" "$D/novos/$n.asset.meta" "$REC/"; echo "copiado $n"; done
  python $D/item04_centro.py --aplicar
  until mkdir pedidos_2026-12-02/travas/escadas_mao.json 2>/dev/null; do sleep 5; done
  echo "item 04 $(date +%H:%M)" > pedidos_2026-12-02/travas/escadas_mao.json/dono.txt
  python $D/escadas_parque.py --aplicar
  rm pedidos_2026-12-02/travas/escadas_mao.json/dono.txt; rmdir pedidos_2026-12-02/travas/escadas_mao.json
  echo simular > $D/modo2.txt; timeout 400 bash rs.sh item04_aplicar2.cs 300
  if grep -q "não achados 0" $D/aplicar2_log.txt && ! grep -q "FALTA" $D/aplicar2_log.txt; then
    echo aplicar > $D/modo2.txt; timeout 500 bash rs.sh item04_aplicar2.cs 400
  else echo "SIMULAÇÃO COM PROBLEMA — não apliquei"; fi
  echo simular > $D/modo2.txt
  timeout 400 bash rs.sh item04_foto2.cs 300
fi
} > $O 2>&1
rm .trava_unity/dono.txt; rmdir .trava_unity
echo FIM $(date +%H:%M)
