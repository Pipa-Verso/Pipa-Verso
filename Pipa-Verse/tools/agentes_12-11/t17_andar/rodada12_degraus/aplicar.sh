#!/bin/bash
# t17 rodada12 — PesNoChao.cs: IK relativo do "andar_jogador": a sola do apoio encosta (+4 mm, como parado) em vez de ficar 19–22 mm dentro do chão (ver aplicar_pes.py). Translação vertical do corpo todo; passada/centros/deslize iguais. 6 trechos; outras animações iguais. Requer a rodada 11 aplicada.
# Só o coordenador roda, COM a trava do Unity e o editor FORA do Play.   Uso: bash aplicar.sh     Desfazer: bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada12_degraus
CS=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() {
  n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }
}
mkdir -p agentes_12-11/travas
mkdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null || { echo "trava do PesNoChao.cs ocupada — nada feito"; exit 4; }
trap 'rmdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null' EXIT
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/PesNoChao.cs" ] || { echo "sem $D/antes/PesNoChao.cs"; exit 1; }
  cp "$D/antes/PesNoChao.cs" "$CS"; compilar; cmp -s "$D/antes/PesNoChao.cs" "$CS" && echo "DESFEITO (cmp igual ao antes)"; exit 0
fi
# relê do disco: o texto tem de bater (outro agente pode ter mudado o arquivo)
python -I "$D/aplicar_pes.py" testar || { echo "PesNoChao.cs mudou ou já aplicado — nada feito"; exit 3; }
mkdir -p "$D/antes"; cp "$CS" "$D/antes/PesNoChao.cs"; echo "cópia de antes: $D/antes/PesNoChao.cs"
python -I "$D/aplicar_pes.py" || exit 5
python -I agentes_12-11/nevoa_altura/compilar.py "$CS" || { echo "não compila fora do Unity — devolvendo"; cp "$D/antes/PesNoChao.cs" "$CS"; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo o PesNoChao.cs de antes"; cp "$D/antes/PesNoChao.cs" "$CS"; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada12 $(date +%H:%M): sola do IK relativo no chão (PesNoChao). Prova (Play da cidade): bash $D/prova.sh (degraus) + a prova.sh já roda também a do plano (rodada10_andar/prova.sh: tem de continuar T17_PROVA10=PASSOU)"
