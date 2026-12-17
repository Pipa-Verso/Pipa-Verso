#!/bin/bash
# t02 rodada8 (avaliador Fase H, 13/11): ESTALO DO COTOVELO NO FIM DO PULO (pul 1→0) — só o coordenador roda, editor FORA do Play.
# Fase H (rodada7/play_prova7.txt): o guidão já vai a 3,3°/quadro (200°/s), mas o braço de FORA está quase esticado (149→177°) e ali o
# cotovelo anda ~5° por grau de guidão (GuidaoBike.Mao: IK de 2 ossos leva o pulso junto com a manopla) → +16/+11/+17°/quadro (limite 15).
# Não é a troca de pose PULO→pedalar: o braço de DENTRO, na mesma mistura (saiPulo), anda só −6°/quadro e o joelho ≤ 8°/quadro.
# Correção (edição mínima, SÓ Pedalar.cs:640 AplicarGuidao): (1) teto da velocidade do guidão = a do chão NESTA velocidade
# (ângulo visível × respostaGuidao = 15,1 × 10 = 151°/s a 4,5 m/s; era 200°/s fixo = mais rápido que o próprio pedalar) e
# (2) metade disso enquanto saiPulo > 0 (8 quadros da saída do pulo) → ~1,26°/quadro → cotovelo ≈ 6–7°/quadro.
# Pedalar normal: nada muda (o alvo guidao × ângulo já anda no máximo ângulo × respostaGuidao). Desfazer: bash aplicar.sh desfazer
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; D=agentes_12-11/t02_manobras_bike1/rodada8; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then [ -f "$D/antes/Pedalar.cs" ] || { rmdir "$T"; echo "sem antes/Pedalar.cs"; exit 1; }; cp "$D/antes/Pedalar.cs" "$F"; else
  cp "$F" "$D/antes/Pedalar.cs"
  PYTHONIOENCODING=utf-8 python - "$F" <<'PY' || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
import sys
p=sys.argv[1]; s=open(p,encoding='utf-8-sig',newline='').read()
a="void AplicarGuidao() => guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, guidao * Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida))), aj.guidaoVisualMax * aj.respostaGuidao * Mathf.Min(Time.deltaTime, 0.1f)));   // t02 13/11 rodada7: sem estalo ao pousar (mesma velocidade máx. do guidão no chão)"
n=s.count(a)
if n!=1: print("trecho achado",n,"vezes"); sys.exit(1)
novo=("void AplicarGuidao() { float ang = Mathf.Lerp(aj.guidaoVisualMax, aj.guidaoVisualMin, Mathf.Clamp01(Mathf.Abs(v) / Mathf.Max(0.1f, velRapida)));"
      " guidaoBike.Aplicar(Mathf.MoveTowards(guidaoBike.Angulo, guidao * ang, ang * aj.respostaGuidao * (saiPulo > 0.001f ? 0.5f : 1f) * Mathf.Min(Time.deltaTime, 0.1f))); }"
      "   // t02 13/11 rodada8: velocidade do guidão = a do chão NESTA velocidade (ang × respostaGuidao; era 200°/s fixo) e metade na saída do pulo (saiPulo): sem estalo do cotovelo ao pousar")
s=s.replace(a,novo)
open(p,'w',encoding='utf-8-sig',newline='').write(s); print("ok")
PY
fi
rmdir "$T"; grep -n "rodada8" "$F" | cut -c1-160
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T" && { cp "$D/antes/Pedalar.cs" "$F"; rmdir "$T"; }; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada8 guidão (velocidade do chão, metade na saída do pulo) $(date +%H:%M)"
