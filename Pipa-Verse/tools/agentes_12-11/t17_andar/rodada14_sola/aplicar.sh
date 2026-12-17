#!/bin/bash
# t17 rodada14 — UMA correção de sola (PesNoChao + PoseCalculadaGenies) + corrida dos moradores (PesNoChaoNpc). Ver aplicar_r14.py.
# Só o coordenador, COM a trava do Unity e o editor FORA do Play, DEPOIS da prova de diagnóstico (bash prova.sh no Play):
#   só aplica se prova_sola_resumo.txt disser T17_SOLA=REAL_CLIPE (sola do clipe abaixo do chão com o IK funcionando) e usa o
#   TORNOZELO_APOIO_CLIPE medido como SolaBlender. Se der MEDIDOR, não há o que aplicar (corrigir a medida). REAL_IK_DESLIGADO: avisar
#   (o IK está desligado andando — outra causa) e não aplicar.
# Uso: bash aplicar.sh            | bash aplicar.sh forcar [sola_m]  (sem o diagnóstico; sola padrão 0.058)   | bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada14_sola; SC=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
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
mkdir -p agentes_12-11/travas
TR=(); for a in "${ARQS[@]}"; do b=$(basename "$a"); mkdir agentes_12-11/travas/$b 2>/dev/null || { echo "trava do $b ocupada — nada feito"; for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t; done; exit 4; }; TR+=("$b"); done
trap 'for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t 2>/dev/null; done' EXIT
if [ "${1:-}" = "desfazer" ]; then devolver; compilar; for a in "${ARQS[@]}"; do b=$(basename "$a"); cmp -s "$D/antes/$b" "$SC/$a" && echo "$b = antes (cmp)"; done; exit 0; fi
SOLA=0.058
if [ "${1:-}" = "forcar" ]; then SOLA="${2:-0.058}"; echo "FORÇADO sem o diagnóstico: SolaBlender = $SOLA"
else
  R=$D/prova_sola_resumo.txt
  [ -f "$R" ] || { echo "NAO: rode antes a prova de diagnóstico (bash $D/prova.sh, no Play) — nada feito"; exit 2; }
  V=$(grep "^T17_SOLA=" "$R" | tail -1); echo "$V"
  [[ "$V" == T17_SOLA=REAL_CLIPE* ]] || { echo "NAO: o diagnóstico não é REAL_CLIPE — nada aplicado (ver $R)"; exit 2; }
  T=$(grep -o "^TORNOZELO_APOIO_CLIPE=[0-9.]*" "$R" | cut -d= -f2)
  [[ "$T" =~ ^0\.0[3-8][0-9]*$ ]] && SOLA=$T || echo "AVISO: TORNOZELO_APOIO_CLIPE='$T' fora de 0,03–0,089 — uso 0.058"
fi
python -I "$D/aplicar_r14.py" testar || { echo "algum arquivo mudou ou já aplicado — nada feito"; exit 3; }
mkdir -p "$D/antes"; for a in "${ARQS[@]}"; do cp "$SC/$a" "$D/antes/$(basename "$a")"; done; echo "cópias de antes: $D/antes/"
python -I "$D/aplicar_r14.py" --sola "$SOLA" || { devolver; exit 5; }
python -I agentes_12-11/nevoa_altura/compilar.py "$SC/PesNoChao.cs" "$SC/PoseCalculadaGenies.cs" "$SC/Avatar/PesNoChaoNpc.cs" || { echo "não compila fora — devolvendo"; devolver; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; devolver; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada14 $(date +%H:%M): sola do Blender = $SOLA m (PesNoChao.ExtraSola no IK relativo e na pose calculada) + corrida dos moradores com voo (PesNoChaoNpc). Prova: bash $D/prova_depois.sh (Play da cidade)"
