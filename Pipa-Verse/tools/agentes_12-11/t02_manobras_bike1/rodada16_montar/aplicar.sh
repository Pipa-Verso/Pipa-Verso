#!/bin/bash
# t02 rodada16 (16/11) — MONTAR na BMX, em cima da rodada15. Pose aprovada intacta (Resources NÃO muda).
# Só o coordenador, trava do Unity, editor FORA do Play. Desfazer: bash aplicar.sh desfazer (volta à rodada15)
# patch16.py: Pedalar.cs (entrada 0,25 s suave + sola a cada quadro na entrada + mão chega por cima; clavícula ≤ 12° quando o braço não
# alcança; pegada 6 mm para fora da ponta interna da manopla, também no parado) e AjustesBike.cs (4 botões novos).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts; FP=$S/Pedalar.cs; FA=$S/Bike/AjustesBike.cs
D=agentes_12-11/t02_manobras_bike1/rodada16_montar; T=agentes_12-11/travas
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando ($r)"; exit 1; }
mkdir "$T/Pedalar.cs" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
mkdir "$T/AjustesBike.cs" || { rmdir "$T/Pedalar.cs"; echo "NAO: AjustesBike.cs com trava de outro"; exit 1; }
soltar() { rmdir "$T/Pedalar.cs" "$T/AjustesBike.cs" 2>/dev/null; }
mkdir -p "$D/antes_aplicar"
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes_aplicar/Pedalar.cs" ] && [ -f "$D/antes_aplicar/AjustesBike.cs" ] || { soltar; echo "sem antes_aplicar/"; exit 1; }
  cp "$D/antes_aplicar/Pedalar.cs" "$FP"; cp "$D/antes_aplicar/AjustesBike.cs" "$FA"
else
  cp "$FP" "$FA" "$D/antes_aplicar/"                  # relê do DISCO e guarda para desfazer
  PYTHONIOENCODING=utf-8 python "$D/patch16.py" "$FP" "$FA" || { soltar; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
soltar; echo "rodada16: Pedalar $(grep -c rodada16 "$FP") | AjustesBike $(grep -c rodada16 "$FA")"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T/Pedalar.cs" && mkdir "$T/AjustesBike.cs" && { cp "$D/antes_aplicar/Pedalar.cs" "$FP"; cp "$D/antes_aplicar/AjustesBike.cs" "$FA"; soltar; }
  bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada16 (montar: entrada, clavícula, pegada) $(date +%H:%M)"
