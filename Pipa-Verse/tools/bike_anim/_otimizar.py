# Otimizador contínuo dos roteiros paramétricos das manobras (18/10/2026): poucos parâmetros que valem a manobra INTEIRA,
# custo = soma de TODAS as violações das leis nos quadros de teste (biomecânica em graus além do limite, membro×corpo em mm,
# contato com a bike, mão fora da manopla). Descida por coordenadas com passo que cai à metade. Nada de busca quadro a quadro.
# Uso: OTM_G = dict(man="hop_tailwhip", q=[...], params={"voo": (25, 4, 19, 31), ...}, max_av=14); exec(este arquivo)
import bpy, math, io, contextlib, json, os
GEN = "D:/Pipa Verse/Pipa-Verse/tools/bike_anim/bmx_manobras.py"
SRC = compile(open(GEN, encoding="utf-8").read(), "bmx_manobras.py", "exec")
spec = OTM_G; man = spec["man"]; qs = spec["q"]
PESO_BIKE = spec.get("peso_bike", {"Seat": 0.02, "Iron Bar": 0.02})     # selim/canote: a passada do quadril resolve na geração


def avaliar(pars):
    g = {"__name__": "__otm__", "bpy": bpy, "MANOBRA_G": man, "PARAM_G": dict(pars), "TESTE_G": qs}
    buf = io.StringIO()
    try:
        with contextlib.redirect_stdout(buf): exec(SRC, g)
    except RuntimeError as e:
        if "TESTE_FIM" not in str(e): raise
    c = 0.0; det = {"bio": 0.0, "col": 0.0, "bike": 0.0, "mao": 0.0}
    for r in g.get("RESULTADO", []):
        for k, v, lim in r["bio"]:
            x = (lim[0] - v) if v < lim[0] else (v - lim[1]); det["bio"] += x
        for k, v in r["col"].items(): det["col"] += v * 1000 * 2
        for (peca, osso), n in r["toq"].items():
            if osso.startswith(("LeftToe", "RightToe")) and peca.startswith("Crankset"): continue   # sola ajusta na geração
            det["bike"] += n * PESO_BIKE.get(peca, 0.2)
        for l, e in r["erros"].items():
            if r["msol"][l] < 0.01: det["mao"] += max(0.0, e * 1000 - 2)
    c = sum(det.values())
    return c, det


pars = {k: v[0] for k, v in spec["params"].items()}
passos = {k: v[1] for k, v in spec["params"].items()}
lim = {k: (v[2], v[3]) for k, v in spec["params"].items()}
melhor, det = avaliar(pars); n = 1
print(f"início {pars} custo {melhor:.1f} {det}")
while n < spec.get("max_av", 14):
    melhorou = False
    for k in list(pars):
        for sg in (1, -1):
            if n >= spec.get("max_av", 14): break
            t = dict(pars); t[k] = max(lim[k][0], min(lim[k][1], pars[k] + sg * passos[k]))
            if t[k] == pars[k]: continue
            c, d = avaliar(t); n += 1
            print(f"  av {n}: {k}={t[k]:.3f} custo {c:.1f} {d}")
            if c < melhor - 1e-6:
                melhor, det, pars = c, d, t; melhorou = True; break
    if not melhorou:
        passos = {k: v / 2 for k, v in passos.items()}
        if max(passos[k] / max(1e-9, abs(spec["params"][k][1])) for k in passos) < 0.2: break
print(f"MELHOR {man}: {json.dumps(pars)} custo {melhor:.1f} {det}")
open(os.path.join(os.path.dirname(GEN), f"_otm_{man}.json"), "w", encoding="utf-8").write(json.dumps({"params": pars, "custo": melhor, "det": det}))
