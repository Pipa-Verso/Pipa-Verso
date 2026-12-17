#!/bin/bash
# t17 rodada7 (v2) — corrige o pé escorregando do andar_jogador no Play: edição MÍNIMA no PesNoChao.cs (IK de pés do jogador).
# Com "andar_jogador" o PesNoChao deixa a perna de apoio ir a 100 % (antes 97 %: baixava o quadril ~2 cm e prendia no piso o pé
# que ainda estava terminando o balanço). Nada em FBX/.anim (o andar_jogador da rodada 6 fica). Animação visível: a APROVADA.
# Só o coordenador roda, COM a trava do Unity.  Uso: bash aplicar.sh     Desfazer: bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada7_andar
CS=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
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
  cp "$D/antes/PesNoChao.cs" "$CS"; compilar; echo "DESFEITO"; exit 0
fi
python "$D/aplicar_pes.py" testar || { echo "PesNoChao.cs mudou (texto não bate) — nada feito"; exit 3; }
mkdir -p "$D/antes"; cp "$CS" "$D/antes/PesNoChao.cs"
python "$D/aplicar_pes.py" || exit 5
if ! compilar; then echo "ERRO CS — devolvendo o PesNoChao.cs de antes"; cp "$D/antes/PesNoChao.cs" "$CS"; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada7: PesNoChao deixa a perna do andar_jogador ir a 100 %. Prova: bash $D/prova.sh (Play da cidade)."
