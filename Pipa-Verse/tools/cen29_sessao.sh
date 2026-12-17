#!/bin/bash
# 29/10/2026 (agente cenário): sessão de Play com fotos/testes. Uso: bash cen29_sessao.sh <arquivo_de_passos>
# passos: linhas "pg <ARG>" | "c <ARG>" (cen29_play) | "w <seg>"
cd "D:/Pipa Verse/Pipa-Verse/tools"
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="agentes_21-10/play_29-10/save_$(date +%H%M)"
espera(){ python -c "import time;time.sleep($1)"; }
mkdir .trava_unity 2>/dev/null || { echo "TRAVA OCUPADA: $(cat .trava_unity/dono.txt)"; exit 1; }
echo "cenário T03/T04/T07/T14/T25 (agente 29/10) Play de fotos $(date +%H:%M)" > .trava_unity/dono.txt
solta(){ rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r=$(timeout 70 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); echo "$r"
case "$r" in *play=False*compilando=False*) ;; *) echo "NAO ENTRO: $r"; solta; exit 1;; esac
mkdir -p "$B"; cp "$S/jogador.json" "$B/"; cp "$S/jogador.json.bak" "$B/" 2>/dev/null; ls "$S" > "$B/lista.txt"
timeout 70 bash rs.sh sem_gravar.cs 50 | grep -o '"result":"[^"]*"'
timeout 70 bash rs.sh play_on.cs 50 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do espera 5; r=$(timeout 30 bash rs.sh so_play.cs 20 2>/dev/null | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); case "$r" in *play=True*) break;; esac; done; echo "entrou: $r"
espera 8
timeout 70 bash rs.sh fundo_on.cs 50 | grep -o '"result":"[^"]*"'
espera 3
timeout 70 bash rs.sh continuar_sem_gravar.cs 50 | grep -o '"result":"[^"]*"'
espera 2; timeout 70 bash rs.sh fundo_on.cs 50 | grep -o '"result":"[^"]*"'
espera 6; bash pg.sh "claro"
while IFS= read -r L; do
  [ -z "$L" ] && continue; c=${L%% *}; a=${L#* }
  case "$c" in r) echo "r $a -> $(timeout 70 bash rs.sh $a 50 | grep -o '"result":"[^"]*"')";; pg) echo "pg $a -> $(bash pg.sh "$a")";; c) echo "c $a -> $(bash cen29.sh "$a")";; w) espera "$a";; esac
done < "$1"
timeout 70 bash rs.sh parar_play.cs 50 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do espera 3; r=$(timeout 30 bash rs.sh so_play.cs 20 2>/dev/null | grep -o 'play=[A-Za-z]*'); [ "$r" = "play=False" ] && break; done; echo "saiu: $r"
cp "$B/jogador.json" "$S/jogador.json"; [ -f "$B/jogador.json.bak" ] && cp "$B/jogador.json.bak" "$S/jogador.json.bak"
cmp "$B/jogador.json" "$S/jogador.json" && echo "save json OK"; [ -f "$B/jogador.json.bak" ] && cmp "$B/jogador.json.bak" "$S/jogador.json.bak" && echo "save bak OK"
timeout 70 bash rs.sh com_gravar.cs 50 | grep -o '"result":"[^"]*"'
solta; echo "trava solta $(date +%H:%M)"
