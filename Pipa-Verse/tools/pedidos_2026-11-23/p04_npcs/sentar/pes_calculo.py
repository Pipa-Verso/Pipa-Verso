# 26/11/2026 (P04 SENTAR): ESTIMATIVA fora do Unity de quanto falta para o pe de quem senta chegar ao chao, por NPC.
# AVISO: o despejo so tem a MALHA (vertices por regiao), nao os ossos. As medidas de perna abaixo saem da malha sentada e tem erro de ~2 cm:
#   coxa   = extensao dos vertices da coxa ao longo da frente do NPC;
#   canela = do topo dos vertices da canela (joelho) ate o tornozelo (topo dos vertices do pe), ao longo do eixo principal da canela;
#   pe     = extensao dos vertices do pe ao longo da frente; altura do pe = topo do pe - sola;
#   inclinacao da canela = angulo do eixo principal da canela com a vertical (pe recolhido para tras = canela inclinada).
# Ganhos possiveis, sem escalar a cadeira (modelo simples, so para ordem de grandeza):
#   A) canela a prumo: canela x (1 - cos(inclinacao));
#   B) ponta do pe (tornozelo 35 graus para baixo, calcanhar levantado): 0,62 x pe x sen(35);
#   C) sentar na borda com a coxa caindo 15 graus: coxa x sen(15)  (o quadril nao desce: a pelve fica no tampo).
# Residuo = sola no ar - (A + B + C), nunca negativo. Uso (pasta medidas/): python -I ../sentar/pes_calculo.py <tag> [<tag2>]
import glob, math, os, sys, collections
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import juiz


def eixo(v):
    w, vec = np.linalg.eigh(np.cov((v - v.mean(0)).T))
    return vec[:, -1]


for tag in sys.argv[1:]:
    visto = {}
    for f in sorted(glob.glob("sentado_" + tag + "_*.json"), key=os.path.getmtime):
        d, P, R, A, AT = juiz.carregar(f)
        if len(P) == 0 or juiz.coxa_graus(P, R) < 55:
            continue
        visto[d["nome"]] = (d, P, R, A, AT)
    for nome, (d, P, R, A, AT) in sorted(visto.items()):
        fr = np.array(d["frente"], float); fr[1] = 0; fr /= np.linalg.norm(fr)
        chao = d["raiz"][1] if d.get("tipo") == "cadeira" else min(d["raiz"][1], P[R == "pe"][:, 1].min())
        pe, can, cox = P[R == "pe"], P[R == "canela"], P[R == "coxa"]
        if len(pe) < 20 or len(can) < 20 or len(cox) < 20:
            continue
        sola = pe[:, 1].min() - chao
        # uma perna só (a esquerda/direita misturadas alargam as medidas): fica com o lado de x maior no referencial do NPC
        lado = np.cross(np.array([0, 1.0, 0]), fr)
        def um(v):
            x = (v - v.mean(0)) @ lado
            return v[x > 0] if (x > 0).sum() > 10 else v
        pe1, can1, cox1 = um(pe), um(can), um(cox)
        coxa = float((cox1 @ fr).max() - (cox1 @ fr).min())
        e = eixo(can1); incl = math.degrees(math.acos(min(1.0, abs(e[1]))))
        canela = float(((can1 - can1.mean(0)) @ e).max() - ((can1 - can1.mean(0)) @ e).min())
        pe_len = float((pe1 @ fr).max() - (pe1 @ fr).min())
        tampo = juiz.tampo(A, AT); ya = float(np.mean([t[:, 1].mean() for t in tampo])) - chao if tampo is not None else float("nan")
        gA = canela * (1 - math.cos(math.radians(incl)))
        gB = 0.62 * pe_len * math.sin(math.radians(35))
        gC = coxa * math.sin(math.radians(15))
        res = max(0.0, sola - gA - gB - gC)
        n = nome.encode("ascii", "replace").decode()
        print(f"{tag} | {n} | tampo {ya*1000:.0f} mm | coxa {coxa*1000:.0f} canela {canela*1000:.0f} (inclinada {incl:.0f} graus) pe {pe_len*1000:.0f} mm | sola no ar {sola*1000:+.0f} mm | ganhos A {gA*1000:.0f} + B {gB*1000:.0f} + C {gC*1000:.0f} = {(gA+gB+gC)*1000:.0f} mm | residuo {res*1000:.0f} mm | {'FECHA (estimativa)' if res <= 0.008 else 'NAO fecha'}")
