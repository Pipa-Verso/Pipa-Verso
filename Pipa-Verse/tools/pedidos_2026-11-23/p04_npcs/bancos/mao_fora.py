# -*- coding: utf-8 -*-
"""P04 (25/11, ordem do coordenador): no banco, a MÃO sai do tampo pela POSE DO BRAÇO, sem empurrar o corpo. Fora do Unity, com a pele real
(medidas/pele_*.json) e a solução do corpo do skin_coxa (coxa θ, avanço f, subida s):
  - o braço inteiro do lado que entra (ArmTwist*, ForeArmTwist*, Hand e dedos) gira em ABDUÇÃO (para fora, eixo = frente do corpo) em volta do
    ombro (ArmTwist1), 0…25° de 1 em 1, até 0 vértices dentro do banco; o cotovelo não muda (giro rígido), o ombro_abd muda θ;
  - Biomecanica: ombro_abd −30…180 (o giro é para FORA), cotovelo 0…145 (inalterado).
Imprime MEDIU, vértices dentro por região antes e depois, e o menor θ que zera. Uso:
  python -I mao_fora.py <altura do assento> <pele.json> <coxa°> <avanço m> <subida m> [SUBIDA_MAX]"""
import sys, os, math, collections
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
import importlib.util
spec = importlib.util.spec_from_file_location("sk", os.path.join(AQUI, "skin_coxa.py")); sk = importlib.util.module_from_spec(spec); spec.loader.exec_module(sk)

def girar(W, ids, piv, eixo, th):
    k = eixo / np.linalg.norm(eixo); c, s = math.cos(th), math.sin(th)
    R = c * np.eye(3) + s * np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]) + (1 - c) * np.outer(k, k)
    T = np.eye(4); T[:3, :3] = R; T[:3, 3] = piv - R @ piv
    W2 = list(W)
    for i in ids: W2[i] = T @ W[i]
    return W2

def main():
    assento, arq = float(sys.argv[1]), sys.argv[2]; coxa, f, s = math.radians(float(sys.argv[3])), float(sys.argv[4]), float(sys.argv[5])
    d, W, nomes, pai, peles, A, AT = sk.carregar(arq); g = sk.an.Paridade(A, AT)
    if len(A) == 0: print("ABORTA: despejo sem a malha do assento"); sys.exit(2)
    fw = np.array(d["frente"], float); fw[1] = 0; fw /= np.linalg.norm(fw); lat = np.cross([0, 1, 0], fw)
    W1 = sk.coxa_alta(W, nomes, pai, coxa, lat) if coxa else W
    desl = fw * f + np.array([0, s, 0])
    def contar(Wx):
        P, dom = sk.pele(Wx, peles); dn = g.dentro(P + desl)
        return int(dn.sum()), collections.Counter(sk.base(nomes[o]) if o >= 0 else "?" for o in dom[dn])
    n0, reg0 = contar(W1)
    print(f"MEDIU {sum(len(p[0]) for p in peles)} vértices | antes: {n0} dentro {dict(reg0.most_common(5))}")
    lados = [l for l in ("Left", "Right") if any(k.startswith(l + "Hand") or k.startswith(l + "ForeArm") or k.startswith(l + "Arm") for k in reg0)]
    if n0 == 0: print("ESCOLHIDO: 0° (nada dentro)"); return
    if not lados or any(not (k.startswith("Left") or k.startswith("Right")) or not any(x in k for x in ("Hand", "Arm")) for k in reg0):
        print("ABORTA: há região fora do braço dentro do banco — não é caso de mão"); sys.exit(3)
    for lado in lados:
        modo = os.environ.get("MODO", "ombro")   # ombro = abdução do braço inteiro; cotovelo = dobra o antebraço (eixo lateral)
        ombro = next((i for i, n in enumerate(nomes) if sk.base(n) == lado + ("ForeArmTwist1" if modo == "cotovelo" else "ArmTwist1")), None)
        if ombro is None: print(f"ABORTA: sem {lado}ArmTwist1"); sys.exit(4)
        braco = {i for i, n in enumerate(nomes) if any(sk.base(n).startswith(lado + x) for x in (("ForeArm", "Hand") if modo == "cotovelo" else ("ArmTwist", "ForeArm", "Hand")))}
        for i in list(braco): braco |= sk.filhos(pai, i)
        piv = W1[ombro][:3, 3]
        # "para fora": o sinal que AFASTA a mão do eixo do corpo
        mao = next(i for i, n in enumerate(nomes) if sk.base(n) == lado + "Hand"); quadril = np.array(d["quadril"], float)
        eixo_g = lat if modo == "cotovelo" else fw; sinal = 1
        for sg in (1, -1):
            Wt = girar(W1, braco, piv, eixo_g, sg * math.radians(5))
            if modo == "cotovelo":
                if Wt[mao][1, 3] > W1[mao][1, 3]: sinal = sg; break      # a mão SOBE (o cotovelo dobra)
            else:
                dl = (Wt[mao][:3, 3] - quadril) @ lat; d0 = (W1[mao][:3, 3] - quadril) @ lat
                if abs(dl) > abs(d0): sinal = sg; break
        for graus in range(1, 26):
            Wt = girar(W1, braco, piv, eixo_g, sinal * math.radians(graus)); n, reg = contar(Wt)
            if modo == "cotovelo":
                a_ = W1[ombro][:3, 3] - next(W1[i][:3, 3] for i, nn in enumerate(nomes) if sk.base(nn) == lado + "ArmTwist1")
                b_ = Wt[mao][:3, 3] - Wt[ombro][:3, 3]
                flex = math.degrees(math.acos(np.clip(a_ @ b_ / np.linalg.norm(a_) / np.linalg.norm(b_), -1, 1)))
                if flex > 145: print(f"cotovelo {flex:.0f}° > 145: para"); break
            sobe = (Wt[mao][:3, 3] - W1[mao][:3, 3])[1] * 100
            print(f"{lado} braço +{graus}° para fora: {n} dentro {dict(reg.most_common(3))} | mão sobe {sobe:.1f} cm | {'cotovelo +%d°' % graus if modo == 'cotovelo' else 'ombro_abd +%d° (lei −30…180), cotovelo inalterado' % graus}")
            if n == 0: print(f"ESCOLHIDO: {lado} +{graus}°"); W1 = Wt; break
        else: print(f"SEM SOLUÇÃO até 25° no braço {lado}"); sys.exit(5)

if __name__ == "__main__": main()
