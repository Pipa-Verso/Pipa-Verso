#!/bin/bash
# t17 rodada15 — APLICAR (fora do Play, COM a trava do Unity). Ver aplicar_r15.py. Sempre: IK bloqueado em cadeira_*/reacao_* (PesNoChao)
# e corrida com voo (PesNoChaoNpc). Só se o PLAY 1 deu T17_SOLA=REAL_CLIPE: ExtraSola (PesNoChao + PoseCalculadaGenies) com o
# TORNOZELO_APOIO_CLIPE medido. Opcional: "reaplicar" devolve os NOVOS de pegar_chao e reacao_cair (a rodada 14 os desfez por engano:
# o veredito marcava "pior" por +0,5/+0,9 cm de deslize, mas o novo afundava MENOS: pegar_chao 32 × 135 mm, reacao_cair 173 × 188 mm).
# Uso: bash aplicar.sh [reaplicar]    |   bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada15; SC=../PipaVerse-Unity63/Assets/PipaVerse/Scripts; RA=../PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies
A13=agentes_12-11/t17_andar/rodada13_clipes/antes
ARQS=(PesNoChao.cs PoseCalculadaGenies.cs Avatar/PesNoChaoNpc.cs)
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() {
  n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
devolver() { for a in "${ARQS[@]}"; do b=$(basename "$a"); [ -f "$D/antes/$b" ] && cp "$D/antes/$b" "$SC/$a"; done; }
mkdir -p agentes_12-11/travas "$D/antes"
TR=(); for a in "${ARQS[@]}"; do b=$(basename "$a"); mkdir agentes_12-11/travas/$b 2>/dev/null || { echo "trava do $b ocupada — nada feito"; for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t; done; exit 4; }; TR+=("$b"); done
trap 'for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t 2>/dev/null; done' EXIT
if [ "${1:-}" = "desfazer" ]; then
  devolver
  for n in pegar_chao reacao_cair; do [ -f "$D/antes/$n.anim" ] && cp "$D/antes/$n.anim" "$RA/$n.anim" && echo "$n.anim = o de antes da rodada 15"; done
  compilar; exit 0
fi
SOLA=""
R=$D/sola/prova_sola_resumo.txt
if [ -f "$R" ]; then
  V=$(grep "^T17_SOLA=" "$R" | tail -1); echo "diagnóstico do PLAY 1: $V"
  if [[ "$V" == T17_SOLA=REAL_CLIPE* ]]; then
    T=$(grep -o "^TORNOZELO_APOIO_CLIPE=[0-9.]*" "$R" | cut -d= -f2)
    if [[ "$T" =~ ^0\.0[3-8][0-9]*$ ]]; then SOLA=$T; else SOLA=0.058; echo "AVISO: TORNOZELO_APOIO_CLIPE='$T' fora de 0,03–0,089 — uso 0.058"; fi
  else echo "→ sem a correção da sola (o diagnóstico não é REAL_CLIPE)"; fi
else echo "AVISO: sem $R (PLAY 1 não rodou) — aplico só o IK de cadeira/reação e a corrida"; fi
OPT=(); [ -n "$SOLA" ] && OPT=(--sola "$SOLA")
python -I "$D/aplicar_r15.py" testar "${OPT[@]}" || { echo "algum arquivo mudou ou já aplicado — nada feito"; exit 3; }
for a in "${ARQS[@]}"; do cp "$SC/$a" "$D/antes/$(basename "$a")"; done; echo "cópias de antes: $D/antes/"
python -I "$D/aplicar_r15.py" "${OPT[@]}" || { devolver; exit 5; }
if [ "${1:-}" = "reaplicar" ]; then
  for n in pegar_chao reacao_cair; do
    [ -f "$A13/${n}_rodada11.anim" ] || { echo "sem $A13/${n}_rodada11.anim"; continue; }
    cp "$RA/$n.anim" "$D/antes/$n.anim"; cp "$A13/${n}_rodada11.anim" "$RA/$n.anim"; echo "$n.anim = o NOVO da rodada 11 de volta (o de agora em $D/antes/)"
  done
fi
python -I agentes_12-11/nevoa_altura/compilar.py "$SC/PesNoChao.cs" "$SC/PoseCalculadaGenies.cs" "$SC/Avatar/PesNoChaoNpc.cs" || { echo "não compila fora — devolvendo"; devolver; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; devolver; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada15 $(date +%H:%M): IK fora de cadeira_*/reacao_*, corrida com voo${SOLA:+, sola do Blender = $SOLA m}. Próximo: Play NOVO → bash $D/prova2.sh"
