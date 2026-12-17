#!/bin/bash
# Espera a outra sessão soltar a trava (e f7 ser o 1º da fila), pega a trava, aplica a rodada 5 e roda a Fase F; solta a trava no fim.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="../Backups/save_eduardo_2026-11-12/jogador.json"
while true; do
  if [ ! -d .trava_unity ] && [ "$(head -1 agentes_12-11/fila_trava.txt)" = "f7_rodada18" ]; then
    mkdir .trava_unity 2>/dev/null && break
  fi
  sleep 3
done
sed -i '1d' agentes_12-11/fila_trava.txt
echo "f7 coordenador rodada18 (Fase S + meio + Fase T) $(date +%H:%M)" > .trava_unity/dono.txt
echo "TRAVA PEGA $(date +%T)"
sleep 20; r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* ]] || { echo "EDITOR NÃO RESPONDE / EM PLAY — parei"; rm .trava_unity/dono.txt; rmdir .trava_unity; exit 1; }
m=$(md5sum "$S/jogador.json" | cut -c1-32)
if [ "$m" != "5e2f9d401ff689a8586e90df1911060b" ]; then echo "save no disco era $m — devolvendo o 5e2f do backup"; cp "$S/jogador.json" agentes_12-11/faseT/save_encontrado_$m.json; cp "$B" "$S/jogador.json"; fi
md5sum "$S/jogador.json"
true
grep "saida=\|APLICADO\|NAO\|DESFEITO\|erros CS\|PARE\|CRITÉRIO|T17_GERADOR|ERRO" agentes_12-11/rodada17_aplicar.log | tail -60
bash agentes_12-11/faseS.sh; sleep 10; bash agentes_12-11/rodada18_meio.sh; grep -a 'PIORES\|saida=\|APLICADO\|NAO\|erros CS\|T17_SOLA' agentes_12-11/rodada18_aplicar.log | tail -20; bash agentes_12-11/faseT.sh
tail -4 agentes_12-11/faseT/faseT.log
md5sum "$S/jogador.json"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
rm .trava_unity/dono.txt; rmdir .trava_unity; echo "TRAVA SOLTA $(date +%T)"
