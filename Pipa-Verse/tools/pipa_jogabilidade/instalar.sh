#!/bin/bash
# 30/10/2026 — pipa (F segurado, linhas, postes/fios) + bike 0,8 s. Reaplica por trecho exato sobre o Assets atual. Só fora do Play, com a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; J="$T/pipa_jogabilidade"; S="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
ARQ="Pipa CombateLinha Jogo Entrada Rival Pedalar JogoEquipamento JogoCapitulo1 UI/HudUI"
mkdir .trava_unity 2>/dev/null || { echo "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 1; }
echo "pipa/bike 30/10 (pipa-verse-cc 163fd6): instalar scripts + gerar obstaculos, SEM Play" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
st=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'); echo "$st"
echo "$st" | grep -q "play=False" && echo "$st" | grep -q "compilando=False" || { echo "Unity em Play/compilando/sem resposta: nada feito"; soltar; exit 1; }
B="$J/backup_$(date +%H%M)"; W="$J/aplicar_agora"; rm -rf "$W"; mkdir -p "$B" "$W"
for f in $ARQ; do cp "$S/$f.cs" "$B/"; cp "$S/$f.cs" "$W/"; done
bash "$J/reaplicar/reaplicar.sh" "$W" > /dev/null || { echo "patch não encaixou: nada feito"; soltar; exit 1; }
grep -q "CorpoParado(digo, 0.3f, 0.55f);" "$W/Jogo.cs" || echo "AVISO: linha do Digo não achada no Jogo.cs"
antes=$(grep -c "error CS" "$LOG")
for f in $ARQ; do cp "$W/$(basename $f).cs" "$S/$f.cs"; done
cp "$J/novo/ObstaculosPipa.cs" "$J/novo/PipasEnroscadas.cs" "$S/"
echo "copiados"
timeout 300 bash rs.sh pj_refresh.cs 280 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do r=$(timeout 80 bash rs.sh pj_refresh.cs 50 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && break; sleep 5; done
echo "$r"; depois=$(grep -c "error CS" "$LOG"); echo "error CS: antes $antes, depois $depois"
if [ "$depois" -gt "$antes" ]; then
  grep "error CS" "$LOG" | tail -10
  for f in $ARQ; do cp "$B/$(basename $f).cs" "$S/$f.cs"; done; rm -f "$S"/ObstaculosPipa.cs* "$S"/PipasEnroscadas.cs*
  timeout 300 bash rs.sh pj_refresh.cs 280 > /dev/null; echo "ERRO: originais devolvidos"; soltar; exit 2
fi
echo "gerando obstaculos:"; timeout 600 bash rs.sh pipa_obstaculos_gerar.cs 580 | grep -o '"result":"[^"]*"'
ls -la "$T/../PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"
soltar; echo INSTALADO
