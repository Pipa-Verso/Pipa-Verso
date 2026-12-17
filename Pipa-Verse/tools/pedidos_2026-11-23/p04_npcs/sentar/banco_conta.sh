#!/bin/bash
# 26/11/2026: aplica UMA vez a correção do banco (conta fechada dos pés + altura congelada), commita e roda UM Play de conferência.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; D="$W/seco/banco_0904"
S="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
cd "$T" || exit 1
while [ -d .trava_unity ] || [ -n "$(tasklist | grep -i '^Unity.exe')" ]; do [ -e .PARAR_MEMORIA ] && { echo PARAR_MEMORIA; exit 0; }; sleep 3; done
mkdir .trava_unity || { echo "trava pega por outro"; exit 0; }
echo "COORD — banco pela conta (aplicar + commit) — $(date +%H:%M)" > .trava_unity/dono.txt
cp "$D/Morador.cs" "$R/$S/Morador.cs"; cp "$D/AssentoNpc.cs" "$R/$S/Mundo/AssentoNpc.cs"
cd "$R"
git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "fix(sentar): banco pela conta fechada - o corpo avança até a beira o que falta para o pé alcançar o chão; a altura congelada vale

Play sentarh8 (26/11 08:52, Morador da cidade 94 no Banco_passeio_012): pés 66 mm no ar e pelve +9...+31 mm do tampo.
Causa 1 (Morador.cs CalcularPernas): a coxa só caía o que a beira deixava (6°, junta a ~285 mm da beira). Conta: falta 175 mm (tampo 480 +
junta 36 - canela 276 - pé 65); ponta do pé 33° tira 76 mm; a coxa precisa cair asin(99/319) = 18°; para isso a junta fica a 30/tan 18° = 92 mm
da beira (mínimo 60): o corpo avança 193 mm e o resíduo vai a 0. Tampo 440: avança 126 mm, coxa 10,7°, resíduo 0.
Causa 2 (AssentoNpc.cs): a altura congelada e conferida (pelve -4 mm) era trocada depois pela outra solução (subida 6,0 / frente 22 cm).
Compilado a seco: 532 arquivos, 0 erros.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$S/Morador.cs" "$S/Mundo/AssentoNpc.cs" 2>&1 | grep -v warning
git log --oneline -1 | cut -c1-120
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity
cd "$W"
powershell -NoProfile -Command "Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -match 'VBCSCompiler') -or \$_.Name -eq 'Unity.ILPP.Runner.exe' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1
bash sentar/vaga_clipes.sh sentarh9 > medidas/sentarh9_saida.txt 2>&1; echo "SENTAR banco saida=$? $(date +%H:%M)"
grep -a "sentarh9" medidas/sentar.log | tail -n 30 | cut -c1-230
grep -a "\[Sentar\].*pernas\|\[Assento\].*conferência" medidas/editor_v5g_sentarh9.log 2>/dev/null | tail -n 8 | cut -c1-300
ls -t "$R/production/qa/evidence/pedidos_2026-11-23/p04_npcs" | grep sentarh9 | head -4
