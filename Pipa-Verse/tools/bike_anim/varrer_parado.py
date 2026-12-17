import bpy, math, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\parado.py", encoding="utf-8").read()
cab = src[:src.index("# ---- contato:")]
res = []
for z, inc, th, lat in itertools.product((0.68, 0.71, 0.74), (12, 16, 20), (100, 135, 170), (0.20, 0.25)):
    s = cab.replace("INCLINA = math.radians(12.0)", f"INCLINA = math.radians({inc}.0)").replace("TH = math.radians(135.0)", f"TH = math.radians({th}.0)")
    s = s.replace("QUADRIL = Vector((0.07, 0.03, 0.70))", f"QUADRIL = Vector((0.07, 0.03, {z}))").replace("PE_CHAO = Vector((0.24, 0.06, 0.0))", f"PE_CHAO = Vector(({lat}, 0.06, 0.0))")
    gg = {"__name__": "__var__", "bpy": bpy}
    exec(compile(s, "parado_var", "exec"), gg)
    info, erros, phi = gg["pose"](0)
    P = gg["P"]; O = gg["O"]; U = gg["U"]
    erroE = round((P("LeftFoot") - (O + gg["PE_CHAO"] + U * gg["H_TORN"])).length * 1000)
    res.append((z, inc, th, lat, info["Left"][1], info["Right"][1], info["Left"][0], info["Right"][0], round(phi), erroE))
def nota(r):
    z, inc, th, lat, jE, jD, tE, tD, phi, eE = r
    return abs(jD - 100) + max(0, jE - 170) * 3 + max(0, phi - 20) * 2 + eE * 0.5 + max(0, -18 - tE) * 5 + inc * 0.5
res.sort(key=nota)
print("quadril_z inclina θ pé_lado | joelho E D | tornozelo E D | ponta D | erro pé E (mm)")
for r in res[:12]: print(r)
