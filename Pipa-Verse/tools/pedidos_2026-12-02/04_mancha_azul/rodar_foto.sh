#!/bin/bash
# item 04: espera a trava do Unity, roda a foto/sonda do editor (só leitura) e solta a trava.
cd "/d/Pipa Verse/Pipa-Verse/tools"
until mkdir .trava_unity 2>/dev/null; do sleep 10; done
echo "item 04 (mancha azul) 02/12 $(date +%H:%M) — foto do editor fora do Play (só leitura)" > .trava_unity/dono.txt
timeout 400 bash rs.sh item04_foto.cs 300 > pedidos_2026-12-02/04_mancha_azul/foto_saida.txt 2>&1
rm .trava_unity/dono.txt; rmdir .trava_unity
echo FIM $(date +%H:%M)
