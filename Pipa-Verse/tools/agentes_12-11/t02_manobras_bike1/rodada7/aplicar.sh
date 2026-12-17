#!/bin/bash
# t02 rodada7 (avaliador Fase G, 13/11): ESTALO DO GUIDÃO AO POUSAR o bunny hop com A/D.
# Prova6 (faseG/t02_manobras_bike1_rodada6.txt, rodada6/play_prova6.txt): no ar o guidão fica reto (rodada6, Pedalar.cs:716), mas o
# `guidao` (entrada, Pedalar.cs:375) continua indo a ±1 com A/D. No 1º quadro depois do pouso (pul 1→0) AplicarGuidao() (Pedalar.cs:640)
# aplica guidao×ângulo de uma vez: o cotovelo de fora salta 133→159→177° (pulo D, braço esq.) e 132→156→167→177° (pulo A, braço dir.)
# em 2–3 quadros de 1/60 s = o guidão pula ~13° num quadro.
# Correção (edição mínima, só a linha 640): o guidão visível vai ao alvo com a MESMA velocidade máxima que já tem no chão
# (aj.guidaoVisualMax × aj.respostaGuidao = 20 × 10 = 200°/s, isto é, a velocidade do próprio `guidao` na linha 375). No pedalar normal
# nada muda (o alvo já anda no máximo a essa velocidade); no pouso o guidão volta ao esterço em ~4 quadros em vez de 1.
# Desfazer: bash aplicar.sh desfazer
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; D=agentes_12-11/t02_manobras_bike1/rodada7; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then cp "$D/antes/Pedalar.cs" "$F"; else
  cp "$F" "$D/antes/Pedalar.cs"
  PYTHONIOENCODING=utf-8 python - "$F" <<'PY' || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
import sys
p=sys.argv[1]; s=open(p,encoding='utf-8-sig',newline='').read()
a="void AplicarGuidao() => guidaoBike.Aplicar(guidao * Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))));"
n=s.count(a)
if n!=1: print("trecho achado",n,"vezes"); sys.exit(1)
novo=("void AplicarGuidao() => guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, guidao * Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))),"
      " aj.guidaoVisualMax * aj.respostaGuidao * Mathf.Min(Time.deltaTime, 0.1f)));   // t02 13/11 rodada7: sem estalo ao pousar (mesma velocidade máx. do guidão no chão)")
s=s.replace(a,novo)
open(p,'w',encoding='utf-8-sig',newline='').write(s); print("ok")
PY
fi
rmdir "$T"; grep -n "sem estalo ao pousar" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5; cp "$D/antes/Pedalar.cs" "$F"; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
echo "APLICADO t02 rodada7 guidão sem estalo no pouso $(date +%H:%M)"
