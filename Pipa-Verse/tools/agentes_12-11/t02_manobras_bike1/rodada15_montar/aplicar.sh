#!/bin/bash
# t02 rodada15 (16/11) — MONTAR na BMX: correção no JOGO, pose aprovada intacta (Resources/pose_montar_bmx.json NÃO muda).
# Só o coordenador roda, com a trava do Unity (.trava_unity + fila) e o editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# patch15.py (relê os 3 arquivos do DISCO, troca só trechos únicos; aborta se algum trecho mudou):
#   Pedalar.cs            — clipe espera no q0 até o peso da entrada = 1; ritmo limitado por junta (aj.velJuntaMontar); SolaNoChao e
#                           mãos na pegada (IK) também no clipe do montar/descer.
#   AjustesBike.cs        — campo novo velJuntaMontar = 1080 °/s.
#   PoseCalculadaGenies.cs — método novo OssosNoQuadro (nada existente muda).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
FP=$S/Pedalar.cs; FA=$S/Bike/AjustesBike.cs; FG=$S/PoseCalculadaGenies.cs
D=agentes_12-11/t02_manobras_bike1/rodada15_montar; T=agentes_12-11/travas
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando ($r)"; exit 1; }
mkdir "$T/Pedalar.cs" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
mkdir "$T/AjustesBike.cs" || { rmdir "$T/Pedalar.cs"; echo "NAO: AjustesBike.cs com trava de outro"; exit 1; }
mkdir "$T/PoseCalculadaGenies.cs" || { rmdir "$T/Pedalar.cs" "$T/AjustesBike.cs"; echo "NAO: PoseCalculadaGenies.cs com trava de outro"; exit 1; }
soltar() { rmdir "$T/Pedalar.cs" "$T/AjustesBike.cs" "$T/PoseCalculadaGenies.cs" 2>/dev/null; }
mkdir -p "$D/antes_aplicar"
if [ "$1" = "desfazer" ]; then
  for f in Pedalar.cs AjustesBike.cs PoseCalculadaGenies.cs; do [ -f "$D/antes_aplicar/$f" ] || { soltar; echo "sem antes_aplicar/$f"; exit 1; }; done
  cp "$D/antes_aplicar/Pedalar.cs" "$FP"; cp "$D/antes_aplicar/AjustesBike.cs" "$FA"; cp "$D/antes_aplicar/PoseCalculadaGenies.cs" "$FG"
else
  cp "$FP" "$FA" "$FG" "$D/antes_aplicar/"            # relê do DISCO (outro agente pode ter mudado) e guarda para desfazer
  PYTHONIOENCODING=utf-8 python "$D/patch15.py" "$FP" "$FA" "$FG" || { soltar; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
soltar; echo "rodada15: Pedalar $(grep -c rodada15 "$FP") | AjustesBike $(grep -c rodada15 "$FA") | PoseCalculadaGenies $(grep -c rodada15 "$FG")"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T/Pedalar.cs" && mkdir "$T/AjustesBike.cs" && mkdir "$T/PoseCalculadaGenies.cs" && {
    cp "$D/antes_aplicar/Pedalar.cs" "$FP"; cp "$D/antes_aplicar/AjustesBike.cs" "$FA"; cp "$D/antes_aplicar/PoseCalculadaGenies.cs" "$FG"; soltar; }
  bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada15 (montar: entrada inteira, ritmo por junta, sola e mãos no clipe) $(date +%H:%M)"
