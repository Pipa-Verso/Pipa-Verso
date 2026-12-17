#!/bin/bash
# t17 rodada22 — fora do Play, COM a trava do Unity; depois Play NOVO → bash prova.sh. Só PesNoChao.cs (aplicar_r22.py): desfaz a rodada 21
# (o "pé apoiado sobe na hora" piorou o degrau 18,8 → 36,8 mm) e põe a chave de prova T17CompensaSalto (padrão true = nada muda no jogo).
# A pipa da rodada 21 (giro z −10°) fica.
# Uso: bash aplicar.sh   |   bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada22; CS=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/perseguicao_pipa.json
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() { n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }; }
mkdir -p agentes_12-11/travas "$D/antes"
mkdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null || { echo "trava do PesNoChao.cs ocupada — nada feito"; exit 4; }
trap 'rmdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null' EXIT
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/PesNoChao.cs" ] && cp "$D/antes/PesNoChao.cs" "$CS"; [ -f "$D/antes/perseguicao_pipa.json" ] && cp "$D/antes/perseguicao_pipa.json" "$J"; compilar; echo "DESFEITO"; exit 0
fi
python -I "$D/aplicar_r22.py" testar || { echo "PesNoChao.cs mudou ou já aplicado — nada feito"; exit 3; }
cp "$CS" "$D/antes/PesNoChao.cs"; cp "$J" "$D/antes/perseguicao_pipa.json"; echo "cópias de antes: $D/antes/"
# (b) PesNoChao
python -I "$D/aplicar_r22.py" || exit 5
python -I agentes_12-11/nevoa_altura/compilar.py "$CS" || { echo "não compila fora — devolvendo"; cp "$D/antes/PesNoChao.cs" "$CS"; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; cp "$D/antes/PesNoChao.cs" "$CS"; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada22 $(date +%H:%M): rodada 21 desfeita + chave T17CompensaSalto. Próximo: Play novo → bash $D/prova.sh"
