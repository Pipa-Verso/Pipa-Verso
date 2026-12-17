#!/bin/bash
# 26/11/2026: na primeira vaga livre do Unity (trava livre, editor fechado), aplica e commita a correção da leitura da malha do banco.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; S="PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/AssentoNpc.cs"
D="$T/pedidos_2026-11-23/p04_npcs/seco/banco_malha_0927"
cd "$T" || exit 1
until [ ! -d .trava_unity ] && [ -z "$(tasklist | grep -i '^Unity.exe')" ] && mkdir .trava_unity 2>/dev/null; do sleep 2; done
echo "COORD — malha do banco (aplicar + commit, sem Play) — $(date +%H:%M)" > .trava_unity/dono.txt
cp "$D/AssentoNpc.cs" "$R/$S"
cd "$R"
git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "fix(sentar): a malha do banco vazia não vai mais para o cache (a 1ª consulta, com o setor chegando, deixava 'banco sem malha legível' o Play inteiro)

AssentoNpc.cs GradeAssento.DoBanco: sentarh9 (Morador 35, Banco_passeio_012). Compilado a seco: 532 arquivos, 0 erros.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$S" 2>&1 | grep -v warning
git log --oneline -1 | cut -c1-110
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "trava solta $(date +%H:%M)"
