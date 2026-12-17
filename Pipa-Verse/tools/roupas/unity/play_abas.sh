#!/bin/bash
# 31/10/2026 — teste em Play das abas Masculino/Feminino (loja e guarda-roupa), com trava e save protegido.
T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$T"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; BK="$T/roupas/unity/save_bk"; mkdir -p "$BK"
mkdir .trava_unity 2>/dev/null || { echo "trava ocupada: $(cat .trava_unity/dono.txt)"; exit 1; }
echo "roupas meninas (31/10): teste das abas em Play" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r() { timeout $(( ${2:-60} + 30 )) bash rs.sh "$1" ${2:-60} | grep -o '"result":"[^"]*"\|error[^"]*' | head -3; }
st=$(r so_play.cs); echo "$st"; echo "$st" | grep -q "play=False" || { echo "em Play: nada feito"; soltar; exit 1; }
cp "$SAVE/jogador.json" "$BK/"; cp "$SAVE/jogador.json.bak" "$BK/" 2>/dev/null
r sem_gravar.cs; r play_on.cs 120; sleep 25; r fundo_on.cs; sleep 5
for i in 1 2 3 4 5 6; do o=$(timeout 150 bash rs.sh continuar_sem_gravar.cs 120); echo "$o" | grep -q "continuar (sem gravar)" && { echo "continuou na tentativa $i"; break; }; echo "tentativa $i: $(echo "$o" | tail -c 200)"; sleep 10; done; r fundo_on.cs; sleep 5; for i in 1 2 3 4; do o=$(r inicio_rs.cs); echo "$o"; echo "$o" | grep -q "no jogo" && break; sleep 8; done; sleep 12
for a in "loja" "loja masc" "loja fem" "fechar" "guarda" "guarda masc" "guarda fem" "fechar"; do
  sed "s#@ARG@#$a#g" ue/rs/teste_abas_play.cs > ue/rs/teste_abas_play_run.cs; echo "== $a"; r teste_abas_play_run.cs 90; sleep 3
done
r parar_play.cs 120; sleep 5
cp "$BK/jogador.json" "$SAVE/"; [ -f "$BK/jogador.json.bak" ] && cp "$BK/jogador.json.bak" "$SAVE/"
cmp "$BK/jogador.json" "$SAVE/jogador.json" && echo "save devolvido"
r com_gravar.cs; r so_play.cs; soltar; echo FIM
