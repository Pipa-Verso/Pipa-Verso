#!/bin/bash
# t17 rodada19 — fora do Play, COM a trava do Unity (ver aplicar_r19.py): desfaz SÓ o balanço do quadril da rodada 18 (CorredorPipa.cs
# volta ao texto de antes; a pipa da rodada 18 no perseguicao_pipa.json FICA) + pé travado no apoio correndo (PesNoChaoNpc.cs). 0 error CS.
# Uso: bash aplicar.sh   |   bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada19; SC=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
ARQS=(Perseguicao/CorredorPipa.cs Avatar/PesNoChaoNpc.cs)
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() { n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }; }
devolver() { for a in "${ARQS[@]}"; do b=$(basename "$a"); [ -f "$D/antes/$b" ] && cp "$D/antes/$b" "$SC/$a"; done; }
mkdir -p agentes_12-11/travas "$D/antes"
TR=(); for a in "${ARQS[@]}"; do b=$(basename "$a"); mkdir agentes_12-11/travas/$b 2>/dev/null || { echo "trava do $b ocupada — nada feito"; for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t; done; exit 4; }; TR+=("$b"); done
trap 'for t in "${TR[@]}"; do rmdir agentes_12-11/travas/$t 2>/dev/null; done' EXIT
if [ "${1:-}" = "desfazer" ]; then devolver; compilar; echo "DESFEITO (de $D/antes/)"; exit 0; fi
python -I "$D/aplicar_r19.py" testar || { echo "algum arquivo mudou ou já aplicado — nada feito"; exit 3; }
for a in "${ARQS[@]}"; do cp "$SC/$a" "$D/antes/$(basename "$a")"; done; echo "cópias de antes: $D/antes/"
python -I "$D/aplicar_r19.py" || { devolver; exit 5; }
python -I agentes_12-11/nevoa_altura/compilar.py "$SC/Perseguicao/CorredorPipa.cs" "$SC/Avatar/PesNoChaoNpc.cs" || { echo "não compila fora — devolvendo"; devolver; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; devolver; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada19 $(date +%H:%M): balanço da r18 desfeito (pipa mantida) + pé travado no apoio correndo. Prova: bash $D/prova.sh (Play novo)"
