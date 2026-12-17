#!/bin/bash
# t02 rodada6 (avaliador Fase F, 13/11): no BUNNY HOP com A/D o guidão esterçava 15° (AplicarGuidao) e a manopla de fora saía do
# alcance do braço: o cotovelo do clipe chega a 177° (reto) a ~0,17 s da decolagem e o IK de 2 ossos (GuidaoBike.Mao) não alcança →
# pulso a até 22–23 mm da posição na manopla (prova5: 124 → 145/147 mm; pulo D = braço ESQ, pulo A = braço DIR).
# Correção (mesma regra da t31 nas manobras, Pedalar.cs:677-679 "as mãos do clipe são do guidão reto"): durante o pulo o guidão
# volta a reto em 0,15 s; a curva no ar continua pelo yaw + inclinação (corpo e bike juntos). Edição mínima em Pedalar.cs (ramo pulando).
# Desfazer: bash aplicar.sh desfazer
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; D=agentes_12-11/t02_manobras_bike1/rodada6; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then cp "$D/antes/Pedalar.cs" "$F"; else
  cp "$F" "$D/antes/Pedalar.cs"
  PYTHONIOENCODING=utf-8 python - "$F" <<'PY' || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
import sys,re
p=sys.argv[1]; s=open(p,encoding='utf-8-sig',newline='').read()
a=r"(basePulo \* \(Vector3\.up \* AlturaPulo\(qP\)\), rotPulo\);\r?\n(\s*))bike\.Girar\(theta, roda\); AplicarGuidao\(\);"
n=len(re.findall(a,s))
if n!=1: print("trecho achado",n,"vezes"); sys.exit(1)
novo=r"\1bike.Girar(theta, roda); guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, 0f, aj.guidaoVisualMax / 0.15f * Mathf.Min(Time.deltaTime, 0.1f)));   // t02 13/11: guidão reto no pulo (mãos do clipe são do guidão reto; esterçado o braço não alcança a manopla)"
s=re.sub(a,novo,s)
open(p,'w',encoding='utf-8-sig',newline='').write(s); print("ok")
PY
fi
rmdir "$T"; grep -n "guidão reto no pulo" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5; cp "$D/antes/Pedalar.cs" "$F"; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
echo "APLICADO t02 rodada6 guidão reto no pulo $(date +%H:%M)"
