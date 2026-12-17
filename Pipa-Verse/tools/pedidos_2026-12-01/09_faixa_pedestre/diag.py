# Item 9 — diagnóstico (só leitura): para cada perna que ficou sem faixa, qual regra falha em cada passo do deslize.
import math
from shapely.geometry import Point, LineString
def diag(g):
    PV = g["PV"]; JUNC = g["JUNC"]; larg = g["larg_pista"]; _tang = g["_tang"]; _pt = g["_pt"]; _s_ok = g["_s_ok"]
    BORDA = g["BORDA_ASF"]; CALC = g["CALC_FTP"]
    for j in JUNC:
        if "rot" in j: continue
        for pe in j["pernas"]:
            v = pe["via"]; w = larg(v["classe"]); sgn = pe["sgn"]; s0 = pe["t"] + sgn * (j["raio"] + 1.0 + PV.FTP_LARG / 2)
            ent = [l for l in g["LOG_FTP"] if l["j"] == [round(j["p"][0], 1), round(j["p"][1], 1)] and l["via"] == v["nome"]]
            if not ent or all(l["ok"] for l in ent): continue
            print("PERNA SEM FAIXA", v["nome"], v["classe"], "nó", [round(c, 1) for c in j["p"]], "raio", j["raio"], "w", w)
            for k in range(0, 41, 4):
                s = s0 + sgn * 0.5 * k
                if not (_s_ok(v, s - 2) and _s_ok(v, s + 2)): print("   s+%.1f fora da via" % (0.5 * k)); break
                t1, t2 = _tang(v, s - 2), _tang(v, s + 2); giro = math.degrees(math.acos(max(-1, min(1, t1[0] * t2[0] + t1[1] * t2[1]))))
                p = _pt(v, s); t = _tang(v, s); u = (sgn * t[0], sgn * t[1]); n = (-u[1], u[0]); r = []
                for lado in (1, -1):
                    pc = (p.x + n[0] * lado * w / 2, p.y + n[1] * lado * w / 2)
                    db = BORDA.distance(Point(pc))
                    atras = LineString([(pc[0] + n[0] * lado * 0.10, pc[1] + n[1] * lado * 0.10), (pc[0] + n[0] * lado * 1.60, pc[1] + n[1] * lado * 1.60)])
                    dc = CALC.distance(Point(pc))
                    r.append("borda %.2f calc %s(%.2f)" % (db, "S" if atras.intersects(CALC) else "N", dc))
                print("   s+%4.1f giro %.1f° | %s" % (0.5 * k, giro, " | ".join(r)))
