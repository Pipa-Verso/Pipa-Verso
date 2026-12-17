import bpy, math
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\dirigir_clipes.py", encoding="utf-8").read()
src = src[:src.index("SO = bpy.app.driver_namespace")]
ns = {"__name__": "__sonda__", "bpy": bpy}; exec(compile(src, "dirigir_clipes.py", "exec"), ns)
G = ns["G"]
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = None
ns["TEMPO_MAO"] = (1, 16, 26, 42)
est = ns["troca"](1, 2)
CAND = [(-0.1, 0.5, 0.6), (-0.3, 0.4, 0.7), (-0.1, 0.3, 0.8)]
for c in CAND:
    ns["POLO_REL"] = c; prev = None; pior = (0, 0); lin = []
    for q in range(0, 43):
        ns["quadro"](q / 60.0, est(q))
        M = (G.matrix_world @ G.pose.bones["RightForeArm"].matrix).to_quaternion()
        if prev is not None:
            d = math.degrees(prev.rotation_difference(M).angle); d = min(d, 360 - d)
            lin.append(round(d)); pior = max(pior, (d, q))
        prev = M
    print(c, "pior %.1f° q%d" % pior, lin)
for t in G.animation_data.nla_tracks: t.mute = False
