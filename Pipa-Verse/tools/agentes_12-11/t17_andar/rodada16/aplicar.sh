#!/bin/bash
# t17 rodada16 — fora do Play, COM a trava do Unity. Nada de .cs.
#   bash aplicar.sh preparar   ANTES do Play: põe em Assets/PipaVerse/Animacoes/t17_comparar/ as duas versões de cada clipe da escolha
#                              (<nome>_novo.anim = regerado na rodada 11; <nome>_antes.anim = original de antes da rodada 11), só .anim
#                              (GUID novo; nada do jogo usa a pasta). A prova troca só em memória.
#   bash aplicar.sh escolher   DEPOIS do Play: lê T17_ESCOLHA (rodada16/clipes/prova_compara_resumo.txt) e põe em Resources/
#                              AnimacoesJogadorGenies/<nome>.anim a versão que afunda menos (cópia do que estava em rodada16/antes/);
#                              depois apaga t17_comparar.
#   bash aplicar.sh desfazer   devolve os .anim de rodada16/antes/      |   bash aplicar.sh limpar   só apaga t17_comparar
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada16; RA=../PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies
CMP=../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/t17_comparar; A11=agentes_12-11/t17_andar/rodada11_correr_pipa/antes; A13=agentes_12-11/t17_andar/rodada13_clipes/antes
CLIPES=(recolher cadeira_sentar cadeira_sentado cadeira_levantar reacao_cambalear reacao_cair reacao_levantar pegar_chao)
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
conferir() { n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ]; }
novo_de() { # o .anim regerado na rodada 11 de cada clipe: o que está no jogo, ou o guardado quando foi desfeito
  if [ -f "$A13/${1}_rodada11.anim" ] && ! cmp -s "$A13/${1}_rodada11.anim" "$A11/$1.anim" && cmp -s "$RA/$1.anim" "$A11/$1.anim"; then echo "$A13/${1}_rodada11.anim"; else echo "$RA/$1.anim"; fi; }
mkdir -p "$D/antes"
case "${1:-}" in
  preparar)
    mkdir -p "$CMP"
    for n in "${CLIPES[@]}"; do
      [ -f "$A11/$n.anim" ] || { echo "AVISO: sem $A11/$n.anim"; continue; }
      cp "$A11/$n.anim" "$CMP/${n}_antes.anim"; nv=$(novo_de $n); cp "$nv" "$CMP/${n}_novo.anim"
      cmp -s "$CMP/${n}_novo.anim" "$CMP/${n}_antes.anim" && echo "AVISO: $n — NOVO = ANTES (não há regerado)"
      echo "$n: novo de $nv; no jogo hoje: $(cmp -s "$RA/$n.anim" "$A11/$n.anim" && echo ANTES || echo NOVO)"
    done
    conferir || { echo "ERRO CS — apagando"; rm -rf "$CMP" "$CMP.meta"; conferir; exit 6; }
    echo "PREPARADO t17 rodada16 $(date +%H:%M): $(ls "$CMP"/*.anim | wc -l) cópias em t17_comparar. Play único: bash $D/prova.sh" ;;
  escolher)
    R=$D/clipes/prova_compara_resumo.txt; E=$(grep -o "^T17_ESCOLHA=.*" "$R" 2>/dev/null | tail -1 | cut -d= -f2)
    [ -n "$E" ] || { echo "NAO: sem T17_ESCOLHA em $R"; exit 2; }
    for par in ${E//;/ }; do
      n=${par%%:*}; v=${par#*:}; [ -f "$CMP/${n}_novo.anim" ] || { echo "$n: sem as cópias — pulo"; continue; }
      [ "$v" = "NOVO" ] || [ "$v" = "ANTES" ] || { echo "$n: escolha '$v' — fica como está"; continue; }
      [ -f "$D/antes/$n.anim" ] || cp "$RA/$n.anim" "$D/antes/$n.anim"
      src=$([ "$v" = "NOVO" ] && echo "$CMP/${n}_novo.anim" || echo "$A11/$n.anim")
      if cmp -s "$src" "$RA/$n.anim"; then echo "$n: já é o $v"; else cp "$src" "$RA/$n.anim"; echo "$n: agora o $v"; fi
    done
    rm -rf "$CMP" "$CMP.meta"; conferir || { echo "ERRO CS — devolvendo"; for f in "$D"/antes/*.anim; do cp "$f" "$RA/$(basename "$f")"; done; conferir; exit 6; }
    git -C .. status --short PipaVerse-Unity63/ProjectSettings
    echo "ESCOLHIDO t17 rodada16 $(date +%H:%M): $E; t17_comparar apagada" ;;
  desfazer)
    for f in "$D"/antes/*.anim; do [ -f "$f" ] && cp "$f" "$RA/$(basename "$f")" && echo "$(basename "$f") devolvido"; done; conferir ;;
  limpar) rm -rf "$CMP" "$CMP.meta"; conferir; echo "t17_comparar apagada" ;;
  *) echo "uso: bash aplicar.sh preparar|escolher|desfazer|limpar"; exit 1 ;;
esac
