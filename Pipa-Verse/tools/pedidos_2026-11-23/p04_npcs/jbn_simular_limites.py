# 26/11/2026 (ANDAR_NPCS): SIMULA, sem Unity, os limites de junta do LimitePernasNpc sobre os quadros já gravados (jbn_*.csv) e roda a classe Biomecanica
# original antes e depois — para saber, antes do Play, quantas medidas fora o limitador tira no CORRER e na PELADA e quanto o pé desce.
# Mesma ordem e mesmas contas do C# (jbn/pacote/LimitePernasNpc.cs): quadril (extensão −20, rotação ±60) -> joelho (hiperextensão 5, flexão 140) ->
# tornozelo (−20…+35) -> pé fora do plano (±45) -> ombro (flexão −55). Cada passo gira só os ossos abaixo da junta, só o que passa do limite.
# Uso: python -I -X utf8 jbn_simular_limites.py <csv> [<csv> ...]    (quadros com clipe real correr/andar_jogador ou rótulo idle_peso com o corpo andando)
import os, sys, csv, math, collections
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
fonte = open(os.path.join(AQUI, "jb_analisar.py"), encoding="utf-8").read().rsplit("\nmain()", 1)[0]
ns = {}; exec(compile(fonte, "jb_analisar.py", "exec"), ns)
Esqueleto, Biomecanica, LIMITES, base, Vector, Matrix = ns["Esqueleto"], ns["Biomecanica"], ns["LIMITES"], ns["base"], ns["Vector"], ns["Matrix"]


def rodar(eixo, graus):
    e = eixo / (np.linalg.norm(eixo) or 1.0); a = math.radians(graus); K = np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]])
    return np.eye(3) + math.sin(a) * K + (1 - math.cos(a)) * (K @ K)


def girar(esq, ossos, pivo, eixo, graus, matrizes=()):
    R = rodar(eixo, graus); p0 = esq.pose.bones[pivo].head.v.copy()
    for o in ossos: b = esq.pose.bones[o]; b.head = Vector(p0 + R @ (b.head.v - p0))
    for o in matrizes: b = esq.pose.bones[o]; b.matrix = Matrix(R @ b.matrix.m)


def melhor(esq, bio, chave, alvo, ossos, pivo, eixo, falta, matrizes=()):
    """gira ±falta em volta do eixo e fica com o sentido que leva a medida `chave` para perto de `alvo`."""
    guarda = {o: (esq.pose.bones[o].head.v.copy(), esq.pose.bones[o].matrix.m.copy()) for o in set(ossos) | set(matrizes)}
    res = []
    for s in (1, -1):
        girar(esq, ossos, pivo, eixo, s * falta, matrizes); res.append((abs(bio.medir()[chave] - alvo), s))
        for o, (h, m) in guarda.items(): esq.pose.bones[o].head = Vector(h.copy()); esq.pose.bones[o].matrix = Matrix(m.copy())
    girar(esq, ossos, pivo, eixo, min(res)[1] * falta, matrizes)


def limitar(esq, bio):
    P = esq.pose.bones
    # extensão do quadril SEM mover o pé: só o osso da pelve inclina (coluna e coxas ficam onde estão), o que falta para a coxa mais estendida
    fp, rp, upp = bio._frame("Hips"); m = bio.medir(); falta = max([-20 - m[l + "_quadril_flex"] for l in ("Right", "Left") if -90 < m[l + "_quadril_flex"] < -20] or [0])
    if falta > 0:
        ch = "Right_quadril_flex" if m["Right_quadril_flex"] <= m["Left_quadril_flex"] else "Left_quadril_flex"; h0 = P["Hips"].matrix.m.copy(); res = []
        for sg in (1, -1):
            P["Hips"].matrix = Matrix(rodar(rp.v, sg * falta) @ h0); res.append((abs(bio.medir()[ch] + 20), sg))
        P["Hips"].matrix = Matrix(rodar(rp.v, min(res)[1] * falta) @ h0)
    for l in ("Right", "Left"):
        UL, LL, FT, TO = l + "UpLeg", l + "Leg", l + "Foot", l + "ToeBase"
        fp, rp, upp = bio._frame("Hips")
        m = bio.medir(); f = m[l + "_quadril_flex"]
        ab = m[l + "_quadril_abd"]
        if ab > 60 or ab < -25: melhor(esq, bio, l + "_quadril_abd", 60 if ab > 60 else -25, [LL, FT, TO], UL, fp.v, abs(ab - (60 if ab > 60 else -25)))
        m = bio.medir(); r = m[l + "_quadril_rot"]
        if abs(r) > 60: melhor(esq, bio, l + "_quadril_rot", math.copysign(60, r), [FT, TO], UL, (P[LL].head - P[UL].head).v, abs(r) - 60)
        m = bio.medir(); t = (P[LL].head - P[UL].head).v; s = (P[FT].head - P[LL].head).v
        if m[l + "_joelho_hiperext"] > 5: melhor(esq, bio, l + "_joelho_hiperext", 5, [FT, TO], LL, np.cross(t, s), m[l + "_joelho_hiperext"] - 5)
        elif m[l + "_joelho_flex"] > 140: melhor(esq, bio, l + "_joelho_flex", 140, [FT, TO], LL, np.cross(t, s), m[l + "_joelho_flex"] - 140)
        m = bio.medir(); tz = m[l + "_tornozelo"]; s = (P[FT].head - P[LL].head).v; g = (P[TO].head - P[FT].head).v
        if tz < -20 or tz > 35: melhor(esq, bio, l + "_tornozelo", -20 if tz < -20 else 35, [TO], FT, np.cross(s, g), abs(tz - (-20 if tz < -20 else 35)))
        m = bio.medir(); jr = m[l + "_joelho_rot"]
        if abs(jr) > 45:
            s = (P[FT].head - P[LL].head).v; h0 = P[TO].head.v.copy(); ok = False
            for gg in np.arange(0.5, 90.5, 0.5):
                for sg in (1, -1):
                    girar(esq, [TO], FT, s, sg * gg)
                    if abs(bio.medir()[l + "_joelho_rot"]) <= 45: ok = True; break
                    P[TO].head = Vector(h0.copy())
                if ok: break
        A, FA, HD, MD = l + "Arm", l + "ForeArm", l + "Hand", l + "HandMiddle1"
        m = bio.medir(); of = m[l + "_ombro_flex"]
        if of < -55:
            fc, rc, upc = bio._frame("Spine2"); melhor(esq, bio, l + "_ombro_flex", -55, [FA, HD, MD], A, rc.v, -55 - of, matrizes=[FA])


def main():
    for arq in sys.argv[1:]:
        bios = {}; T = collections.OrderedDict()
        for L in csv.DictReader(open(arq, encoding="utf-8"), delimiter=";"):
            if L["fase"].startswith("REST"):
                e = Esqueleto()
                if e.por(L): bios[L["fase"][5:]] = (e, Biomecanica(e))
                continue
            n = L["fase"][4:]
            if n not in bios or "CLIPE CRU" in n: continue
            real = L["acao_pipa"]; grupo = "correr" if real == "correr" else "andar_jogador" if real == "andar_jogador" else "pelada (idle_peso + clipes PES)" if real == "idle_peso" and any(k in n for k in ("Malandro", "Pedestre", "Adolescente", "Jovem", "Moradora", "Passeante")) else None
            if grupo is None: continue
            e, b = bios[n]
            if not e.por(L): continue
            m0 = b.medir(); f0 = b.fora(m0); pe0 = min(e.pose.bones[o].head.v[1] for o in ("RightFoot", "RightToeBase", "LeftFoot", "LeftToeBase"))
            limitar(e, b); limitar(e, b)
            m1 = b.medir(); f1 = b.fora(m1); pe1 = min(e.pose.bones[o].head.v[1] for o in ("RightFoot", "RightToeBase", "LeftFoot", "LeftToeBase"))
            d = T.setdefault((grupo, n), {"q": 0, "f0": 0, "f1": 0, "resta": collections.Counter(), "desce": [], "antes": collections.Counter()})
            d["q"] += 1; d["f0"] += len(f0); d["f1"] += len(f1); d["desce"].append(pe1 - pe0)
            for k, v, _ in f0: d["antes"][base(k)] += 1
            for k, v, _ in f1: d["resta"][base(k)] += 1
        print(f"== {os.path.basename(arq)} — SIMULAÇÃO do limitador (classe Biomecanica antes -> depois)")
        for (g, n), d in T.items():
            if d["f0"] == 0 and d["f1"] == 0: continue
            print(f"   {g} | {n}: quadros {d['q']}; fora {d['f0']} -> {d['f1']}; osso do pé mais baixo: muda de {min(d['desce']) * 1000:+.0f} a {max(d['desce']) * 1000:+.0f} mm"
                  + (f"; antes: {dict(d['antes'].most_common(6))}" if d["antes"] else "") + (f"; RESTA: {dict(d['resta'].most_common(6))}" if d["resta"] else ""))


main()
