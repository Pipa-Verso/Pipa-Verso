# 2B-reu: mede em TODO quadro quanto cada braço/mão entra no corpo ou no outro braço (colisao.py, malha do jogo) e grava
# o afastamento necessário da mão (vetor), SUAVIZADO no tempo (sem tranco), em desvios_maos.json. Depois: gerar de novo.
import bpy, json, math, time
from mathutils import Vector
B_ = "D:/Pipa Verse/Pipa-Verse/tools/reu/"
_nc = {}
exec(open(B_ + "conferir_reu.py", encoding="utf-8").read(), _nc)
G = _nc["G"]; sc = bpy.context.scene
ARQ = B_ + "desvios_maos.json"
Q_GIRA, Q_ARR, Q_PUX, CIC = 60, 108, 162, 30
def canon(f):
    if Q_GIRA + 24 <= f < Q_ARR: return f - 24
    if Q_PUX + CIC <= f: return Q_PUX + (f - Q_PUX) % CIC
    return f
def _iter(saida, folga=0.003):
    act = bpy.data.actions[globals().get("ACAO", "reu_completo")]
    _nc["modo"]("rapido")
    C = _nc["malha_corpo_unica"]()
    g = dict(_nc); g.update(CORPO=C, P=G.pose.bones, W=G.matrix_world, PH=lambda b: G.matrix_world @ G.pose.bones[b].head)
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py", encoding="utf-8").read(), g)
    G.animation_data.action = act; G.animation_data.action_slot = act.slots[0]
    q0, q1 = map(int, act.frame_range)
    ant = {}
    if __import__("os").path.exists(ARQ):
        for k, v in json.load(open(ARQ)).items(): ant[k] = Vector(v)
    novo = {}
    for f in range(q0, q1 + 1):
        sc.frame_set(f)
        m = g["medir_todos"]()
        for l in ("Left", "Right"):
            r = m["braco_" + l]; d = Vector()
            for alvo in ("corpo", "membro"):
                pen, nrm, n, fundo = r[alvo]
                if pen > 0 and nrm.length > 0:
                    k = 0.5 if alvo == "membro" else 1.0
                    d += nrm * (pen + folga) * k
            if d.length > 0:
                key = f"{l}:{canon(f)}"
                if key not in novo or d.length > novo[key].length: novo[key] = d
        yield f
    bpy.data.objects.remove(C, do_unlink=True); _nc["modo"]("ver")
    # junta com os anteriores e suaviza (janela gaussiana; nunca menor que o necessário no quadro)
    tot = dict(ant)
    for k, v in novo.items(): tot[k] = tot.get(k, Vector()) + v
    out = {}
    for l in ("Left", "Right"):
        serie = {f: tot.get(f"{l}:{f}", Vector()) for f in range(q0, q1 + 1)}
        for _ in range(3):
            sm = {}
            for f in serie:
                acc = Vector(); ws = 0.0
                for d in range(-6, 7):
                    w = math.exp(-(d / 3.0) ** 2); acc += serie.get(f + d, serie[f]) * w; ws += w
                sm[f] = acc / ws
            for f in serie:
                need = tot.get(f"{l}:{f}", Vector())
                if need.length > sm[f].length: sm[f] = sm[f] + need.normalized() * (need.length - sm[f].length) * 1.0 if sm[f].length < need.length else sm[f]
            serie = sm
        for f, v in serie.items():
            if v.length > 1e-5: out[f"{l}:{f}"] = list(v)
    json.dump(out, open(ARQ, "w"), indent=0)
    saida["n_novo"] = len(novo); saida["max_mm"] = max([v.length * 1000 for v in novo.values()] + [0])
    json.dump(dict(estado="fim", n_quadros_com_colisao=len(novo), max_mm=saida["max_mm"],
                   quadros=sorted({int(k.split(":")[1]) for k in novo})), open(B_ + "status_correcao.json", "w"))
    yield "fim"
def corrigir_timer():
    s = {}; it = _iter(s)
    json.dump(dict(estado="começou"), open(B_ + "status_correcao.json", "w"))
    def passo():
        try:
            t = time.time()
            while time.time() - t < 0.4:
                if next(it) == "fim": return None
        except Exception:
            import traceback; json.dump(dict(estado="erro", erro=traceback.format_exc()), open(B_ + "status_correcao.json", "w")); return None
        return 0.01
    bpy.app.timers.register(passo, first_interval=0.05)
